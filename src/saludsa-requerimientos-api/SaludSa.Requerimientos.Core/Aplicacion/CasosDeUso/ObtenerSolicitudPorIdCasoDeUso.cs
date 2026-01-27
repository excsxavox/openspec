using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Requerimientos.Core.Aplicacion.Contratos;
using SaludSa.Requerimientos.Core.Dominio.Entidades;
using SaludSa.Requerimientos.Core.Puertos;

namespace SaludSa.Requerimientos.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener una solicitud por su ID con todos sus datos relacionados
/// </summary>
public class ObtenerSolicitudPorIdCasoDeUso
{
    private readonly IRepositorioSolicitud _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    private const string ClaveAccion = "Accion";
    private const string ClaveIdSolicitud = "IdSolicitud";

    private const string AccionObtenerSolicitud = "ObtenerSolicitudPorId";

    public ObtenerSolicitudPorIdCasoDeUso(
        IRepositorioSolicitud repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la obtención de la solicitud por ID con todos sus datos relacionados
    /// </summary>
    /// <param name="idSolicitud">ID de la solicitud a obtener</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>DTO completo con todos los datos de la solicitud</returns>
    /// <exception cref="EntidadNoEncontradaExcepcion">Si la solicitud no existe</exception>
    public async Task<SolicitudDetalleDto> EjecutarAsync(
        Guid idSolicitud,
        CancellationToken cancellationToken = default)
    {
        var solicitud = await _repositorio.ObtenerPorIdAsync(idSolicitud, cancellationToken);

        if (solicitud == null)
        {
            _loggerEventGrid.Info(
                "Solicitud no encontrada",
                new Dictionary<string, string>
                {
                    { ClaveAccion, AccionObtenerSolicitud },
                    { ClaveIdSolicitud, idSolicitud.ToString() }
                });
            throw new EntidadNoEncontradaExcepcion("Solicitud", idSolicitud);
        }

        LogSolicitudObtenida(solicitud);

        return CrearRespuesta(solicitud);
    }

    private void LogSolicitudObtenida(Solicitud solicitud)
    {
        _loggerEventGrid.Info(
            "Solicitud obtenida exitosamente",
            new Dictionary<string, string>
            {
                { ClaveAccion, AccionObtenerSolicitud },
                { ClaveIdSolicitud, solicitud.IdSolicitudes.ToString() },
                { "TotalTelefonos", solicitud.TelefonosContacto.Count.ToString() }
            });
    }

    private static SolicitudDetalleDto CrearRespuesta(Solicitud solicitud)
    {
        var telefonosDto = solicitud.TelefonosContacto.Select(t =>
            new TelefonoContactoDetalleDto(
                t.IdTelefonosContacto,
                t.IdSolicitudes,
                t.IdCatTipoContacto,
                t.CodigoPais,
                t.NumeroTelefono,
                t.EsPrincipal,
                t.FechaCreacion,
                t.FechaModificacion,
                t.UsuarioCreacion,
                t.UsuarioModificacion
            )).ToList();

        return new SolicitudDetalleDto(
            solicitud.IdSolicitudes,
            solicitud.IdClientes,
            solicitud.IdCatTipoSolicitud,
            solicitud.IdCatTipoSolicitante,
            solicitud.NombreSolicitante,
            solicitud.RelacionConTitular,
            solicitud.Observacion,
            solicitud.IdCatEstadoSolicitud,
            solicitud.IdUsuarioAsignado,
            solicitud.IdProducto,
            solicitud.IdProductoAffinity,
            solicitud.IdPlan,
            solicitud.IdPlanAffinity,
            solicitud.IdAffinity,
            solicitud.FechaResolucion,
            solicitud.ObservacionResolucion,
            solicitud.FechaCreacion,
            solicitud.FechaModificacion,
            solicitud.UsuarioCreacion,
            solicitud.UsuarioModificacion,
            telefonosDto
        );
    }
}
