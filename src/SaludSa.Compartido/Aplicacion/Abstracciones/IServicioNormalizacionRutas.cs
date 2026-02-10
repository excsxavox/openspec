namespace SaludSa.Compartido.Aplicacion.Abstracciones;

/// <summary>
/// Puerto para normalizar rutas API, convirtiendo parámetros a patrones
/// </summary>
public interface IServicioNormalizacionRutas
{
    /// <summary>
    /// Normaliza una ruta API removiendo parámetros y convirtiéndolos a patrones
    /// </summary>
    /// <param name="ruta">Ruta original (ej: "/api/usuarios/v1/123")</param>
    /// <param name="metodoHttp">Método HTTP (GET, POST, PUT, DELETE, etc.)</param>
    /// <returns>Ruta normalizada (ej: "/api/usuarios/v1/{id}")</returns>
    /// <example>
    /// "/api/usuarios/v1/123" → "/api/usuarios/v1/{id}"
    /// "/api/usuarios/v1/listar?page=1" → "/api/usuarios/v1/listar"
    /// </example>
    string NormalizarRuta(string ruta, string metodoHttp);
}
