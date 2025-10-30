namespace ProductsApi.Model;

// En Java sería:
// @Entity
// public class Product {
//     @Id
//     private Long id;
//     private String name;
//     // ... getters y setters
// }

// En C# es más conciso:
public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; } // ? = nullable
}