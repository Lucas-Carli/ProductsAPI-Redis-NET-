using ProductsApi.Repositories;
using ProductsApi.Service;
using StackExchange.Redis;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// ════════════════════════════════════════════════════════════
// 1. CONFIGURACIÓN DE SERVICIOS (Dependency Injection)
// ════════════════════════════════════════════════════════════

// ───────────────────────────────────────────────────────────
// REDIS - Configuración de caché
// ───────────────────────────────────────────────────────────
var redisConnection = builder.Configuration.GetConnectionString("Redis") 
    ?? "localhost:6379";

builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
{
    var logger = sp.GetRequiredService<ILogger<Program>>();
    
    try
    {
        var configuration = ConfigurationOptions.Parse(redisConnection);
        configuration.AbortOnConnectFail = false; // No fallar si Redis no está disponible
        configuration.ConnectTimeout = 5000;      // 5 segundos timeout
        configuration.SyncTimeout = 5000;
        
        var redis = ConnectionMultiplexer.Connect(configuration);
        
        logger.LogInformation("✅ Conectado a Redis: {Endpoint}", redisConnection);
        
        return redis;
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "❌ No se pudo conectar a Redis. La app funcionará sin caché.");
        
        // Retornar una conexión "dummy" para que la app no falle
        // En producción podrías usar un CircuitBreaker pattern
        throw new InvalidOperationException(
            "Redis no está disponible. Por favor inicia Redis con: redis-server", ex);
    }
});

// ───────────────────────────────────────────────────────────
// DEPENDENCY INJECTION - Registrar servicios
// ───────────────────────────────────────────────────────────

// Repository (Singleton porque usa lista en memoria)
builder.Services.AddSingleton<IProductRepository, InMemoryProductRepository>();

// Cache Service (Scoped - una instancia por request)
builder.Services.AddScoped<ICacheService, RedisCacheService>();

// Product Service (Scoped - una instancia por request)
builder.Services.AddScoped<IProductService, ProductService>();

// ───────────────────────────────────────────────────────────
// CONTROLLERS - Configuración de API
// ───────────────────────────────────────────────────────────
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // Configuración de serialización JSON
        options.JsonSerializerOptions.PropertyNamingPolicy = 
            System.Text.Json.JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.WriteIndented = true; // JSON legible en desarrollo
    });

// ───────────────────────────────────────────────────────────
// SWAGGER - Documentación automática de la API
// ───────────────────────────────────────────────────────────
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Products API con Redis Cache",
        Version = "v1",
        Description = @"
            API REST para gestión de productos con implementación de Cache-Aside Pattern usando Redis.
            
            **Características:**
            - CRUD completo de productos
            - Cache automático con Redis
            - TTL (Time To Live) configurable
            - Invalidación inteligente de caché
            - Documentación con Swagger/OpenAPI
            
            **Endpoints disponibles:**
            - GET    /api/products        → Lista todos los productos
            - GET    /api/products/{id}   → Obtiene un producto específico
            - POST   /api/products        → Crea un nuevo producto
            - PATCH  /api/products/{id}   → Actualiza parcialmente un producto
            - DELETE /api/products/{id}   → Elimina un producto
        ",
        Contact = new OpenApiContact
        {
            Name = "Tu Nombre",
            Email = "tu@email.com",
            Url = new Uri("https://github.com/tu-usuario")
        }
    });

    // Incluir comentarios XML en Swagger (opcional pero recomendado)
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

// ───────────────────────────────────────────────────────────
// CORS - Permitir llamadas desde frontend
// ───────────────────────────────────────────────────────────
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// ════════════════════════════════════════════════════════════
// 2. BUILD de la aplicación
// ════════════════════════════════════════════════════════════
var app = builder.Build();

// ════════════════════════════════════════════════════════════
// 3. MIDDLEWARE PIPELINE (orden importa!)
// ════════════════════════════════════════════════════════════

// Swagger - Solo en desarrollo (como profiles en Spring)
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Products API v1");
        options.RoutePrefix = string.Empty; // Swagger en la raíz: http://localhost:5000
    });
}

// HTTPS redirection
app.UseHttpsRedirection();

// CORS
app.UseCors("AllowAll");

// Authentication (si lo agregas después)
// app.UseAuthentication();

// Authorization
app.UseAuthorization();

// Mapear controladores
app.MapControllers();

// ════════════════════════════════════════════════════════════
// 4. LOGGING de inicio
// ════════════════════════════════════════════════════════════
var logger = app.Services.GetRequiredService<ILogger<Program>>();
logger.LogInformation("🚀 Products API iniciando...");
logger.LogInformation("📝 Swagger UI disponible en: http://localhost:5000");
logger.LogInformation("🔗 Redis connection: {Redis}", redisConnection);

// ════════════════════════════════════════════════════════════
// 5. EJECUTAR la aplicación
// ════════════════════════════════════════════════════════════
app.Run();

// Hacer Program accesible para tests de integración
public partial class Program { }