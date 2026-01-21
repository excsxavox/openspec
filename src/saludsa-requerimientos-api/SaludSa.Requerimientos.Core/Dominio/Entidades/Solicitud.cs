using SaludSa.Compartido.Dominio.Entidades;
using SaludSa.Requerimientos.Core.Aplicacion.Contratos;

namespace SaludSa.Requerimientos.Core.Dominio.Entidades;

/// <summary>
/// Representa una solicitud de atención al cliente
/// </summary>
public class Solicitud : EntidadAuditable
{
    public Guid IdSolicitudes { get; private set; }
    public Guid IdClientes { get; private set; } // Referencia lógica (sin FK física)
    public string IdCatTipoSolicitud { get; private set; } = string.Empty;
    public string IdCatTipoSolicitante { get; private set; } = string.Empty;
    public string? NombreSolicitante { get; private set; }
    public string? RelacionConTitular { get; private set; }
    public string? Observacion { get; private set; }
    public string IdCatEstadoSolicitud { get; private set; } = string.Empty;
    public Guid? IdUsuarioAsignado { get; private set; }
    public DateTime? FechaResolucion { get; }
    public string? ObservacionResolucion { get; }

    // Navegación
    public ICollection<TelefonoContacto> TelefonosContacto { get; private set; } = new List<TelefonoContacto>();

    // Constructor para EF Core
    private Solicitud() { }

    /// <summary>
    /// Constructor principal usando DTO para reducir número de parámetros
    /// Resuelve SonarQube S107 (constructor con muchos parámetros)
    /// </summary>
    public Solicitud(SolicitudDatosCreacion datos)
    {
        IdSolicitudes = Guid.NewGuid();
        IdClientes = datos.IdClientes;
        IdCatTipoSolicitud = datos.IdCatTipoSolicitud;
        IdCatTipoSolicitante = datos.IdCatTipoSolicitante;
        NombreSolicitante = datos.NombreSolicitante;
        RelacionConTitular = datos.RelacionConTitular;
        Observacion = datos.Observacion;
        IdCatEstadoSolicitud = datos.IdCatEstadoSolicitud;
        IdUsuarioAsignado = datos.IdUsuarioAsignado;

        MarcarCreacion(datos.UsuarioAuditoria);
    }

    /// <summary>
    /// Constructor legacy con parámetros individuales (obsoleto - usar constructor con DTO)
    /// Se mantiene como privado para compatibilidad con casos especiales
    /// </summary>
    [Obsolete("Usar constructor con SolicitudDatosCreacion para evitar muchos parámetros")]
    private Solicitud(
        Guid idClientes,
        string idCatTipoSolicitud,
        string idCatTipoSolicitante,
        string idCatEstadoSolicitud,
        string usuarioAuditoria,
        string? nombreSolicitante = null,
        string? relacionConTitular = null,
        string? observacion = null,
        Guid? idUsuarioAsignado = null)
    {
        IdSolicitudes = Guid.NewGuid();
        IdClientes = idClientes;
        IdCatTipoSolicitud = idCatTipoSolicitud;
        IdCatTipoSolicitante = idCatTipoSolicitante;
        NombreSolicitante = nombreSolicitante;
        RelacionConTitular = relacionConTitular;
        Observacion = observacion;
        IdCatEstadoSolicitud = idCatEstadoSolicitud;
        IdUsuarioAsignado = idUsuarioAsignado;

        MarcarCreacion(usuarioAuditoria);
    }

    /// <summary>
    /// Agrega teléfonos de contacto a la solicitud
    /// </summary>
    public void AgregarTelefonosContacto(
        List<(string idCatTipoContacto, string codigoPais, string numeroTelefono, bool esPrincipal)> telefonos,
        string usuarioAuditoria)
    {
        foreach (var (idCatTipoContacto, codigoPais, numeroTelefono, esPrincipal) in telefonos)
        {
            var telefono = new TelefonoContacto(
                IdSolicitudes,
                idCatTipoContacto,
                codigoPais,
                numeroTelefono,
                esPrincipal,
                usuarioAuditoria);

            TelefonosContacto.Add(telefono);
        }

        MarcarModificacion(usuarioAuditoria);
    }

    public void Eliminar(string usuarioAuditoria)
    {
        MarcarEliminacion(usuarioAuditoria);
    }

    public void Reactivar(string usuarioAuditoria)
    {
        MarcarReactivacion(usuarioAuditoria);
    }
}
