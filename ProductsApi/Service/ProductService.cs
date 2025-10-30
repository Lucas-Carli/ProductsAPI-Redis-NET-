using ProductsApi.DTOs;
using ProductsApi.Model;
using ProductsApi.Repositories;

namespace ProductsApi.Service;

/// <summary>
/// Servicio de productos con implementación del patrón Cache-Aside
/// 
/// Cache-Aside Pattern (también llamado Lazy Loading):
/// 1. La aplicación intenta leer de caché primero
/// 2. Si hay cache MISS, lee de la BD
/// 3. Guarda el resultado en caché para futuras consultas
/// 4. En operaciones de escritura, invalida la caché
/// </summary>
public class ProductService : IProductService
{
    private readonly IProductRepository _repository;
    private readonly ICacheService _cache;
    private readonly ILogger<ProductService> _logger;

    // Constantes para las keys de Redis
    private const string CacheKeyPrefix = "product:";      // product:1, product:2, etc.
    private const string CacheKeyAll = "products:all";     // Lista completa
    
    // TTL (Time To Live) - Tiempo de expiración de caché
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(10);

    public ProductService(
        IProductRepository repository,
        ICacheService cache,
        ILogger<ProductService> logger)
    {
        _repository = repository;
        _cache = cache;
        _logger = logger;
    }

    /// <summary>
    /// GET BY ID - Implementación de Cache-Aside Pattern
    /// 
    /// Flujo:
    /// 1. Intentar leer de Redis (rápido - ~1ms)
    /// 2. Si existe (HIT): retornar inmediatamente
    /// 3. Si no existe (MISS): 
    ///    a. Leer de BD (lento - ~100ms)
    ///    b. Guardar en Redis para próximas consultas
    ///    c. Retornar resultado
    /// </summary>
    public async Task<ProductResponseDto?> GetByIdAsync(int id)
    {
        var cacheKey = $"{CacheKeyPrefix}{id}"; // "product:1"

        // PASO 1: Intentar leer de caché
        var cachedProduct = await _cache.GetAsync<ProductResponseDto>(cacheKey);
        
        if (cachedProduct != null)
        {
            // ✅ CACHE HIT - Retornar inmediatamente
            _logger.LogInformation("✅ Cache HIT - Producto {Id} obtenido de Redis", id);
            return cachedProduct;
        }

        // ❌ CACHE MISS - Leer de BD
        _logger.LogInformation("❌ Cache MISS - Producto {Id}, consultando BD", id);
        
        var product = await _repository.GetByIdAsync(id);
        
        if (product == null)
        {
            // No existe el producto
            return null;
        }

        var response = MapToDto(product);

        // PASO 2: Guardar en caché para futuras consultas
        await _cache.SetAsync(cacheKey, response, CacheDuration);
        _logger.LogInformation("💾 Producto {Id} guardado en caché (TTL: {TTL}min)", 
            id, CacheDuration.TotalMinutes);
        
        return response;
    }

    /// <summary>
    /// GET ALL - Cache de lista completa
    /// </summary>
    public async Task<IEnumerable<ProductResponseDto>> GetAllAsync()
    {
        // Intentar obtener de caché
        var cachedProducts = await _cache.GetAsync<IEnumerable<ProductResponseDto>>(CacheKeyAll);
        
        if (cachedProducts != null)
        {
            _logger.LogInformation("✅ Cache HIT - Lista de productos obtenida de Redis");
            return cachedProducts;
        }

        // Cache miss - consultar BD
        _logger.LogInformation("❌ Cache MISS - Lista de productos, consultando BD");
        
        var products = await _repository.GetAllAsync();
        var response = products.Select(MapToDto).ToList();

        // Guardar en caché
        await _cache.SetAsync(CacheKeyAll, response, CacheDuration);
        _logger.LogInformation("💾 Lista de productos guardada en caché");

        return response;
    }

    /// <summary>
    /// CREATE - Invalida caché de lista
    /// 
    /// ¿Por qué invalidar?
    /// - Hay un nuevo producto, la lista "products:all" está desactualizada
    /// - Próxima consulta hará cache miss y traerá datos frescos de BD
    /// </summary>
    public async Task<ProductResponseDto> CreateAsync(CreateProductDto dto)
    {
        // Mapear DTO a entidad
        var product = new Product
        {
            Name = dto.Name,
            Description = dto.Description,
            Price = dto.Price,
            Stock = dto.Stock
        };

        // Guardar en BD
        var created = await _repository.CreateAsync(product);
        
        // 🗑️ INVALIDAR caché de lista (ahora está desactualizada)
        await _cache.RemoveAsync(CacheKeyAll);
        
        _logger.LogInformation("✅ Producto {Id} creado. Caché de lista invalidada", created.Id);

        return MapToDto(created);
    }

    /// <summary>
    /// UPDATE - Invalida caché específica y de lista
    /// 
    /// Cache Invalidation Strategy:
    /// - Eliminar "product:{id}" (datos viejos)
    /// - Eliminar "products:all" (lista desactualizada)
    /// - Próxima consulta traerá datos frescos
    /// </summary>
    public async Task<ProductResponseDto?> UpdateAsync(int id, UpdateProductDto dto)
    {
        // Obtener producto existente
        var existing = await _repository.GetByIdAsync(id);
        
        if (existing == null)
        {
            return null;
        }

        // Actualización PARCIAL - solo campos que vienen en el DTO
        // (por eso usamos nullable en UpdateProductDto)
        if (dto.Name != null) 
            existing.Name = dto.Name;
        
        if (dto.Description != null) 
            existing.Description = dto.Description;
        
        if (dto.Price.HasValue) 
            existing.Price = dto.Price.Value;
        
        if (dto.Stock.HasValue) 
            existing.Stock = dto.Stock.Value;

        // Guardar cambios
        var updated = await _repository.UpdateAsync(id, existing);
        
        if (updated == null)
        {
            return null;
        }

        // 🗑️ INVALIDAR caché
        var cacheKey = $"{CacheKeyPrefix}{id}";
        await _cache.RemoveAsync(cacheKey);        // Caché específica
        await _cache.RemoveAsync(CacheKeyAll);     // Caché de lista
        
        _logger.LogInformation("✅ Producto {Id} actualizado. Caché invalidada", id);

        return MapToDto(updated);
    }

    /// <summary>
    /// DELETE - Invalida caché específica y de lista
    /// </summary>
    public async Task<bool> DeleteAsync(int id)
    {
        var deleted = await _repository.DeleteAsync(id);
        
        if (!deleted)
        {
            return false;
        }

        // 🗑️ INVALIDAR caché
        var cacheKey = $"{CacheKeyPrefix}{id}";
        await _cache.RemoveAsync(cacheKey);
        await _cache.RemoveAsync(CacheKeyAll);
        
        _logger.LogInformation("✅ Producto {Id} eliminado. Caché invalidada", id);

        return true;
    }

    /// <summary>
    /// Mapea de entidad de dominio a DTO de respuesta
    /// Separa el modelo interno de lo que exponemos en la API
    /// </summary>
    private static ProductResponseDto MapToDto(Product product) => new()
    {
        Id = product.Id,
        Name = product.Name,
        Description = product.Description,
        Price = product.Price,
        Stock = product.Stock,
        CreatedAt = product.CreatedAt,
        UpdatedAt = product.UpdatedAt
    };
}