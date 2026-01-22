using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Requerimientos.Core.Aplicacion.Contratos;
using SaludSa.Requerimientos.Core.Dominio.Entidades;
using SaludSa.Requerimientos.Core.Puertos;

namespace SaludSa.Requerimientos.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para crear una nueva solicitud con sus teléfonos de contacto relacionados
/// EF Core maneja transacciones automáticamente cuando se guarda la solicitud con sus relaciones
/// </summary>
public class CrearSolicitudCasoDeUso
{
    private readonly IRepositorioSolicitud _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    private const string ClaveAccion = "Accion";
    private const string ClaveIdClientes = "IdClientes";
    private const string ClaveIdSolicitud = "IdSolicitud";
    private const string ClaveIdCatTipoSolicitud = "IdCatTipoSolicitud";
    private const string ClaveTotalTelefonos = "TotalTelefonos";

    private const string AccionCrearSolicitud = "CrearSolicitud";

    public CrearSolicitudCasoDeUso(
        IRepositorioSolicitud repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la creación de la solicitud con validaciones y asignación de teléfonos
    /// </summary>
    /// <param name="solicitud">Datos de la solicitud a crear</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la operación</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>DTO con información de la solicitud creada</returns>
    /// <exception cref="ValidacionDominioExcepcion">Si hay errores de validación</exception>
    public async Task<SolicitudCreadaDto> EjecutarAsync(
        CrearSolicitudSolicitud solicitud,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        ValidarSolicitud(solicitud);

        var entidadSolicitud = CrearEntidadSolicitud(solicitud, usuarioAuditoria);
        AsignarTelefonosAlSolicitud(entidadSolicitud, solicitud, usuarioAuditoria);

        // El repositorio maneja la transacción automáticamente con SaveChangesAsync
        // EF Core envuelve automáticamente todas las operaciones en una transacción
        var solicitudCreada = await _repositorio.CrearAsync(entidadSolicitud, cancellationToken);

        LogSolicitudCreada(solicitudCreada);

        return CrearRespuesta(solicitudCreada);
    }

    private static void ValidarSolicitud(CrearSolicitudSolicitud solicitud)
    {
        ValidarCamposRequeridos(solicitud);
        ValidarSolicitanteTipoOtro(solicitud);
        ValidarTelefonosContacto(solicitud);
    }

    private static void ValidarCamposRequeridos(CrearSolicitudSolicitud solicitud)
    {
        if (solicitud.IdClientes == Guid.Empty)
        {
            throw new ValidacionDominioExcepcion("El IdClientes no puede ser vacío");
        }

        if (string.IsNullOrWhiteSpace(solicitud.IdCatTipoSolicitud))
        {
            throw new ValidacionDominioExcepcion("El IdCatTipoSolicitud es requerido");
        }

        if (string.IsNullOrWhiteSpace(solicitud.IdCatTipoSolicitante))
        {
            throw new ValidacionDominioExcepcion("El IdCatTipoSolicitante es requerido");
        }

        // IdCatEstadoSolicitud es opcional: si no se proporciona, se usará PROCESO por defecto
        // Solo validamos que si se proporciona, no esté vacío
        if (solicitud.IdCatEstadoSolicitud != null && string.IsNullOrWhiteSpace(solicitud.IdCatEstadoSolicitud))
        {
            throw new ValidacionDominioExcepcion("El IdCatEstadoSolicitud no puede estar vacío si se proporciona");
        }
    }

    private static void ValidarSolicitanteTipoOtro(CrearSolicitudSolicitud solicitud)
    {
        var esTipoOtro = solicitud.IdCatTipoSolicitante.Equals("T_STNTE_OTRO", StringComparison.OrdinalIgnoreCase) ||
                         solicitud.IdCatTipoSolicitante.Equals("Otro", StringComparison.OrdinalIgnoreCase);

        if (!esTipoOtro)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(solicitud.NombreSolicitante))
        {
            throw new ValidacionDominioExcepcion("El NombreSolicitante es requerido cuando TipoSolicitante es 'Otro'");
        }

        if (string.IsNullOrWhiteSpace(solicitud.RelacionConTitular))
        {
            throw new ValidacionDominioExcepcion("La RelacionConTitular es requerida cuando TipoSolicitante es 'Otro'");
        }
    }

    private static void ValidarTelefonosContacto(CrearSolicitudSolicitud solicitud)
    {
        if (solicitud.TelefonosContacto == null || solicitud.TelefonosContacto.Count == 0)
        {
            throw new ValidacionDominioExcepcion("Debe proporcionar al menos un teléfono de contacto");
        }

        foreach (var telefono in solicitud.TelefonosContacto)
        {
            ValidarTelefono(telefono);
        }

        var telefonosPrincipales = solicitud.TelefonosContacto.Count(t => t.EsPrincipal);
        if (telefonosPrincipales > 1)
        {
            throw new ValidacionDominioExcepcion("Solo puede haber un teléfono principal por solicitud");
        }
    }

    private static void ValidarTelefono(dynamic telefono)
    {
        if (string.IsNullOrWhiteSpace(telefono.IdCatTipoContacto))
        {
            throw new ValidacionDominioExcepcion("El IdCatTipoContacto es requerido para todos los teléfonos");
        }

        if (string.IsNullOrWhiteSpace(telefono.CodigoPais))
        {
            throw new ValidacionDominioExcepcion("El CodigoPais es requerido para todos los teléfonos");
        }

        if (string.IsNullOrWhiteSpace(telefono.NumeroTelefono))
        {
            throw new ValidacionDominioExcepcion("El NumeroTelefono es requerido para todos los teléfonos");
        }
    }

    private static Solicitud CrearEntidadSolicitud(CrearSolicitudSolicitud solicitud, string usuarioAuditoria)
    {
        var datosCreacion = new SolicitudDatosCreacion
        {
            IdClientes = solicitud.IdClientes,
            IdCatTipoSolicitud = solicitud.IdCatTipoSolicitud,
            IdCatTipoSolicitante = solicitud.IdCatTipoSolicitante,
            // Si no se proporciona estado, se usará PROCESO por defecto en el constructor
            IdCatEstadoSolicitud = solicitud.IdCatEstadoSolicitud,
            UsuarioAuditoria = usuarioAuditoria,
            NombreSolicitante = solicitud.NombreSolicitante,
            RelacionConTitular = solicitud.RelacionConTitular,
            Observacion = solicitud.Observacion,
            IdUsuarioAsignado = solicitud.IdUsuarioAsignado,
            IdProducto = solicitud.IdProducto,
            IdProductoAffinity = solicitud.IdProductoAffinity,
            IdPlan = solicitud.IdPlan,
            IdPlanAffinity = solicitud.IdPlanAffinity,
            IdAffinity = solicitud.IdAffinity
        };

        // Usar el método estático Crear según el diagrama de clases
        return Solicitud.Crear(datosCreacion);
    }

    private static void AsignarTelefonosAlSolicitud(
        Solicitud entidadSolicitud,
        CrearSolicitudSolicitud solicitud,
        string usuarioAuditoria)
    {
        var telefonos = solicitud.TelefonosContacto.Select(t =>
            (t.IdCatTipoContacto, t.CodigoPais, t.NumeroTelefono, t.EsPrincipal)).ToList();

        entidadSolicitud.AgregarTelefonosContacto(telefonos, usuarioAuditoria);
    }

    private void LogSolicitudCreada(Solicitud solicitud)
    {
        _loggerEventGrid.Info(
            "Solicitud creada exitosamente",
            new Dictionary<string, string>
            {
                { ClaveAccion, AccionCrearSolicitud },
                { ClaveIdSolicitud, solicitud.IdSolicitudes.ToString() },
                { ClaveIdClientes, solicitud.IdClientes.ToString() },
                { ClaveTotalTelefonos, solicitud.TelefonosContacto.Count.ToString() }
            });
    }

    private static SolicitudCreadaDto CrearRespuesta(Solicitud solicitud)
    {
        return new SolicitudCreadaDto(
            solicitud.IdSolicitudes,
            solicitud.IdClientes,
            solicitud.IdCatTipoSolicitud,
            solicitud.FechaCreacion,
            solicitud.TelefonosContacto.Count);
    }
}
