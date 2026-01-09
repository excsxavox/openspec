namespace SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;

/// <summary>
/// Request para cargar un certificado firmado
/// </summary>
public record CargarCertificadoFirmadoRequest
{
    /// <summary>
    /// ID del certificado asociado a la venta
    /// </summary>
    public Guid IdCertificado { get; init; }

    /// <summary>
    /// ID de la venta
    /// </summary>
    public Guid IdVenta { get; init; }

    /// <summary>
    /// ID del sponsor (empresa)
    /// </summary>
    public long IdSponsor { get; init; }

    /// <summary>
    /// Archivo del certificado firmado en formato base64
    /// </summary>
    public string ArchivoBase64 { get; init; } = string.Empty;

    /// <summary>
    /// Nombre del archivo original
    /// </summary>
    public string NombreArchivo { get; init; } = string.Empty;

    /// <summary>
    /// Content type del archivo (application/pdf, image/jpeg, image/png)
    /// Opcional: se detecta automáticamente desde la extensión del archivo o desde los bytes del archivo
    /// </summary>
    public string? ContentType { get; init; }
}

