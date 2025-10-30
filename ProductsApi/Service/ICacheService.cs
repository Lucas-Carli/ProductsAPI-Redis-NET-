namespace ProductsApi.Service;

/// <summary>
/// Interfaz del servicio de caché
/// Abstrae la implementación específica (Redis, Memcached, etc.)
/// Facilita testing y permite cambiar la implementación sin afectar el código
/// </summary>
public interface ICacheService
{
    /// <summary>
    /// Obtiene un valor de la caché
    /// </summary>
    /// <typeparam name="T">Tipo del objeto a recuperar</typeparam>
    /// <param name="key">Clave única del valor en caché</param>
    /// <returns>El objeto deserializado o null si no existe</returns>
    Task<T?> GetAsync<T>(string key);

    /// <summary>
    /// Guarda un valor en la caché con tiempo de expiración opcional
    /// </summary>
    /// <typeparam name="T">Tipo del objeto a guardar</typeparam>
    /// <param name="key">Clave única</param>
    /// <param name="value">Valor a cachear</param>
    /// <param name="expiration">Tiempo de vida (TTL). Si es null, usa valor por defecto</param>
    Task SetAsync<T>(string key, T value, TimeSpan? expiration = null);

    /// <summary>
    /// Elimina un valor específico de la caché
    /// </summary>
    /// <param name="key">Clave del valor a eliminar</param>
    Task RemoveAsync(string key);

    /// <summary>
    /// Elimina múltiples valores que coincidan con un patrón
    /// Útil para invalidar caché relacionada (ej: "product:*")
    /// </summary>
    /// <param name="pattern">Patrón de búsqueda (wildcards: *)</param>
    Task RemoveByPatternAsync(string pattern);
}