using ProductsApi.Model;

namespace ProductsApi.Repositories;

/// <summary>
/// Interfaz del repositorio de productos
/// Define el contrato para acceso a datos (como JpaRepository en Spring)
/// </summary>
public interface IProductRepository
{
    /// <summary>
    /// Obtiene un producto por ID
    /// </summary>
    Task<Product?> GetByIdAsync(int id);
    
    /// <summary>
    /// Obtiene todos los productos
    /// </summary>
    Task<IEnumerable<Product>> GetAllAsync();
    
    /// <summary>
    /// Crea un nuevo producto
    /// </summary>
    Task<Product> CreateAsync(Product product);
    
    /// <summary>
    /// Actualiza un producto existente
    /// </summary>
    Task<Product?> UpdateAsync(int id, Product product);
    
    /// <summary>
    /// Elimina un producto
    /// </summary>
    Task<bool> DeleteAsync(int id);
    
    /// <summary>
    /// Verifica si existe un producto
    /// </summary>
    Task<bool> ExistsAsync(int id);
}