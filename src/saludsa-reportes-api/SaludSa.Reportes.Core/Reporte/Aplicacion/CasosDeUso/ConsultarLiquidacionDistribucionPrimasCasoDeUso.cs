using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para consultar el Reporte de Liquidación Distribución de Primas (sl_rp_liquidacion_distribucion_primas con GROUP BY).
/// </summary>
public class ConsultarLiquidacionDistribucionPrimasCasoDeUso
{
    private readonly ILiquidacionDistribucionPrimasRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el caso de uso con el repositorio y el logger.
    /// </summary>
    public ConsultarLiquidacionDistribucionPrimasCasoDeUso(
        ILiquidacionDistribucionPrimasRepositorio repositorio,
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
    public async Task<RespuestaConsultaRepositorio<ReporteLiquidacionDistribucionPrimasItemDto>> EjecutarAsync(
        ReporteLiquidacionDistribucionPrimasConsultaRequest request,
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
                var (datos, totalRegistros) = await _repositorio.ConsultarLiquidacionDistribucionPrimasAsync(
                    request, pagina.Value, tamanoPagina.Value, cancellationToken);
                return RespuestaConsultaRepositorio<ReporteLiquidacionDistribucionPrimasItemDto>.ConPaginacion(
                    datos, totalRegistros, pagina.Value, tamanoPagina.Value);
            }

            var lista = await _repositorio.ConsultarLiquidacionDistribucionPrimasParaExportarAsync(
                new ReporteLiquidacionDistribucionPrimasExportarRequest(request.FechaAnioMes), cancellationToken);
            return RespuestaConsultaRepositorio<ReporteLiquidacionDistribucionPrimasItemDto>.SinPaginacion(lista);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar liquidación distribución primas", ex);
            throw new ErrorOperacionException("Error al consultar liquidación distribución primas", ex);
        }
    }
}
