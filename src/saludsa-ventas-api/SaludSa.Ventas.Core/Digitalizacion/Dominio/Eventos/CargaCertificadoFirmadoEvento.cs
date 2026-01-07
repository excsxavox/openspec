using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Ventas.Core.Digitalizacion.Dominio.Eventos;

/// <summary>
/// Evento de auditoría para la carga de certificado firmado
/// </summary>
public class CargaCertificadoFirmadoEvento : AuditoriaEventoBase
{
    public CargaCertificadoFirmadoEvento()
    {
        TipoEvento = "auditoria.digitalizacion.certificado.cargado";
    }

    /// <summary>
    /// ID del certificado asociado
    /// </summary>
    public Guid IdCertificado { get; set; }

    /// <summary>
    /// ID de la venta
    /// </summary>
    public Guid IdVenta { get; set; }

    /// <summary>
    /// ID del sponsor
    /// </summary>
    public long IdSponsor { get; set; }

    /// <summary>
    /// Nombre original del archivo
    /// </summary>
    public string NombreArchivoOriginal { get; set; } = string.Empty;

    /// <summary>
    /// Nombre asignado en el repositorio externo
    /// </summary>
    public string? NombreArchivoRepositorio { get; set; }

    /// <summary>
    /// Estado de la carga (EXITO/ERROR)
    /// </summary>
    public string EstadoCarga { get; set; } = string.Empty;

    /// <summary>
    /// Tamaño del archivo en bytes
    /// </summary>
    public long? TamañoBytes { get; set; }
}

