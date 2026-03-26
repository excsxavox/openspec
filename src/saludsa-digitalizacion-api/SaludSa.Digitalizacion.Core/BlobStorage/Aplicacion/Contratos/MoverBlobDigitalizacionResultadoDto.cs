namespace SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;

/// <summary>
/// Resultado exitoso del movimiento de un blob entre carpetas de digitalización.
/// </summary>
public class MoverBlobDigitalizacionResultadoDto
{
    /// <summary>
    /// Contenedor efectivo usado.
    /// </summary>
    public string Contenedor { get; set; } = string.Empty;

    /// <summary>
    /// Ruta completa del blob antes del movimiento.
    /// </summary>
    public string NombreBlobOrigen { get; set; } = string.Empty;

    /// <summary>
    /// Ruta completa del blob después del movimiento.
    /// </summary>
    public string NombreBlobDestino { get; set; } = string.Empty;

    /// <summary>
    /// URI del blob en destino.
    /// </summary>
    public string UriDestino { get; set; } = string.Empty;
}
