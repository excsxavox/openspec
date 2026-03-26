using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para consultar el Reporte de Liquidación Cabecera Sub Detalle Diario (sl_rp_liquidacion_cabecera_sub_detalle_diario).
/// Filtros por FechaDesde/FechaHasta (rango de vigencia inclusive; si FechaDesde omitida, del primer día del mes de FechaHasta hasta FechaHasta), Productos, Planes, Sponsors, GrupoProducto.
/// </summary>
public class ConsultarLiquidacionCabeceraSubDetalleDiarioCasoDeUso
{
    private readonly ILiquidacionCabeceraSubDetalleDiarioRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el caso de uso con el repositorio y el logger.
    /// </summary>
    public ConsultarLiquidacionCabeceraSubDetalleDiarioCasoDeUso(
        ILiquidacionCabeceraSubDetalleDiarioRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta. Si se indican pagina y tamanoPagina, devuelve datos paginados; si no, todos los datos.
    /// </summary>
    public async Task<RespuestaConsultaRepositorio<LiquidacionCabeceraSubDetalleDiarioItemDto>> EjecutarAsync(
        LiquidacionTotalesCabeceraConsultaRequest request,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        FechaHelper.ValidarFechaHastaObligatoria(request.FechaHasta, nameof(request));
        (_, _) = FechaHelper.ConvertirYValidarFechas(request.FechaDesde, request.FechaHasta);

        try
        {
            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                var (datos, totalRegistros) = await _repositorio.ConsultarCabeceraSubDetalleDiarioAsync(
                    request, pagina.Value, tamanoPagina.Value, cancellationToken);
                return RespuestaConsultaRepositorio<LiquidacionCabeceraSubDetalleDiarioItemDto>.ConPaginacion(
                    datos, totalRegistros, pagina.Value, tamanoPagina.Value);
            }

            var requestExportar = new LiquidacionTotalesCabeceraExportarRequest(
                request.FechaHasta,
                request.FechaDesde,
                request.Productos,
                request.Planes,
                request.Sponsors,
                request.GrupoProducto);
            var lista = await _repositorio.ConsultarCabeceraSubDetalleDiarioParaExportarAsync(
                requestExportar, cancellationToken);
            return RespuestaConsultaRepositorio<LiquidacionCabeceraSubDetalleDiarioItemDto>.SinPaginacion(lista);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar liquidación cabecera sub detalle diario", ex);
            throw new ErrorOperacionException("Error al consultar liquidación cabecera sub detalle diario", ex);
        }
    }
}
