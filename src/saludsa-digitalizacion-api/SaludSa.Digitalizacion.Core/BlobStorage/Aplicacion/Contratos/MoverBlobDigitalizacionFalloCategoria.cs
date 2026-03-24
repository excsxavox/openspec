namespace SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;

/// <summary>
/// Clasifica el fallo de <see cref="ResultadoMoverBlobDigitalizacion"/> para mapear a HTTP o gRPC.
/// </summary>
public enum MoverBlobDigitalizacionFalloCategoria
{
    /// <summary>
    /// Parámetros inválidos o transición de carpetas no permitida.
    /// </summary>
    Validacion,

    /// <summary>
    /// El blob de origen no existe.
    /// </summary>
    OrigenNoExiste,

    /// <summary>
    /// Ya existe un blob en la ruta de destino.
    /// </summary>
    DestinoExiste,

    /// <summary>
    /// Fallo no previsto al acceder al almacenamiento.
    /// </summary>
    ErrorInterno
}
