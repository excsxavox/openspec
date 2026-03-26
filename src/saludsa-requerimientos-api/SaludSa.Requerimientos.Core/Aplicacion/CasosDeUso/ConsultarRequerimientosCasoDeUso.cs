using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Requerimientos.Core.Aplicacion.Contratos;
using SaludSa.Requerimientos.Core.Dominio.Entidades;
using SaludSa.Requerimientos.Core.Puertos;

namespace SaludSa.Requerimientos.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para consultar requerimientos con filtros (con o sin paginación).
/// Unifica la lógica en un solo método que determina automáticamente el tipo de respuesta.
/// </summary>
public class ConsultarRequerimientosCasoDeUso
{
    private readonly IRepositorioSolicitud _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del caso de uso
    /// </summary>
    /// <param name="repositorio">Repositorio para acceso a solicitudes</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    public ConsultarRequerimientosCasoDeUso(
        IRepositorioSolicitud repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta de requerimientos. Determina automáticamente si debe ser paginada o no
    /// basado en los parámetros opcionales de paginación.
    /// </summary>
    /// <param name="request">Filtros de la consulta</param>
    /// <param name="pagina">Página solicitada (opcional, null si no hay paginación)</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional, null si no hay paginación)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>RespuestaConsultaRepositorio que encapsula todos los datos necesarios para construir la respuesta API</returns>
    public async Task<RespuestaConsultaRepositorio<RequerimientoReporteItemDto>> EjecutarAsync(
        ConsultarRequerimientosRequest request,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            RespuestaConsultaRepositorio<RequerimientoReporteItemDto> respuestaRepositorio;

            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                var (datos, totalRegistros) = await _repositorio.ConsultarRequerimientosAsync(
                    request,
                    pagina.Value,
                    tamanoPagina.Value,
                    cancellationToken);

                var itemsDto = datos.Select(MapearAItemDto).ToList();

                respuestaRepositorio = RespuestaConsultaRepositorio<RequerimientoReporteItemDto>.ConPaginacion(
                    datos: itemsDto,
                    totalRegistros: totalRegistros,
                    pagina: pagina.Value,
                    tamanoPagina: tamanoPagina.Value
                );
            }
            else
            {
                var datos = await _repositorio.ConsultarRequerimientosSinPaginacionAsync(
                    request,
                    cancellationToken);

                var itemsDto = datos.Select(MapearAItemDto).ToList();

                respuestaRepositorio = RespuestaConsultaRepositorio<RequerimientoReporteItemDto>.SinPaginacion(itemsDto);
            }

            return respuestaRepositorio;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar requerimientos",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw new InvalidOperationException("Error al consultar requerimientos. Ver logs para más detalles.", ex);
        }
    }

    /// <summary>
    /// Mapea una entidad Solicitud a RequerimientoReporteItemDto
    /// </summary>
    /// <param name="solicitud">Entidad de solicitud</param>
    /// <returns>DTO con la información del requerimiento</returns>
    private static RequerimientoReporteItemDto MapearAItemDto(Solicitud solicitud)
    {
        // Mapear teléfonos de contacto activos
        var telefonosContacto = solicitud.TelefonosContacto
            .Where(t => t.Activo && t.FechaEliminacion == null)
            .Select(t => new TelefonoContactoDto(
                IdCatTipoContacto: t.IdCatTipoContacto,
                IdCatCodigoPais: t.IdCatCodigoPais,
                NumeroTelefono: t.NumeroTelefono,
                EsPrincipal: t.EsPrincipal
            ))
            .ToList();

        return new RequerimientoReporteItemDto(
            IdSolicitudes: solicitud.IdSolicitudes,
            IdClientes: solicitud.IdClientes,
            IdCatTipoSolicitud: solicitud.IdCatTipoSolicitud,
            IdCatTipoSolicitante: solicitud.IdCatTipoSolicitante,
            NombreSolicitante: solicitud.NombreSolicitante,
            RelacionConTitular: solicitud.RelacionConTitular,
            Observacion: solicitud.Observacion,
            IdCatEstadoSolicitud: solicitud.IdCatEstadoSolicitud,
            IdUsuarioAsignado: solicitud.IdUsuarioAsignado,
            IdVenta: solicitud.IdVenta,
            IdEjecutivoCallCenter: solicitud.IdEjecutivoCallCenter,
            IdEjecutivoCallCenterAffinity: solicitud.IdEjecutivoCallCenterAffinity,
            IdAffinity: solicitud.IdAffinity,
            FechaResolucion: solicitud.FechaResolucion,
            ObservacionResolucion: solicitud.ObservacionResolucion,
            FechaCreacion: solicitud.FechaCreacion,
            FechaModificacion: solicitud.FechaModificacion,
            UsuarioCreacion: solicitud.UsuarioCreacion,
            UsuarioModificacion: solicitud.UsuarioModificacion,
            TelefonosContacto: telefonosContacto
        );
    }
}
