using ProductsApi.Model;

namespace ProductsApi.Repositories;

/// <summary>
/// Implementación en memoria del repositorio de productos
/// Simula una base de datos para desarrollo/testing
/// En producción, usarías Entity Framework Core con SQL Server, PostgreSQL, etc.
/// </summary>
public class InMemoryProductRepository : IProductRepository
{
    // Lista thread-safe que simula la tabla de productos
    private readonly List<Product> _products = new();
    
    // Generador de IDs auto-incrementales
    private int _nextId = 1;
    
    // Semáforo para operaciones thread-safe (como synchronized en Java)
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    public InMemoryProductRepository()
    {
        // Inicializar con datos de prueba
        SeedData();
    }

    /// <summary>
    /// Carga datos iniciales (como data.sql en Spring Boot)
    /// </summary>
    private void SeedData()
    {
        _products.AddRange(new[]
        {
            new Product
            {
                Id = _nextId++,
                Name = "Laptop Dell XPS 15",
                Description = "Laptop de alto rendimiento para desarrollo",
                Price = 1299.99m,
                Stock = 10,
                CreatedAt = DateTime.UtcNow
            },
            new Product
            {
                Id = _nextId++,
                Name = "Mouse Logitech MX Master 3",
                Description = "Mouse ergonómico inalámbrico",
                Price = 99.99m,
                Stock = 50,
                CreatedAt = DateTime.UtcNow
            },
            new Product
            {
                Id = _nextId++,
                Name = "Teclado Mecánico Keychron K2",
                Description = "Teclado mecánico compacto para programadores",
                Price = 89.99m,
                Stock = 30,
                CreatedAt = DateTime.UtcNow
            },
            new Product
            {
                Id = _nextId++,
                Name = "Monitor LG UltraWide 34''",
                Description = "Monitor ultrawide 21:9 para productividad",
                Price = 599.99m,
                Stock = 15,
                CreatedAt = DateTime.UtcNow
            }
        });
    }

    public async Task<Product?> GetByIdAsync(int id)
    {
        await _semaphore.WaitAsync(); // Lock
        try
        {
            // Simulamos latencia de BD (100ms)
            await Task.Delay(100);
            
            // LINQ: similar a Stream API en Java
            return _products.FirstOrDefault(p => p.Id == id);
        }
        finally
        {
            _semaphore.Release(); // Unlock
        }
    }

    public async Task<IEnumerable<Product>> GetAllAsync()
    {
        await _semaphore.WaitAsync();
        {
            await Task.Delay(100); // Simular latencia
            
            // Retornar copia para evitar modificaciones externas
            return _products.ToList();
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task<Product> CreateAsync(Product product)
    {
        await _semaphore.WaitAsync();
        try
        {
            // Asignar ID auto-incremental
            product.Id = _nextId++;
            product.CreatedAt = DateTime.UtcNow;
            product.UpdatedAt = null;
            
            _products.Add(product);
            
            await Task.Delay(50); // Simular latencia de escritura
            
            return product;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task<Product?> UpdateAsync(int id, Product product)
    {
        await _semaphore.WaitAsync();
        try
        {
            var existing = _products.FirstOrDefault(p => p.Id == id);
            
            if (existing == null)
            {
                return null;
            }

            // Actualizar campos
            existing.Name = product.Name;
            existing.Description = product.Description;
            existing.Price = product.Price;
            existing.Stock = product.Stock;
            existing.UpdatedAt = DateTime.UtcNow;

            await Task.Delay(50);
            
            return existing;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task<bool> DeleteAsync(int id)
    {
        await _semaphore.WaitAsync();
        try
        {
            var product = _products.FirstOrDefault(p => p.Id == id);
            
            if (product == null)
            {
                return false;
            }

            _products.Remove(product);
            
            await Task.Delay(50);
            
            return true;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task<bool> ExistsAsync(int id)
    {
        await _semaphore.WaitAsync();
        try
        {
            await Task.Delay(10);
            
            // LINQ: .Any() es como .anyMatch() en Java Stream
            return _products.Any(p => p.Id == id);
        }
        finally
        {
            _semaphore.Release();
        }
    }
}