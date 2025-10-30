namespace ProductsApi.DTOs;

// record es como:
// public record CreateProductDto(String name, String description);
// Pero con validaciones

using System.ComponentModel.DataAnnotations;

public record CreateProductDto
{
    [Required(ErrorMessage = "El nombre es requerido")]
    [StringLength(100, MinimumLength = 3)]
    public string Name { get; init; } = string.Empty;

    [StringLength(500)]
    public string Description { get; init; } = string.Empty;

    [Required]
    [Range(0.01, double.MaxValue)]
    public decimal Price { get; init; }

    [Required]
    [Range(0, int.MaxValue)]
    public int Stock { get; init; }
}

// UpdateDto permite actualizaciones parciales (PATCH)
public record UpdateProductDto
{
    public string? Name { get; init; }      // Todos nullable
    public string? Description { get; init; }
    public decimal? Price { get; init; }
    public int? Stock { get; init; }
}

// DTO de respuesta (lo que devuelve la API)
public record ProductResponseDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public decimal Price { get; init; }
    public int Stock { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
}