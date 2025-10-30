using Microsoft.AspNetCore.Mvc;
using ProductsApi.DTOs;
using ProductsApi.Service;

namespace ProductsApi.Controller;

/// <summary>
/// Controlador REST para gestión de productos
/// Equivalente a @RestController en Spring Boot
/// 
/// Endpoints:
/// GET    /api/products          → Lista todos
/// GET    /api/products/{id}     → Obtiene uno
/// POST   /api/products          → Crea nuevo
/// PATCH  /api/products/{id}     → Actualiza parcial
/// DELETE /api/products/{id}     → Elimina
/// </summary>
[ApiController]                        // Habilita validación automática, binding, etc.
[Route("api/[controller]")]            // Ruta base: /api/products
[Produces("application/json")]         // Respuestas en JSON
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;
    private readonly ILogger<ProductsController> _logger;

    // Constructor Injection (como @Autowired en Spring)
    public ProductsController(
        IProductService productService,
        ILogger<ProductsController> logger)
    {
        _productService = productService;
        _logger = logger;
    }

    /// <summary>
    /// Obtiene todos los productos
    /// </summary>
    /// <returns>Lista de productos</returns>
    /// <response code="200">Lista de productos obtenida exitosamente</response>
    /// <remarks>
    /// Ejemplo de request:
    /// 
    ///     GET /api/products
    /// 
    /// </remarks>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<ProductResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<ProductResponseDto>>> GetAll()
    {
        _logger.LogInformation("GET /api/products - Obteniendo todos los productos");
        
        var products = await _productService.GetAllAsync();
        
        return Ok(products); // 200 OK
    }

    /// <summary>
    /// Obtiene un producto específico por su ID
    /// </summary>
    /// <param name="id">ID del producto</param>
    /// <returns>Producto solicitado</returns>
    /// <response code="200">Producto encontrado</response>
    /// <response code="404">Producto no encontrado</response>
    /// <remarks>
    /// Ejemplo de request:
    /// 
    ///     GET /api/products/1
    /// 
    /// </remarks>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ProductResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductResponseDto>> GetById(int id)
    {
        _logger.LogInformation("GET /api/products/{Id} - Obteniendo producto", id);
        
        var product = await _productService.GetByIdAsync(id);
        
        if (product == null)
        {
            _logger.LogWarning("Producto {Id} no encontrado", id);
            return NotFound(new 
            { 
                message = $"Producto con ID {id} no encontrado",
                timestamp = DateTime.UtcNow
            });
        }

        return Ok(product); // 200 OK
    }

    /// <summary>
    /// Crea un nuevo producto
    /// </summary>
    /// <param name="dto">Datos del producto a crear</param>
    /// <returns>Producto creado con su ID asignado</returns>
    /// <response code="201">Producto creado exitosamente</response>
    /// <response code="400">Datos inválidos</response>
    /// <remarks>
    /// Ejemplo de request:
    /// 
    ///     POST /api/products
    ///     {
    ///         "name": "iPad Pro 12.9",
    ///         "description": "Tablet de última generación",
    ///         "price": 1099.99,
    ///         "stock": 25
    ///     }
    /// 
    /// </remarks>
    [HttpPost]
    [ProducesResponseType(typeof(ProductResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProductResponseDto>> Create([FromBody] CreateProductDto dto)
    {
        _logger.LogInformation("POST /api/products - Creando producto: {Name}", dto.Name);
        
        // ModelState.IsValid valida automáticamente las anotaciones [Required], [Range], etc.
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState); // 400 Bad Request con errores de validación
        }

        var product = await _productService.CreateAsync(dto);
        
        // 201 Created con header "Location" apuntando al nuevo recurso
        return CreatedAtAction(
            nameof(GetById),                // Nombre del método que retorna el recurso
            new { id = product.Id },        // Parámetros de ruta
            product                         // Body de respuesta
        );
        // Header: Location: /api/products/5
    }

    /// <summary>
    /// Actualiza parcialmente un producto existente (HTTP PATCH)
    /// Solo actualiza los campos enviados en el request
    /// </summary>
    /// <param name="id">ID del producto a actualizar</param>
    /// <param name="dto">Campos a actualizar (todos opcionales)</param>
    /// <returns>Producto actualizado</returns>
    /// <response code="200">Producto actualizado exitosamente</response>
    /// <response code="400">Datos inválidos</response>
    /// <response code="404">Producto no encontrado</response>
    /// <remarks>
    /// Ejemplo de request (actualización parcial):
    /// 
    ///     PATCH /api/products/1
    ///     {
    ///         "price": 899.99,
    ///         "stock": 5
    ///     }
    /// 
    /// Solo se actualizan "price" y "stock", el resto queda igual
    /// </remarks>
    [HttpPatch("{id}")]
    [ProducesResponseType(typeof(ProductResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductResponseDto>> Update(
        int id, 
        [FromBody] UpdateProductDto dto)
    {
        _logger.LogInformation("PATCH /api/products/{Id} - Actualizando producto", id);
        
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var product = await _productService.UpdateAsync(id, dto);
        
        if (product == null)
        {
            _logger.LogWarning("Producto {Id} no encontrado para actualización", id);
            return NotFound(new 
            { 
                message = $"Producto con ID {id} no encontrado",
                timestamp = DateTime.UtcNow
            });
        }

        return Ok(product); // 200 OK
    }

    /// <summary>
    /// Elimina un producto
    /// </summary>
    /// <param name="id">ID del producto a eliminar</param>
    /// <returns>Sin contenido si es exitoso</returns>
    /// <response code="204">Producto eliminado exitosamente</response>
    /// <response code="404">Producto no encontrado</response>
    /// <remarks>
    /// Ejemplo de request:
    /// 
    ///     DELETE /api/products/1
    /// 
    /// </remarks>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        _logger.LogInformation("DELETE /api/products/{Id} - Eliminando producto", id);
        
        var deleted = await _productService.DeleteAsync(id);
        
        if (!deleted)
        {
            _logger.LogWarning("Producto {Id} no encontrado para eliminación", id);
            return NotFound(new 
            { 
                message = $"Producto con ID {id} no encontrado",
                timestamp = DateTime.UtcNow
            });
        }

        // 204 No Content - éxito sin body de respuesta
        return NoContent();
    }
}