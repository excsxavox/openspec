namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Servicio para ejecutar llamadas HTTP a endpoints externos mediante la API de conexión externa
/// </summary>
public interface IServicioConexionExterna
{
    /// <summary>
    /// Ejecuta una llamada HTTP GET a un endpoint externo mediante la API de conexión externa
    /// </summary>
    /// <param name="url">URL absoluta del endpoint a llamar</param>
    /// <param name="encabezados">Encabezados HTTP opcionales a enviar (ej: Authorization Bearer token)</param>
    /// <param name="timeoutSegundos">Tiempo máximo de espera en segundos (default: 30)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta de la llamada externa con código de estado, encabezados y contenido</returns>
    Task<LlamadaExternaRespuesta> EjecutarGetAsync(
        string url,
        Dictionary<string, string>? encabezados = null,
        int timeoutSegundos = 30,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta una llamada HTTP POST a un endpoint externo mediante la API de conexión externa
    /// </summary>
    /// <param name="url">URL absoluta del endpoint a llamar</param>
    /// <param name="cuerpo">Cuerpo de la solicitud (JSON, XML, texto plano, etc.)</param>
    /// <param name="contentType">Content-Type del cuerpo (default: application/json)</param>
    /// <param name="encabezados">Encabezados HTTP opcionales a enviar</param>
    /// <param name="timeoutSegundos">Tiempo máximo de espera en segundos (default: 30)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta de la llamada externa con código de estado, encabezados y contenido</returns>
    Task<LlamadaExternaRespuesta> EjecutarPostAsync(
        string url,
        string? cuerpo = null,
        string? contentType = null,
        Dictionary<string, string>? encabezados = null,
        int timeoutSegundos = 30,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Respuesta de una llamada HTTP a un endpoint externo
/// </summary>
public class LlamadaExternaRespuesta
{
    /// <summary>
    /// Código de estado HTTP de la respuesta externa
    /// </summary>
    public int CodigoEstado { get; set; }

    /// <summary>
    /// Encabezados de respuesta devueltos por el servicio externo
    /// </summary>
    public Dictionary<string, string> Encabezados { get; set; } = new();

    /// <summary>
    /// Contenido de la respuesta como string (deserializado desde bytes)
    /// </summary>
    public string Contenido { get; set; } = string.Empty;

    /// <summary>
    /// Media type del contenido (Content-Type) de la respuesta
    /// </summary>
    public string? TipoContenido { get; set; }
}
