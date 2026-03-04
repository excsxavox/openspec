using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para consultar el Reporte de Liquidación Mensual por Producto (sl_rp_liquidacion_mensual_producto).
/// </summary>
public class ConsultarLiquidacionMensualProductoCasoDeUso
{
    private readonly ILiquidacionMensualProductoRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el caso de uso con el repositorio y el logger.
    /// </summary>
    public ConsultarLiquidacionMensualProductoCasoDeUso(
        ILiquidacionMensualProductoRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta. Si se indican pagina y tamanoPagina, devuelve datos paginados; si no, todos los datos.
    /// </summary>
    /// <param name="request">Criterios (FechaAnioMes en formato yyyy-MM)</param>
    /// <param name="pagina">Página (opcional)</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    public async Task<RespuestaConsultaRepositorio<ReporteLiquidacionMensualProductoItemDto>> EjecutarAsync(
        ReporteLiquidacionMensualProductoConsultaRequest request,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.FechaAnioMes))
        {
            throw new ArgumentException("El período (FechaAnioMes) es obligatorio y debe estar en formato yyyy-MM.", nameof(request));
        }

        try
        {
            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                var (datos, totalRegistros) = await _repositorio.ConsultarLiquidacionMensualProductoAsync(
                    request, pagina.Value, tamanoPagina.Value, cancellationToken);
                return RespuestaConsultaRepositorio<ReporteLiquidacionMensualProductoItemDto>.ConPaginacion(
                    datos, totalRegistros, pagina.Value, tamanoPagina.Value);
            }

            var lista = await _repositorio.ConsultarLiquidacionMensualProductoParaExportarAsync(
                new ReporteLiquidacionMensualProductoExportarRequest(request.FechaAnioMes), cancellationToken);
            return RespuestaConsultaRepositorio<ReporteLiquidacionMensualProductoItemDto>.SinPaginacion(lista);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar liquidación mensual producto", ex);
            throw new ErrorOperacionException("Error al consultar liquidación mensual producto", ex);
        }
    }
}
