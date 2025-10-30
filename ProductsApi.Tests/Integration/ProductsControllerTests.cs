using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ProductsApi.DTOs;
using ProductsApi.Service;
using Xunit;

namespace ProductsApi.Tests.Integration;

/// <summary>
/// Tests del Controller con Mocks
/// Objetivo: Probar que el controller maneja correctamente las respuestas HTTP
/// sin necesidad de BD real (usa mocks del servicio)
/// </summary>
public class ProductsControllerTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    private readonly Mock<IProductService> _mockProductService;

    public ProductsControllerTests(WebApplicationFactory<Program> factory)
    {
        _mockProductService = new Mock<IProductService>();

        // Configurar factory para usar el mock en lugar del servicio real
        var customFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                // Remover el servicio real
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(IProductService));
                
                if (descriptor != null)
                {
                    services.Remove(descriptor);
                }

                // Agregar el mock
                services.AddSingleton(_mockProductService.Object);
            });
        });

        _client = customFactory.CreateClient();
    }

    // ========================================
    // TESTS DE GET ALL
    // ========================================

    [Fact]
    public async Task GetAll_WhenThereAreProducts_ShouldReturn200WithList()
    {
        // ARRANGE
        var productos = new List<ProductResponseDto>
        {
            new() { Id = 1, Name = "Laptop", Price = 1200m, Stock = 5, CreatedAt = DateTime.UtcNow },
            new() { Id = 2, Name = "Mouse", Price = 25m, Stock = 50, CreatedAt = DateTime.UtcNow }
        };

        _mockProductService
            .Setup(x => x.GetAllAsync())
            .ReturnsAsync(productos);

        // ACT
        var response = await _client.GetAsync("/api/products");

        // ASSERT
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var result = await response.Content.ReadFromJsonAsync<List<ProductResponseDto>>();
        result.Should().NotBeNull();
        result.Should().HaveCount(2);
        result.Should().Contain(p => p.Name == "Laptop");
        result.Should().Contain(p => p.Name == "Mouse");
    }

    [Fact]
    public async Task GetAll_WhenThereAreNoProducts_ShouldReturn200WithEmptyList()
    {
        // ARRANGE
        _mockProductService
            .Setup(x => x.GetAllAsync())
            .ReturnsAsync(new List<ProductResponseDto>());

        // ACT
        var response = await _client.GetAsync("/api/products");

        // ASSERT
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var result = await response.Content.ReadFromJsonAsync<List<ProductResponseDto>>();
        result.Should().NotBeNull();
        result.Should().BeEmpty();
    }

    // ========================================
    // TESTS DE GET BY ID
    // ========================================

    [Fact]
    public async Task GetById_WhenExists_ShouldReturn200WithProduct()
    {
        // ARRANGE
        var producto = new ProductResponseDto
        {
            Id = 1,
            Name = "iPad Pro",
            Description = "Tablet de última generación",
            Price = 1099.99m,
            Stock = 10,
            CreatedAt = DateTime.UtcNow
        };

        _mockProductService
            .Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(producto);

        // ACT
        var response = await _client.GetAsync("/api/products/1");

        // ASSERT
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var result = await response.Content.ReadFromJsonAsync<ProductResponseDto>();
        result.Should().NotBeNull();
        result!.Id.Should().Be(1);
        result.Name.Should().Be("iPad Pro");
        result.Price.Should().Be(1099.99m);
    }

    [Fact]
    public async Task GetById_WhenDoesNotExist_ShouldReturn404()
    {
        // ARRANGE
        _mockProductService
            .Setup(x => x.GetByIdAsync(999))
            .ReturnsAsync((ProductResponseDto?)null);

        // ACT
        var response = await _client.GetAsync("/api/products/999");

        // ASSERT
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("no encontrado");
    }

    // ========================================
    // TESTS DE CREATE (POST)
    // ========================================

    [Fact]
    public async Task Create_WithValidData_ShouldReturn201WithLocationHeader()
    {
        // ARRANGE
        var createDto = new CreateProductDto
        {
            Name = "iPhone 15 Pro",
            Description = "Último modelo",
            Price = 999.99m,
            Stock = 50
        };

        var productoCreado = new ProductResponseDto
        {
            Id = 5,
            Name = createDto.Name,
            Description = createDto.Description,
            Price = createDto.Price,
            Stock = createDto.Stock,
            CreatedAt = DateTime.UtcNow
        };

        _mockProductService
            .Setup(x => x.CreateAsync(It.IsAny<CreateProductDto>()))
            .ReturnsAsync(productoCreado);

        // ACT
        var response = await _client.PostAsJsonAsync("/api/products", createDto);

        // ASSERT
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        response.Headers.Location.Should().NotBeNull();
        response.Headers.Location!.ToString().Should().EndWith("/5");

        var result = await response.Content.ReadFromJsonAsync<ProductResponseDto>();
        result.Should().NotBeNull();
        result!.Id.Should().Be(5);
        result.Name.Should().Be("iPhone 15 Pro");
    }

    [Fact]
    public async Task Create_WithEmptyName_ShouldReturn400()
    {
        // ARRANGE
        var createDto = new CreateProductDto
        {
            Name = "", // Inválido
            Description = "Test",
            Price = 100m,
            Stock = 10
        };

        // ACT
        var response = await _client.PostAsJsonAsync("/api/products", createDto);

        // ASSERT
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_WithNegativePrice_ShouldReturn400()
    {
        // ARRANGE
        var createDto = new CreateProductDto
        {
            Name = "Producto",
            Description = "Test",
            Price = -10m, // Inválido
            Stock = 10
        };

        // ACT
        var response = await _client.PostAsJsonAsync("/api/products", createDto);

        // ASSERT
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_WithNegativeStock_ShouldReturn400()
    {
        // ARRANGE
        var createDto = new CreateProductDto
        {
            Name = "Producto",
            Description = "Test",
            Price = 100m,
            Stock = -5 // Inválido
        };

        // ACT
        var response = await _client.PostAsJsonAsync("/api/products", createDto);

        // ASSERT
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // ========================================
    // TESTS DE UPDATE (PATCH)
    // ========================================

    [Fact]
    public async Task Update_WithValidData_ShouldReturn200WithUpdatedProduct()
    {
        // ARRANGE
        var updateDto = new UpdateProductDto
        {
            Name = "Laptop Actualizada",
            Price = 1200m,
            Stock = 3
        };

        var productoActualizado = new ProductResponseDto
        {
            Id = 1,
            Name = "Laptop Actualizada",
            Description = "Descripción original",
            Price = 1200m,
            Stock = 3,
            CreatedAt = DateTime.UtcNow.AddDays(-5),
            UpdatedAt = DateTime.UtcNow
        };

        _mockProductService
            .Setup(x => x.UpdateAsync(1, It.IsAny<UpdateProductDto>()))
            .ReturnsAsync(productoActualizado);

        // ACT
        var response = await _client.PatchAsync(
            "/api/products/1", 
            JsonContent.Create(updateDto));

        // ASSERT
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var result = await response.Content.ReadFromJsonAsync<ProductResponseDto>();
        result.Should().NotBeNull();
        result!.Id.Should().Be(1);
        result.Name.Should().Be("Laptop Actualizada");
        result.Price.Should().Be(1200m);
        result.Stock.Should().Be(3);
    }

    [Fact]
    public async Task Update_PartialUpdate_ShouldOnlyUpdateSentFields()
    {
        // ARRANGE
        var updateDto = new UpdateProductDto
        {
            Price = 450m // Solo actualizar precio
        };

        var productoActualizado = new ProductResponseDto
        {
            Id = 1,
            Name = "Monitor 4K", // No cambió
            Description = "Monitor de alta resolución",
            Price = 450m, // Cambió
            Stock = 10, // No cambió
            CreatedAt = DateTime.UtcNow.AddDays(-10),
            UpdatedAt = DateTime.UtcNow
        };

        _mockProductService
            .Setup(x => x.UpdateAsync(1, It.IsAny<UpdateProductDto>()))
            .ReturnsAsync(productoActualizado);

        // ACT
        var response = await _client.PatchAsync(
            "/api/products/1", 
            JsonContent.Create(updateDto));

        // ASSERT
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var result = await response.Content.ReadFromJsonAsync<ProductResponseDto>();
        result!.Name.Should().Be("Monitor 4K");
        result.Price.Should().Be(450m);
        result.Stock.Should().Be(10);
    }

    [Fact]
    public async Task Update_WhenDoesNotExist_ShouldReturn404()
    {
        // ARRANGE
        var updateDto = new UpdateProductDto
        {
            Name = "No existe"
        };

        _mockProductService
            .Setup(x => x.UpdateAsync(999, It.IsAny<UpdateProductDto>()))
            .ReturnsAsync((ProductResponseDto?)null);

        // ACT
        var response = await _client.PatchAsync(
            "/api/products/999", 
            JsonContent.Create(updateDto));

        // ASSERT
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ========================================
    // TESTS DE DELETE
    // ========================================

    [Fact]
    public async Task Delete_WhenExists_ShouldReturn204()
    {
        // ARRANGE
        _mockProductService
            .Setup(x => x.DeleteAsync(1))
            .ReturnsAsync(true);

        // ACT
        var response = await _client.DeleteAsync("/api/products/1");

        // ASSERT
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        
        // Verificar que no hay contenido en la respuesta
        var content = await response.Content.ReadAsStringAsync();
        content.Should().BeEmpty();
    }

    [Fact]
    public async Task Delete_WhenDoesNotExist_ShouldReturn404()
    {
        // ARRANGE
        _mockProductService
            .Setup(x => x.DeleteAsync(999))
            .ReturnsAsync(false);

        // ACT
        var response = await _client.DeleteAsync("/api/products/999");

        // ASSERT
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ========================================
    // TESTS DE VALIDACIÓN
    // ========================================

    [Theory]
    [InlineData("", "Descripción", 100, 10)] // Nombre vacío
    [InlineData("Producto", "", -10, 10)]     // Precio negativo
    [InlineData("Producto", "", 100, -5)]     // Stock negativo
    public async Task Create_WithInvalidData_ShouldReturn400(
        string nombre, 
        string descripcion, 
        decimal precio, 
        int stock)
    {
        // ARRANGE
        var createDto = new CreateProductDto
        {
            Name = nombre,
            Description = descripcion,
            Price = precio,
            Stock = stock
        };

        // ACT
        var response = await _client.PostAsJsonAsync("/api/products", createDto);

        // ASSERT
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}







