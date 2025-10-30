using ProductsApi.DTOs;

namespace ProductsApi.Service;

/// <summary>
/// Interfaz del servicio de productos
/// Define las operaciones de negocio (como @Service en Spring)
/// </summary>
public interface IProductService
{
    /// <summary>
    /// Obtiene un producto por ID (con caché)
    /// </summary>
    Task<ProductResponseDto?> GetByIdAsync(int id);

    /// <summary>
    /// Obtiene todos los productos (con caché)
    /// </summary>
    Task<IEnumerable<ProductResponseDto>> GetAllAsync();

    /// <summary>
    /// Crea un nuevo producto e invalida caché relacionada
    /// </summary>
    Task<ProductResponseDto> CreateAsync(CreateProductDto dto);

    /// <summary>
    /// Actualiza un producto existente e invalida su caché
    /// </summary>
    Task<ProductResponseDto?> UpdateAsync(int id, UpdateProductDto dto);

    /// <summary>
    /// Elimina un producto e invalida su caché
    /// </summary>
    Task<bool> DeleteAsync(int id);
}