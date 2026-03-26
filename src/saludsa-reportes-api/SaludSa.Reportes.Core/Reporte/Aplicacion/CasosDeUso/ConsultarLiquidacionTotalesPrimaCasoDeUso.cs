using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso del reporte <c>sl_rp_liquidacion_totales_prima</c> (pop-up tarifas / totales prima), consulta con LINQ.
/// </summary>
public class ConsultarLiquidacionTotalesPrimaCasoDeUso
{
    private readonly ILiquidacionTotalesPrimaRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el caso de uso con el repositorio y el logger.
    /// </summary>
    public ConsultarLiquidacionTotalesPrimaCasoDeUso(
        ILiquidacionTotalesPrimaRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta con o sin paginación.
    /// </summary>
    /// <param name="request">Criterios (mismo contrato que el resto de facturación).</param>
    /// <param name="pagina">Página opcional.</param>
    /// <param name="tamanoPagina">Tamaño de página opcional.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Respuesta con datos agregados.</returns>
    public async Task<RespuestaConsultaRepositorio<LiquidacionTotalesPrimaItemDto>> EjecutarAsync(
        LiquidacionTotalesCabeceraConsultaRequest request,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        FechaHelper.ValidarFechaHastaObligatoria(request.FechaHasta, nameof(request));
        _ = FechaHelper.ConvertirYValidarFechas(request.FechaDesde, request.FechaHasta);

        try
        {
            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                var (datos, totalRegistros) = await _repositorio.ConsultarLiquidacionTotalesPrimaAsync(
                    request, pagina.Value, tamanoPagina.Value, cancellationToken);
                return RespuestaConsultaRepositorio<LiquidacionTotalesPrimaItemDto>.ConPaginacion(
                    datos, totalRegistros, pagina.Value, tamanoPagina.Value);
            }

            var solicitudExportar = new LiquidacionTotalesCabeceraExportarRequest(
                request.FechaHasta,
                request.FechaDesde,
                request.Productos,
                request.Planes,
                request.Sponsors,
                request.GrupoProducto);
            var lista = await _repositorio.ConsultarLiquidacionTotalesPrimaParaExportarAsync(
                solicitudExportar, cancellationToken);
            return RespuestaConsultaRepositorio<LiquidacionTotalesPrimaItemDto>.SinPaginacion(lista);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar liquidación totales prima", ex);
            throw new ErrorOperacionException("Error al consultar liquidación totales prima", ex);
        }
    }
}
