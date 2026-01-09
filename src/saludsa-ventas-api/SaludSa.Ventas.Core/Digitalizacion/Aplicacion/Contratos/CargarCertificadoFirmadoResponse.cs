namespace SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;

/// <summary>
/// Response de la carga de certificado firmado
/// </summary>
public record CargarCertificadoFirmadoResponse
{
    /// <summary>
    /// ID del certificado
    /// </summary>
    public Guid IdCertificado { get; init; }

    /// <summary>
    /// Nombre original del archivo
    /// </summary>
    public string NombreArchivoOriginal { get; init; } = string.Empty;

    /// <summary>
    /// Nombre asignado en el repositorio externo
    /// </summary>
    public string NombreArchivoRepositorio { get; init; } = string.Empty;

    /// <summary>
    /// Ruta completa del archivo almacenado
    /// </summary>
    public string RutaArchivo { get; init; } = string.Empty;

    /// <summary>
    /// Tamaño del archivo en bytes
    /// </summary>
    public long TamañoBytes { get; init; }

    /// <summary>
    /// Fecha y hora de carga
    /// </summary>
    public DateTime FechaCarga { get; init; }

    /// <summary>
    /// Mensaje de confirmación
    /// </summary>
    public string Mensaje { get; init; } = string.Empty;
}

