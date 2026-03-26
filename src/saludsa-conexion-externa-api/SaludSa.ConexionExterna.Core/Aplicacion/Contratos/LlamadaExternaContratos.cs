namespace SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

/// <summary>
/// Solicitud para ejecutar una llamada HTTP a un endpoint externo.
/// </summary>
public class LlamadaExternaRequest
{
    /// <summary>
    /// URL absoluta del endpoint a llamar (ej: https://api.ejemplo.com/recurso).
    /// </summary>
    public string Url { get; set; } = string.Empty;

    /// <summary>
    /// Método HTTP: GET, POST, PUT, DELETE, PATCH, HEAD, OPTIONS.
    /// Por defecto: GET.
    /// </summary>
    public string Metodo { get; set; } = "GET";

    /// <summary>
    /// Encabezados HTTP opcionales a enviar en la solicitud externa.
    /// Clave: nombre del encabezado. Valor: valor del encabezado.
    /// </summary>
    public Dictionary<string, string>? Encabezados { get; set; }

    /// <summary>
    /// Cuerpo de la solicitud para métodos POST, PUT, PATCH.
    /// Puede ser texto plano o JSON.
    /// </summary>
    public string? Cuerpo { get; set; }

    /// <summary>
    /// Content-Type del cuerpo (ej: application/json, application/xml).
    /// Si no se especifica y hay cuerpo, se asume application/json.
    /// </summary>
    public string? ContentType { get; set; }

    /// <summary>
    /// Tiempo máximo de espera en segundos. Por defecto: 30.
    /// </summary>
    public int TimeoutSegundos { get; set; } = 30;
}

/// <summary>
/// Resultado de una llamada HTTP a un endpoint externo.
/// </summary>
public class LlamadaExternaRespuesta
{
    /// <summary>
    /// Código de estado HTTP de la respuesta externa.
    /// </summary>
    public int CodigoEstado { get; set; }

    /// <summary>
    /// Encabezados de respuesta devueltos por el servicio externo.
    /// Se incluyen los encabezados que son seguros de reenviar (excluyendo Connection, Transfer-Encoding, etc.).
    /// </summary>
    public Dictionary<string, string> Encabezados { get; set; } = new();

    /// <summary>
    /// Contenido de la respuesta en bytes (permite cualquier tipo de contenido).
    /// </summary>
    public byte[] Contenido { get; set; } = Array.Empty<byte>();

    /// <summary>
    /// Media type del contenido (Content-Type) de la respuesta.
    /// </summary>
    public string? TipoContenido { get; set; }
}
