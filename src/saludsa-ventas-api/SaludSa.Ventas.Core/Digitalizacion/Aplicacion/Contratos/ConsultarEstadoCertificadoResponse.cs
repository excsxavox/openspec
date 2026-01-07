namespace SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;

/// <summary>
/// Response para consultar el estado de un certificado cargado
/// </summary>
public record ConsultarEstadoCertificadoResponse
{
    /// <summary>
    /// ID del certificado
    /// </summary>
    public Guid IdCertificado { get; init; }

    /// <summary>
    /// Indica si el certificado está cargado
    /// </summary>
    public bool EstaCargado { get; init; }

    /// <summary>
    /// Nombre del archivo cargado (si existe)
    /// </summary>
    public string? NombreArchivo { get; init; }

    /// <summary>
    /// Fecha de carga (si existe)
    /// </summary>
    public DateTime? FechaCarga { get; init; }

    /// <summary>
    /// Tamaño del archivo en bytes (si existe)
    /// </summary>
    public long? TamañoBytes { get; init; }

    /// <summary>
    /// Ruta del archivo (si existe)
    /// </summary>
    public string? RutaArchivo { get; init; }
}

