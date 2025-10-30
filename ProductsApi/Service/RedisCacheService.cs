using StackExchange.Redis;
using System.Text.Json;

namespace ProductsApi.Service;

/// <summary>
/// Implementación del servicio de caché usando Redis
/// Patrón: Cache-Aside (la aplicación gestiona la caché manualmente)
/// </summary>
public class RedisCacheService : ICacheService
{
    private readonly IConnectionMultiplexer _redis;
    private readonly IDatabase _db;
    private readonly ILogger<RedisCacheService> _logger;
    
    // Configuración de serialización JSON
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase, // camelCase en JSON
        WriteIndented = false // Sin espacios (más compacto)
    };

    // TTL por defecto: 5 minutos
    private static readonly TimeSpan DefaultExpiration = TimeSpan.FromMinutes(5);

    public RedisCacheService(
        IConnectionMultiplexer redis,
        ILogger<RedisCacheService> logger)
    {
        _redis = redis;
        _db = redis.GetDatabase(); // Database 0 por defecto
        _logger = logger;
    }

    /// <summary>
    /// Obtiene un valor de Redis y lo deserializa
    /// </summary>
    public async Task<T?> GetAsync<T>(string key)
    {
        try
        {
            // Leer de Redis (operación O(1))
            var value = await _db.StringGetAsync(key);
            
            if (!value.HasValue)
            {
                _logger.LogDebug("Cache MISS para key: {Key}", key);
                return default; // null para reference types
            }

            _logger.LogDebug("Cache HIT para key: {Key}", key);
            
            // Deserializar JSON a objeto
            return JsonSerializer.Deserialize<T>(value!, _jsonOptions);
        }
        catch (Exception ex)
        {
            // Si Redis falla, no romper la app (degradación elegante)
            _logger.LogError(ex, "Error al leer de caché (key: {Key}). Continuando sin caché.", key);
            return default;
        }
    }

    /// <summary>
    /// Serializa y guarda en Redis con TTL
    /// </summary>
    public async Task SetAsync<T>(string key, T value, TimeSpan? expiration = null)
    {
        try
        {
            // Serializar objeto a JSON
            var json = JsonSerializer.Serialize(value, _jsonOptions);
            
            var ttl = expiration ?? DefaultExpiration;
            
            // Guardar en Redis con expiración
            var success = await _db.StringSetAsync(key, json, ttl);

            if (success)
            {
                _logger.LogDebug("Valor cacheado: {Key} (TTL: {TTL}s)", key, ttl.TotalSeconds);
            }
            else
            {
                _logger.LogWarning("No se pudo cachear: {Key}", key);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al escribir en caché (key: {Key})", key);
            // No lanzar excepción - la app debe funcionar sin caché
        }
    }

    /// <summary>
    /// Elimina una key específica
    /// </summary>
    public async Task RemoveAsync(string key)
    {
        try
        {
            var deleted = await _db.KeyDeleteAsync(key);
            
            if (deleted)
            {
                _logger.LogDebug("Key eliminada de caché: {Key}", key);
            }
            else
            {
                _logger.LogDebug("Key no existía en caché: {Key}", key);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar de caché (key: {Key})", key);
        }
    }

    /// <summary>
    /// Elimina múltiples keys por patrón
    /// Ejemplo: RemoveByPatternAsync("product:*") elimina product:1, product:2, etc.
    /// </summary>
    public async Task RemoveByPatternAsync(string pattern)
    {
        try
        {
            // Obtener servidor Redis
            var endpoints = _redis.GetEndPoints();
            var server = _redis.GetServer(endpoints.First());
            
            // Buscar keys que coincidan con el patrón
            // IMPORTANTE: En producción con millones de keys, usar SCAN en lugar de KEYS
            var keys = server.Keys(pattern: pattern).ToArray();
            
            if (keys.Length > 0)
            {
                await _db.KeyDeleteAsync(keys);
                _logger.LogDebug("Eliminadas {Count} keys con patrón: {Pattern}", keys.Length, pattern);
            }
            else
            {
                _logger.LogDebug("No se encontraron keys con patrón: {Pattern}", pattern);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar keys por patrón: {Pattern}", pattern);
        }
    }
}