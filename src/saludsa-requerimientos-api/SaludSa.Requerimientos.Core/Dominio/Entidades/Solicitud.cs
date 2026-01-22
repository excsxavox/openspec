using SaludSa.Compartido.Dominio.Entidades;
using SaludSa.Requerimientos.Core.Aplicacion.Contratos;
using SaludSa.Requerimientos.Core.Dominio.Estados;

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
    public Guid? IdProducto { get; private set; }
    public int? IdProductoAffinity { get; private set; }
    public Guid? IdPlan { get; private set; }
    public int? IdPlanAffinity { get; private set; }
    public int? IdAffinity { get; private set; }
    public DateTime? FechaResolucion { get; }
    public string? ObservacionResolucion { get; }

    // Navegación
    public ICollection<TelefonoContacto> TelefonosContacto { get; private set; } = new List<TelefonoContacto>();

    // Estado interno usando patrón State
    private ISolicitudState _state = null!;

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
        IdUsuarioAsignado = datos.IdUsuarioAsignado;
        IdProducto = datos.IdProducto;
        IdProductoAffinity = datos.IdProductoAffinity;
        IdPlan = datos.IdPlan;
        IdPlanAffinity = datos.IdPlanAffinity;
        IdAffinity = datos.IdAffinity;

        // Inicializar estado: si viene un código de catálogo, usarlo; si no, usar PROCESO por defecto
        if (!string.IsNullOrWhiteSpace(datos.IdCatEstadoSolicitud))
        {
            _state = EstadoSolicitudFactory.CrearDesdeCodigo(datos.IdCatEstadoSolicitud);
        }
        else
        {
            // Por defecto, las nuevas solicitudes nacen en estado PROCESO
            _state = EstadoSolicitudFactory.Crear(EstadoSolicitudEnum.PROCESO);
        }

        IdCatEstadoSolicitud = _state.CodigoCatalogo();

        MarcarCreacion(datos.UsuarioAuditoria);
    }

    /// <summary>
    /// Método estático para crear una nueva solicitud
    /// Usa el patrón Factory Method para encapsular la creación
    /// </summary>
    /// <param name="datos">Datos para crear la solicitud</param>
    /// <returns>Nueva instancia de Solicitud</returns>
    public static Solicitud Crear(SolicitudDatosCreacion datos)
    {
        return new Solicitud(datos);
    }

    /// <summary>
    /// Rehidrata el estado interno desde el código del catálogo almacenado
    /// Útil cuando se carga la entidad desde la base de datos
    /// </summary>
    public void RehidratarState()
    {
        if (string.IsNullOrWhiteSpace(IdCatEstadoSolicitud))
        {
            // Si no hay código de estado, usar PROCESO por defecto
            _state = EstadoSolicitudFactory.Crear(EstadoSolicitudEnum.PROCESO);
            IdCatEstadoSolicitud = _state.CodigoCatalogo();
        }
        else
        {
            _state = EstadoSolicitudFactory.CrearDesdeCodigo(IdCatEstadoSolicitud);
        }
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
