using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using ProductsApi.DTOs;
using ProductsApi.Model;
using ProductsApi.Repositories;
using ProductsApi.Service;

namespace ProductsApi.Tests.Unit;

public class ProductServiceTests
{
    private readonly Mock<IProductRepository> _repositoryMock;
    private readonly Mock<ICacheService> _cacheMock;
    private readonly Mock<ILogger<ProductService>> _loggerMock;
    private readonly ProductService _service;
    
    private const string CacheKeyPrefix = "product:";
    private const string CacheKeyAll = "products:all";

    public ProductServiceTests()
    {
        _repositoryMock = new Mock<IProductRepository>();
        _cacheMock = new Mock<ICacheService>();
        _loggerMock = new Mock<ILogger<ProductService>>();
        
        _service = new ProductService(
            _repositoryMock.Object,
            _cacheMock.Object,
            _loggerMock.Object
        );
    }

    #region UpdateAsync Tests

    [Fact]
    public async Task UpdateAsync_WithValidData_ShouldUpdateAndInvalidateBothCaches()
    {
        // Arrange
        var productId = 1;
        var updateDto = new UpdateProductDto
        {
            Name = "Updated Product",
            Description = "Updated Description",
            Price = 200,
            Stock = 15
        };

        var existingProduct = new Product
        {
            Id = productId,
            Name = "Old Product",
            Description = "Old Description",
            Price = 100,
            Stock = 10,
            CreatedAt = DateTime.UtcNow
        };

        var updatedProduct = new Product
        {
            Id = productId,
            Name = updateDto.Name,
            Description = updateDto.Description,
            Price = updateDto.Price.Value,
            Stock = updateDto.Stock.Value,
            CreatedAt = existingProduct.CreatedAt,
            UpdatedAt = DateTime.UtcNow
        };

        _repositoryMock.Setup(x => x.GetByIdAsync(productId))
            .ReturnsAsync(existingProduct);
        
        _repositoryMock.Setup(x => x.UpdateAsync(productId, It.IsAny<Product>()))
            .ReturnsAsync(updatedProduct);

        // Act
        var result = await _service.UpdateAsync(productId, updateDto);

        // Assert
        result.Should().NotBeNull();
        result.Name.Should().Be("Updated Product");
        result.Price.Should().Be(200);
        result.Stock.Should().Be(15);
        
        // ✅ VALIDAR INVALIDACIÓN DE CACHÉ - Lo importante
        _cacheMock.Verify(x => x.RemoveAsync($"{CacheKeyPrefix}{productId}"), Times.Once);
        _cacheMock.Verify(x => x.RemoveAsync(CacheKeyAll), Times.Once);
        
        // Verificar que se actualizó en BD
        _repositoryMock.Verify(x => x.UpdateAsync(productId, It.IsAny<Product>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_WhenProductNotExists_ShouldReturnNullAndNotInvalidateCache()
    {
        // Arrange
        var productId = 999;
        var updateDto = new UpdateProductDto { Name = "Test" };

        _repositoryMock.Setup(x => x.GetByIdAsync(productId))
            .ReturnsAsync((Product)null);

        // Act
        var result = await _service.UpdateAsync(productId, updateDto);

        // Assert
        result.Should().BeNull();
        
        // ✅ NO debe invalidar caché si no existe el producto
        _cacheMock.Verify(x => x.RemoveAsync(It.IsAny<string>()), Times.Never);
        _repositoryMock.Verify(x => x.UpdateAsync(It.IsAny<int>(), It.IsAny<Product>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_WithPartialData_ShouldUpdateOnlyProvidedFieldsAndInvalidateCache()
    {
        // Arrange
        var productId = 1;
        var updateDto = new UpdateProductDto
        {
            Name = "Updated Name"
            // Price, Description y Stock no se envían (null)
        };

        var existingProduct = new Product
        {
            Id = productId,
            Name = "Old Name",
            Description = "Old Description",
            Price = 100,
            Stock = 10,
            CreatedAt = DateTime.UtcNow
        };

        var updatedProduct = new Product
        {
            Id = productId,
            Name = updateDto.Name,
            Description = existingProduct.Description, // Sin cambios
            Price = existingProduct.Price,              // Sin cambios
            Stock = existingProduct.Stock,              // Sin cambios
            CreatedAt = existingProduct.CreatedAt,
            UpdatedAt = DateTime.UtcNow
        };

        _repositoryMock.Setup(x => x.GetByIdAsync(productId))
            .ReturnsAsync(existingProduct);
        
        _repositoryMock.Setup(x => x.UpdateAsync(productId, It.IsAny<Product>()))
            .ReturnsAsync(updatedProduct);

        // Act
        var result = await _service.UpdateAsync(productId, updateDto);

        // Assert
        result.Should().NotBeNull();
        result.Name.Should().Be("Updated Name");
        result.Price.Should().Be(100);  // Sin cambios
        result.Stock.Should().Be(10);   // Sin cambios
        
        // ✅ Debe invalidar caché aunque sea actualización parcial
        _cacheMock.Verify(x => x.RemoveAsync($"{CacheKeyPrefix}{productId}"), Times.Once);
        _cacheMock.Verify(x => x.RemoveAsync(CacheKeyAll), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_WhenRepositoryUpdateFails_ShouldReturnNullAndNotInvalidateCache()
    {
        // Arrange
        var productId = 1;
        var updateDto = new UpdateProductDto { Name = "Updated" };
        
        var existingProduct = new Product
        {
            Id = productId,
            Name = "Old Product",
            Price = 100,
            Stock = 10,
            CreatedAt = DateTime.UtcNow
        };

        _repositoryMock.Setup(x => x.GetByIdAsync(productId))
            .ReturnsAsync(existingProduct);
        
        // Simular fallo en actualización
        _repositoryMock.Setup(x => x.UpdateAsync(productId, It.IsAny<Product>()))
            .ReturnsAsync((Product)null);

        // Act
        var result = await _service.UpdateAsync(productId, updateDto);

        // Assert
        result.Should().BeNull();
        
        // ✅ NO debe invalidar caché si la actualización falló
        _cacheMock.Verify(x => x.RemoveAsync(It.IsAny<string>()), Times.Never);
    }

    #endregion

    #region DeleteAsync Tests

    [Fact]
    public async Task DeleteAsync_WhenProductExists_ShouldDeleteAndInvalidateBothCaches()
    {
        // Arrange
        var productId = 1;
        
        _repositoryMock.Setup(x => x.DeleteAsync(productId))
            .ReturnsAsync(true);

        // Act
        var result = await _service.DeleteAsync(productId);

        // Assert
        result.Should().BeTrue();
        
        // ✅ VALIDAR INVALIDACIÓN DE CACHÉ - Lo importante
        _cacheMock.Verify(x => x.RemoveAsync($"{CacheKeyPrefix}{productId}"), Times.Once);
        _cacheMock.Verify(x => x.RemoveAsync(CacheKeyAll), Times.Once);
        
        _repositoryMock.Verify(x => x.DeleteAsync(productId), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_WhenProductNotExists_ShouldReturnFalseAndNotInvalidateCache()
    {
        // Arrange
        var productId = 999;
        
        _repositoryMock.Setup(x => x.DeleteAsync(productId))
            .ReturnsAsync(false);

        // Act
        var result = await _service.DeleteAsync(productId);

        // Assert
        result.Should().BeFalse();
        
        // ✅ NO debe invalidar caché si no se eliminó nada
        _cacheMock.Verify(x => x.RemoveAsync(It.IsAny<string>()), Times.Never);
    }

    #endregion

    #region CreateAsync Tests

    [Fact]
    public async Task CreateAsync_WithValidData_ShouldCreateAndInvalidateListCache()
    {
        // Arrange
        var createDto = new CreateProductDto
        {
            Name = "New Product",
            Description = "Description",
            Price = 150,
            Stock = 5
        };

        var createdProduct = new Product
        {
            Id = 1,
            Name = createDto.Name,
            Description = createDto.Description,
            Price = createDto.Price,
            Stock = createDto.Stock,
            CreatedAt = DateTime.UtcNow
        };

        _repositoryMock.Setup(x => x.CreateAsync(It.IsAny<Product>()))
            .ReturnsAsync(createdProduct);

        // Act
        var result = await _service.CreateAsync(createDto);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(1);
        result.Name.Should().Be("New Product");
        result.Price.Should().Be(150);
        
        // ✅ VALIDAR que invalida solo la caché de lista (no individual porque recién se crea)
        _cacheMock.Verify(x => x.RemoveAsync(CacheKeyAll), Times.Once);
        
        // Verificar que NO invalida caché individual (no existe aún)
        _cacheMock.Verify(x => x.RemoveAsync($"{CacheKeyPrefix}1"), Times.Never);
        
        _repositoryMock.Verify(x => x.CreateAsync(It.Is<Product>(p =>
            p.Name == createDto.Name &&
            p.Price == createDto.Price &&
            p.Stock == createDto.Stock
        )), Times.Once);
    }

    #endregion

    #region Cache Invalidation Edge Cases

    [Fact]
    public async Task UpdateAsync_ShouldInvalidateCorrectCacheKeys()
    {
        // Arrange
        var productId = 42;
        var updateDto = new UpdateProductDto { Name = "Test" };
        
        var existingProduct = new Product
        {
            Id = productId,
            Name = "Old",
            Price = 100,
            Stock = 10,
            CreatedAt = DateTime.UtcNow
        };

        var updatedProduct = new Product
        {
            Id = productId,
            Name = updateDto.Name,
            Price = existingProduct.Price,
            Stock = existingProduct.Stock,
            CreatedAt = existingProduct.CreatedAt,
            UpdatedAt = DateTime.UtcNow
        };

        _repositoryMock.Setup(x => x.GetByIdAsync(productId))
            .ReturnsAsync(existingProduct);
        
        _repositoryMock.Setup(x => x.UpdateAsync(productId, It.IsAny<Product>()))
            .ReturnsAsync(updatedProduct);

        // Act
        await _service.UpdateAsync(productId, updateDto);

        // Assert - Verificar que se usan las claves correctas
        _cacheMock.Verify(x => x.RemoveAsync($"{CacheKeyPrefix}{productId}"), Times.Once);
        _cacheMock.Verify(x => x.RemoveAsync(CacheKeyAll), Times.Once);
        
        // Verificar que NO se invalidan otras claves
        _cacheMock.Verify(x => x.RemoveAsync(
            It.Is<string>(key => key != $"{CacheKeyPrefix}{productId}" && key != CacheKeyAll)), 
            Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_ShouldInvalidateCorrectCacheKeys()
    {
        // Arrange
        var productId = 99;
        
        _repositoryMock.Setup(x => x.DeleteAsync(productId))
            .ReturnsAsync(true);

        // Act
        await _service.DeleteAsync(productId);

        // Assert - Verificar que se usan las claves correctas
        _cacheMock.Verify(x => x.RemoveAsync($"{CacheKeyPrefix}{productId}"), Times.Once);
        _cacheMock.Verify(x => x.RemoveAsync(CacheKeyAll), Times.Once);
        
        // Verificar que NO se invalidan otras claves
        _cacheMock.Verify(x => x.RemoveAsync(
            It.Is<string>(key => key != $"{CacheKeyPrefix}{productId}" && key != CacheKeyAll)), 
            Times.Never);
    }

    #endregion
}