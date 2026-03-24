namespace SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;

/// <summary>
/// Solicitud para mover un archivo entre subcarpetas de la estructura de digitalización (misma raíz de sponsor).
/// </summary>
public class MoverBlobDigitalizacionDto
{
    /// <summary>
    /// Nombre de la carpeta raíz del sponsor (se sanitiza igual que al crear la estructura).
    /// </summary>
    public string NombreCarpetaRaiz { get; set; } = string.Empty;

    /// <summary>
    /// Carpeta origen: ACTUALIZADOS, DESTINO o ELIMINADOS (se normaliza a mayúsculas).
    /// </summary>
    public string CarpetaOrigen { get; set; } = string.Empty;

    /// <summary>
    /// Carpeta destino: ACTUALIZADOS, DESTINO o ELIMINADOS (se normaliza a mayúsculas).
    /// </summary>
    public string CarpetaDestino { get; set; } = string.Empty;

    /// <summary>
    /// Ruta del archivo relativa a la carpeta origen (por ejemplo <c>venta123/doc.pdf</c>).
    /// </summary>
    public string RutaRelativaBlob { get; set; } = string.Empty;

    /// <summary>
    /// Contenedor; si está vacío el servicio usa el predeterminado (certificados).
    /// </summary>
    public string? Contenedor { get; set; }

    /// <summary>
    /// Opcional: nombre del secreto en Key Vault con la cadena de conexión.
    /// </summary>
    public string? NombreConexion { get; set; }
}
