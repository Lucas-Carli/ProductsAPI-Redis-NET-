using ProductsApi.Service;

namespace ProductsApi.Tests.Unit;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using StackExchange.Redis;
using System.Text.Json;
using Xunit;

/// <summary>
/// Tests unitarios para RedisCacheService
/// Objetivo: Probar la lógica del servicio SIN conectar a Redis real
/// </summary>
public class CacheServiceTests
{
    // Mocks: objetos falsos que simulan Redis
    private readonly Mock<IConnectionMultiplexer> _mockRedis;
    private readonly Mock<IDatabase> _mockDb;
    private readonly Mock<ILogger<RedisCacheService>> _mockLogger;
    private readonly RedisCacheService _service;

    // Constructor: se ejecuta ANTES de cada test
    public CacheServiceTests()
    {
        _mockRedis = new Mock<IConnectionMultiplexer>();
        _mockDb = new Mock<IDatabase>();
        _mockLogger = new Mock<ILogger<RedisCacheService>>();

        // Cuando se pida la DB, devolver nuestro mock
        _mockRedis.Setup(x => x.GetDatabase(It.IsAny<int>(), It.IsAny<object>()))
                  .Returns(_mockDb.Object);

        _service = new RedisCacheService(_mockRedis.Object, _mockLogger.Object);
    }

    // ========================================
    // TESTS DE GetAsync
    // ========================================

    [Fact] // Test simple sin parámetros
    public async Task GetAsync_WhenKeyExists_ShouldReturnObject()
    {
        // ARRANGE (preparar)
        var producto = new ProductoPrueba { Id = 1, Nombre = "Laptop" };
        var jsonGuardado = JsonSerializer.Serialize(producto, new JsonSerializerOptions 
        { 
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase 
        });

        // Simular que Redis tiene este valor
        _mockDb.Setup(x => x.StringGetAsync("product:1", It.IsAny<CommandFlags>()))
               .ReturnsAsync(jsonGuardado);

        // ACT (ejecutar)
        var resultado = await _service.GetAsync<ProductoPrueba>("product:1");

        // ASSERT (verificar)
        resultado.Should().NotBeNull();
        resultado!.Id.Should().Be(1);
        resultado.Nombre.Should().Be("Laptop");
    }

    [Fact]
    public async Task GetAsync_WhenKeyDoesNotExist_ShouldReturnNull()
    {
        // ARRANGE
        _mockDb.Setup(x => x.StringGetAsync("product:999", It.IsAny<CommandFlags>()))
               .ReturnsAsync(RedisValue.Null); // Simular que no existe

        // ACT
        var resultado = await _service.GetAsync<ProductoPrueba>("product:999");

        // ASSERT
        resultado.Should().BeNull();
    }

    [Fact]
    public async Task GetAsync_WhenRedisFails_ShouldReturnNullWithoutThrowing()
    {
        // ARRANGE
        _mockDb.Setup(x => x.StringGetAsync("product:1", It.IsAny<CommandFlags>()))
               .ThrowsAsync(new Exception("Redis caído")); // Simular error

        // ACT
        var resultado = await _service.GetAsync<ProductoPrueba>("product:1");

        // ASSERT
        resultado.Should().BeNull(); 
    }

    // ========================================
    // TESTS DE SetAsync
    // ========================================

    [Fact]
    public async Task SetAsync_ShouldStoreSerializedObject()
    {
        // ARRANGE
        var producto = new ProductoPrueba { Id = 2, Nombre = "Mouse" };

        // ACT
        await _service.SetAsync("product:2", producto);

        // ASSERT
        _mockDb.Verify(x => x.StringSetAsync(
                It.Is<RedisKey>(k => k == "product:2"),
                It.Is<RedisValue>(v => v.ToString().Contains("Mouse")),
                It.Is<TimeSpan?>(t => t.HasValue && t.Value == TimeSpan.FromMinutes(5)),
                It.IsAny<bool>(),
                It.IsAny<When>(),
                It.IsAny<CommandFlags>()), 
            Times.Once);
    }

    [Fact]
    public async Task SetAsync_WithCustomTTL_ShouldUseThatTTL()
    {
        // ARRANGE
        var producto = new ProductoPrueba { Id = 3, Nombre = "Teclado" };
        var ttlCustom = TimeSpan.FromHours(2);

        // ACT
        await _service.SetAsync("product:3", producto, ttlCustom);

        // ASSERT
        // Verificar que StringSetAsync fue llamado con la key y TTL correctos
        _mockDb.Verify(x => x.StringSetAsync(
                It.Is<RedisKey>(k => k == "product:3"),
                It.IsAny<RedisValue>(),
                It.Is<TimeSpan?>(t => t.HasValue && t.Value == ttlCustom),
                It.IsAny<bool>(),
                It.IsAny<When>(),
                It.IsAny<CommandFlags>()), 
            Times.Once);
    }
    
    [Fact]
    public async Task SetAsync_WhenRedisFails_ShouldNotThrow()
    {
        // ARRANGE
        var producto = new ProductoPrueba { Id = 4, Nombre = "Monitor" };
        
        _mockDb.Setup(x => x.StringSetAsync(
                It.IsAny<RedisKey>(),
                It.IsAny<RedisValue>(),
                It.IsAny<TimeSpan?>(),
                It.IsAny<When>(),
                It.IsAny<CommandFlags>()))
               .ThrowsAsync(new Exception("Redis timeout"));

        // ACT & ASSERT
        // No debe lanzar excepción
        await _service.Invoking(s => s.SetAsync("product:4", producto))
                     .Should()
                     .NotThrowAsync();
    }

    // ========================================
    // TESTS DE RemoveAsync
    // ========================================

    [Fact]
    public async Task RemoveAsync_ShouldDeleteKey()
    {
        // ARRANGE
        _mockDb.Setup(x => x.KeyDeleteAsync("product:1", It.IsAny<CommandFlags>()))
               .ReturnsAsync(true);

        // ACT
        await _service.RemoveAsync("product:1");

        // ASSERT
        _mockDb.Verify(x => x.KeyDeleteAsync("product:1", It.IsAny<CommandFlags>()), 
                      Times.Once);
    }

    [Fact]
    public async Task RemoveAsync_WhenRedisFails_ShouldNotThrow()
    {
        // ARRANGE
        _mockDb.Setup(x => x.KeyDeleteAsync("product:1", It.IsAny<CommandFlags>()))
               .ThrowsAsync(new Exception("Redis error"));

        // ACT & ASSERT
        await _service.Invoking(s => s.RemoveAsync("product:1"))
                     .Should()
                     .NotThrowAsync();
    }

    // ========================================
    // TESTS DE RemoveByPatternAsync
    // ========================================

    [Fact]
    public async Task RemoveByPatternAsync_ShouldDeleteAllMatchingKeys()
    {
        // ARRANGE
        var mockServer = new Mock<IServer>();
        var endpoint = new System.Net.DnsEndPoint("localhost", 6379);
        
        // Simular que Redis tiene estas 3 keys
        var keys = new RedisKey[] 
        { 
            "product:1", 
            "product:2", 
            "product:3" 
        };

        _mockRedis.Setup(x => x.GetEndPoints(It.IsAny<bool>()))
                  .Returns(new System.Net.EndPoint[] { endpoint });
        
        _mockRedis.Setup(x => x.GetServer(endpoint, It.IsAny<object>()))
                  .Returns(mockServer.Object);

        mockServer.Setup(x => x.Keys(
                It.IsAny<int>(),
                It.Is<RedisValue>(v => v == "product:*"),
                It.IsAny<int>(),
                It.IsAny<long>(),
                It.IsAny<int>(),
                It.IsAny<CommandFlags>()))
                  .Returns(keys);

        _mockDb.Setup(x => x.KeyDeleteAsync(It.IsAny<RedisKey[]>(), It.IsAny<CommandFlags>()))
               .ReturnsAsync(3);

        // ACT
        await _service.RemoveByPatternAsync("product:*");

        // ASSERT
        // Verificar que intentó borrar 3 keys
        _mockDb.Verify(x => x.KeyDeleteAsync(
            It.Is<RedisKey[]>(k => k.Length == 3),
            It.IsAny<CommandFlags>()), 
            Times.Once);
    }

    // ========================================
    // CLASE AUXILIAR PARA LOS TESTS
    // ========================================

    private class ProductoPrueba
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
    }
    
}