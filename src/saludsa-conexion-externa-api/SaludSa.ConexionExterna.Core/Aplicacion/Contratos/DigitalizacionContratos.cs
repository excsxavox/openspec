using System.Text.Json.Serialization;

namespace SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

/// <summary>
/// Resultado de la operación de obtener el nombre de archivo de digitalización.
/// Permite reenviar la respuesta del servicio externo (text/plain o JSON de error) sin modificar.
/// </summary>
public record ResultadoObtenerNombreArchivoDigitalizacion
{
    /// <summary>
    /// Código de estado HTTP devuelto por el servicio externo.
    /// </summary>
    public int CodigoEstado { get; init; }

    /// <summary>
    /// Media type del contenido (ej: text/plain, application/json).
    /// </summary>
    public string? TipoContenido { get; init; }

    /// <summary>
    /// Contenido de la respuesta en bytes (nombre de archivo en UTF-8 o cuerpo JSON de error).
    /// </summary>
    public byte[] Contenido { get; init; } = Array.Empty<byte>();
}

/// <summary>
/// Respuesta JSON del API externo getFileName (digitalización).
/// Estructura: status, data.file_name, error, message.
/// </summary>
public record RespuestaGetFileNameDigitalizacion
{
    /// <summary>
    /// Indica si la operación fue exitosa.
    /// </summary>
    [JsonPropertyName("status")]
    public bool Status { get; init; }

    /// <summary>
    /// Datos con el nombre del archivo cuando status es true.
    /// </summary>
    [JsonPropertyName("data")]
    public DatosNombreArchivoDigitalizacion? Data { get; init; }

    /// <summary>
    /// Información de error cuando status es false.
    /// </summary>
    [JsonPropertyName("error")]
    public ErrorGetFileNameDigitalizacion? Error { get; init; }

    /// <summary>
    /// Mensaje de la respuesta.
    /// </summary>
    [JsonPropertyName("message")]
    public string? Message { get; init; }
}

/// <summary>
/// Datos que contienen el nombre del archivo en la respuesta getFileName.
/// </summary>
public record DatosNombreArchivoDigitalizacion
{
    /// <summary>
    /// Nombre del archivo de digitalización.
    /// </summary>
    [JsonPropertyName("file_name")]
    public string? FileName { get; init; }
}

/// <summary>
/// Información de error en la respuesta getFileName.
/// </summary>
public record ErrorGetFileNameDigitalizacion
{
    /// <summary>
    /// Código de error.
    /// </summary>
    [JsonPropertyName("code")]
    public int Code { get; init; }

    /// <summary>
    /// Título del error.
    /// </summary>
    [JsonPropertyName("title")]
    public string? Title { get; init; }

    /// <summary>
    /// Mensaje del error.
    /// </summary>
    [JsonPropertyName("message")]
    public string? Message { get; init; }

    /// <summary>
    /// Mensaje de depuración.
    /// </summary>
    [JsonPropertyName("debugMessage")]
    public string? DebugMessage { get; init; }
}
