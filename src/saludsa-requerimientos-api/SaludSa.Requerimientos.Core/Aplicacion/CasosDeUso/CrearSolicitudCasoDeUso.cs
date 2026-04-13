using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Requerimientos.Core.Aplicacion.Contratos;
using SaludSa.Requerimientos.Core.Dominio.Entidades;
using SaludSa.Requerimientos.Core.Dominio;
using SaludSa.Requerimientos.Core.Puertos;

namespace SaludSa.Requerimientos.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para crear una nueva solicitud con sus teléfonos de contacto relacionados.
/// EF Core maneja transacciones automáticamente cuando se guarda la solicitud con sus relaciones.
/// Expuesto en HTTP como <c>POST api/requerimientos/v1/solicitudes</c> desde la API de Requerimientos.
/// El POST <c>api/requerimientos/v1/requerimientos</c> usa <see cref="GenerarRequerimientoCasoDeUso"/> (Affinity).
/// </summary>
public class CrearSolicitudCasoDeUso
{
    private readonly IRepositorioSolicitud _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    private const string ClaveAccion = "Accion";
    private const string ClaveIdClientes = "IdClientes";
    private const string ClaveIdSolicitud = "IdSolicitud";
    private const string ClaveTotalTelefonos = "TotalTelefonos";

    private const string AccionCrearSolicitud = "CrearSolicitud";

    /// <summary>
    /// Constructor del caso de uso
    /// </summary>
    /// <param name="repositorio">Repositorio para acceso a solicitudes</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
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
    /// <exception cref="ValidacionDominioException">Si hay errores de validación</exception>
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

    /// <summary>
    /// Valida los datos de la solicitud antes de crear la entidad
    /// </summary>
    /// <param name="solicitud">Solicitud a validar</param>
    /// <exception cref="ValidacionDominioException">Si hay errores de validación</exception>
    private static void ValidarSolicitud(CrearSolicitudSolicitud solicitud)
    {
        ValidarCamposRequeridos(solicitud);
        ValidarSolicitanteTipoOtro(solicitud);
        ValidarTelefonosContacto(solicitud);
    }

    /// <summary>
    /// Valida que los campos requeridos estén presentes
    /// </summary>
    /// <param name="solicitud">Solicitud a validar</param>
    /// <exception cref="ValidacionDominioException">Si algún campo requerido está vacío</exception>
    private static void ValidarCamposRequeridos(CrearSolicitudSolicitud solicitud)
    {
        if (solicitud.IdClientes == Guid.Empty)
        {
            throw new ValidacionDominioException("El IdClientes no puede ser vacío");
        }

        if (solicitud.IdCatTipoSolicitud <= 0)
        {
            throw new ValidacionDominioException("El IdCatTipoSolicitud es requerido y debe ser mayor que cero");
        }

        if (solicitud.IdCatTipoSolicitante <= 0)
        {
            throw new ValidacionDominioException("El IdCatTipoSolicitante es requerido y debe ser mayor que cero");
        }

        // IdCatEstadoSolicitud es opcional: si no se proporciona, se usará PROCESO por defecto
        // Solo validamos que si se proporciona, no esté vacío
        if (solicitud.IdCatEstadoSolicitud != null && string.IsNullOrWhiteSpace(solicitud.IdCatEstadoSolicitud))
        {
            throw new ValidacionDominioException("El IdCatEstadoSolicitud no puede estar vacío si se proporciona");
        }
    }

    /// <summary>
    /// Valida que si el tipo de solicitante es "Otro", se proporcionen nombre y relación
    /// </summary>
    /// <param name="solicitud">Solicitud a validar</param>
    /// <exception cref="ValidacionDominioException">Si falta nombre o relación cuando el tipo es "Otro"</exception>
    private static void ValidarSolicitanteTipoOtro(CrearSolicitudSolicitud solicitud)
    {
        var esTipoOtro = solicitud.IdCatTipoSolicitante == (int)IdCatTipoSolicitanteCatalogo.Otro;

        if (!esTipoOtro)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(solicitud.NombreSolicitante))
        {
            throw new ValidacionDominioException("El NombreSolicitante es requerido cuando TipoSolicitante es 'Otro'");
        }

        if (string.IsNullOrWhiteSpace(solicitud.RelacionConTitular))
        {
            throw new ValidacionDominioException("La RelacionConTitular es requerida cuando TipoSolicitante es 'Otro'");
        }
    }

    /// <summary>
    /// Valida que haya al menos un teléfono de contacto y que solo haya uno principal
    /// </summary>
    /// <param name="solicitud">Solicitud a validar</param>
    /// <exception cref="ValidacionDominioException">Si no hay teléfonos o hay más de uno principal</exception>
    private static void ValidarTelefonosContacto(CrearSolicitudSolicitud solicitud)
    {
        if (solicitud.TelefonosContacto == null || solicitud.TelefonosContacto.Count == 0)
        {
            throw new ValidacionDominioException("Debe proporcionar al menos un teléfono de contacto");
        }

        foreach (var telefono in solicitud.TelefonosContacto)
        {
            ValidarTelefono(telefono);
        }

        var telefonosPrincipales = solicitud.TelefonosContacto.Count(t => t.EsPrincipal);
        if (telefonosPrincipales > 1)
        {
            throw new ValidacionDominioException("Solo puede haber un teléfono principal por solicitud");
        }
    }

    /// <summary>
    /// Valida que un teléfono tenga todos los campos requeridos
    /// </summary>
    /// <param name="telefono">Teléfono a validar</param>
    /// <exception cref="ValidacionDominioException">Si falta algún campo requerido</exception>
    private static void ValidarTelefono(dynamic telefono)
    {
        if (string.IsNullOrWhiteSpace(telefono.IdCatTipoContacto))
        {
            throw new ValidacionDominioException("El IdCatTipoContacto es requerido para todos los teléfonos");
        }

        if (string.IsNullOrWhiteSpace(telefono.IdCatCodigoPais))
        {
            throw new ValidacionDominioException("El IdCatCodigoPais es requerido para todos los teléfonos");
        }

        if (string.IsNullOrWhiteSpace(telefono.NumeroTelefono))
        {
            throw new ValidacionDominioException("El NumeroTelefono es requerido para todos los teléfonos");
        }
    }

    /// <summary>
    /// Crea la entidad Solicitud desde el DTO de solicitud
    /// </summary>
    /// <param name="solicitud">DTO con los datos de la solicitud</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la creación</param>
    /// <returns>Entidad Solicitud creada</returns>
    private static Solicitud CrearEntidadSolicitud(CrearSolicitudSolicitud solicitud, string usuarioAuditoria)
    {
        var datosCreacion = new SolicitudDatosCreacion
        {
            IdClientes = solicitud.IdClientes,
            IdCatTipoSolicitud = solicitud.IdCatTipoSolicitud.ToString(),
            IdCatTipoSolicitante = solicitud.IdCatTipoSolicitante.ToString(),
            // Si no se proporciona estado, se usará PROCESO por defecto en el constructor
            IdCatEstadoSolicitud = solicitud.IdCatEstadoSolicitud,
            UsuarioAuditoria = usuarioAuditoria,
            NombreSolicitante = solicitud.NombreSolicitante,
            RelacionConTitular = solicitud.RelacionConTitular,
            Observacion = solicitud.Observacion,
            IdUsuarioAsignado = solicitud.IdUsuarioAsignado,
            IdVenta = solicitud.IdVenta,
            IdEjecutivoCallCenter = solicitud.IdEjecutivoCallCenter,
            IdEjecutivoCallCenterAffinity = solicitud.IdEjecutivoCallCenterAffinity,
            IdAffinity = solicitud.IdAffinity
        };

        // Usar el método estático Crear según el diagrama de clases
        return Solicitud.Crear(datosCreacion);
    }

    /// <summary>
    /// Asigna los teléfonos de contacto a la solicitud
    /// </summary>
    /// <param name="entidadSolicitud">Entidad de solicitud</param>
    /// <param name="solicitud">DTO con los teléfonos</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la asignación</param>
    private static void AsignarTelefonosAlSolicitud(
        Solicitud entidadSolicitud,
        CrearSolicitudSolicitud solicitud,
        string usuarioAuditoria)
    {
        var telefonos = solicitud.TelefonosContacto.Select(t =>
            (t.IdCatTipoContacto, t.IdCatCodigoPais, t.NumeroTelefono, t.EsPrincipal)).ToList();

        entidadSolicitud.AgregarTelefonosContacto(telefonos, usuarioAuditoria);
    }

    /// <summary>
    /// Registra un log cuando la solicitud es creada exitosamente
    /// </summary>
    /// <param name="solicitud">Solicitud creada</param>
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

    /// <summary>
    /// Crea el DTO de respuesta con la información de la solicitud creada
    /// </summary>
    /// <param name="solicitud">Solicitud creada</param>
    /// <returns>DTO con la información básica de la solicitud</returns>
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
