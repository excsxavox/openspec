using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Digitalizacion.Core.Dominio.Entidades;

/// <summary>
/// Entidad para registrar auditoría de acciones en digitalización
/// </summary>
public class LogAuditoriaDigitalizacion : EntidadAuditable
{
    /// <summary>
    /// ID único del log
    /// </summary>
    public int IdLog { get; private set; }

    /// <summary>
    /// ID del usuario que realizó la acción
    /// </summary>
    public Guid IdUsuario { get; private set; }

    /// <summary>
    /// Fecha y hora de la acción
    /// </summary>
    public DateTime FechaHora { get; private set; }

    /// <summary>
    /// Acción realizada (BUSCAR, CARGAR, ELIMINAR, DESCARGAR)
    /// </summary>
    public string Accion { get; private set; } = string.Empty;

    /// <summary>
    /// Sección afectada
    /// </summary>
    public string Seccion { get; private set; } = string.Empty;

    /// <summary>
    /// Resultado de la acción (EXITO, ERROR)
    /// </summary>
    public string Resultado { get; private set; } = string.Empty;

    /// <summary>
    /// Mensaje adicional
    /// </summary>
    public string? Mensaje { get; private set; }

    /// <summary>
    /// Filtros o datos del registro afectado (JSON)
    /// </summary>
    public string? DatosAfectados { get; private set; }

    private LogAuditoriaDigitalizacion() { }

    public LogAuditoriaDigitalizacion(
        Guid idUsuario,
        string accion,
        string seccion,
        string resultado,
        string? mensaje = null,
        string? datosAfectados = null)
    {
        IdUsuario = idUsuario;
        FechaHora = DateTime.UtcNow;
        Accion = accion;
        Seccion = seccion;
        Resultado = resultado;
        Mensaje = mensaje;
        DatosAfectados = datosAfectados;
        FechaCreacion = DateTime.UtcNow;
        UsuarioCreacion = idUsuario.ToString();
    }
}
