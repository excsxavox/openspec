using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Requerimientos.Core.Aplicacion.Contratos;
using SaludSa.Requerimientos.Core.Dominio.Entidades;
using SaludSa.Requerimientos.Core.Puertos;

namespace SaludSa.Requerimientos.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para crear una nueva solicitud con sus teléfonos de contacto relacionados
/// </summary>
public class CrearSolicitudCasoDeUso
{
    private readonly IRepositorioSolicitud _repositorio;
    private readonly ILogger<CrearSolicitudCasoDeUso> _logger;

    public CrearSolicitudCasoDeUso(
        IRepositorioSolicitud repositorio,
        ILogger<CrearSolicitudCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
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
        LogInicioCreacion(solicitud);

        ValidarSolicitud(solicitud);

        var entidadSolicitud = CrearEntidadSolicitud(solicitud, usuarioAuditoria);

        AsignarTelefonosAlSolicitud(entidadSolicitud, solicitud, usuarioAuditoria);

        var solicitudCreada = await _repositorio.CrearAsync(entidadSolicitud, cancellationToken);

        LogSolicitudCreada(solicitudCreada);

        return CrearRespuesta(solicitudCreada);
    }

    private void LogInicioCreacion(CrearSolicitudSolicitud solicitud)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Creando solicitud para cliente: {IdClientes}, Tipo: {IdCatTipoSolicitud}",
                solicitud.IdClientes,
                solicitud.IdCatTipoSolicitud);
        }
    }

    private void ValidarSolicitud(CrearSolicitudSolicitud solicitud)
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

        if (string.IsNullOrWhiteSpace(solicitud.IdCatEstadoSolicitud))
        {
            throw new ValidacionDominioExcepcion("El IdCatEstadoSolicitud es requerido");
        }

        // Validar que si TipoSolicitante es "Otro", se proporcione NombreSolicitante y RelacionConTitular
        if (solicitud.IdCatTipoSolicitante.Equals("T_STNTE_OTRO", StringComparison.OrdinalIgnoreCase) ||
            solicitud.IdCatTipoSolicitante.Equals("Otro", StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(solicitud.NombreSolicitante))
            {
                throw new ValidacionDominioExcepcion("El NombreSolicitante es requerido cuando TipoSolicitante es 'Otro'");
            }

            if (string.IsNullOrWhiteSpace(solicitud.RelacionConTitular))
            {
                throw new ValidacionDominioExcepcion("La RelacionConTitular es requerida cuando TipoSolicitante es 'Otro'");
            }
        }

        // Validar que haya al menos un teléfono de contacto
        if (solicitud.TelefonosContacto == null || solicitud.TelefonosContacto.Count == 0)
        {
            throw new ValidacionDominioExcepcion("Debe proporcionar al menos un teléfono de contacto");
        }

        // Validar teléfonos
        foreach (var telefono in solicitud.TelefonosContacto)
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

        // Validar que solo haya un teléfono principal
        var telefonosPrincipales = solicitud.TelefonosContacto.Count(t => t.EsPrincipal);
        if (telefonosPrincipales > 1)
        {
            throw new ValidacionDominioExcepcion("Solo puede haber un teléfono principal por solicitud");
        }
    }

    private Solicitud CrearEntidadSolicitud(CrearSolicitudSolicitud solicitud, string usuarioAuditoria)
    {
        return new Solicitud(
            solicitud.IdClientes,
            solicitud.IdCatTipoSolicitud,
            solicitud.IdCatTipoSolicitante,
            solicitud.NombreSolicitante,
            solicitud.RelacionConTitular,
            solicitud.Observacion,
            solicitud.IdCatEstadoSolicitud,
            solicitud.IdUsuarioAsignado,
            usuarioAuditoria);
    }

    private void AsignarTelefonosAlSolicitud(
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
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Solicitud creada exitosamente: {IdSolicitud}, Cliente: {IdClientes}, Teléfonos: {TotalTelefonos}",
                solicitud.IdSolicitudes,
                solicitud.IdClientes,
                solicitud.TelefonosContacto.Count);
        }
    }

    private SolicitudCreadaDto CrearRespuesta(Solicitud solicitud)
    {
        return new SolicitudCreadaDto(
            solicitud.IdSolicitudes,
            solicitud.IdClientes,
            solicitud.IdCatTipoSolicitud,
            solicitud.FechaCreacion,
            solicitud.TelefonosContacto.Count);
    }
}
