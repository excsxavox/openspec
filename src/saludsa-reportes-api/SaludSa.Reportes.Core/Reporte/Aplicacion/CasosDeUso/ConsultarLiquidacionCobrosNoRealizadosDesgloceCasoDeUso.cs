using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para consultar el Reporte de Liquidación Cobros No Realizados Desglose (sl_rp_liquidacion_cobros_no_realizados_desgloce).
/// El periodo lo define solo <c>FechaHasta</c> (mes de referencia): desde 00:00 del día 1 hasta 00:00 exclusivo del día siguiente a <c>min(último día del mes, hoy)</c>. Filtros: Productos, Planes, Sponsors, GrupoProducto. <c>FechaDesde</c> no interviene en el repositorio.
/// </summary>
public class ConsultarLiquidacionCobrosNoRealizadosDesgloceCasoDeUso
{
    private readonly ILiquidacionCobrosNoRealizadosDesgloceRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el caso de uso con el repositorio y el logger.
    /// </summary>
    public ConsultarLiquidacionCobrosNoRealizadosDesgloceCasoDeUso(
        ILiquidacionCobrosNoRealizadosDesgloceRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta. Si se indican pagina y tamanoPagina, devuelve datos paginados; si no, todos los datos.
    /// </summary>
    public async Task<RespuestaConsultaRepositorio<LiquidacionCobrosNoRealizadosDesgloceItemDto>> EjecutarAsync(
        LiquidacionTotalesCabeceraConsultaRequest request,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        FechaHelper.ValidarFechaHastaObligatoria(request.FechaHasta, nameof(request));
        _ = FechaHelper.ConvertirFecha(request.FechaHasta, nameof(request.FechaHasta));

        try
        {
            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                var (datos, totalRegistros) = await _repositorio.ConsultarCobrosNoRealizadosDesgloceAsync(
                    request, pagina.Value, tamanoPagina.Value, cancellationToken);
                return RespuestaConsultaRepositorio<LiquidacionCobrosNoRealizadosDesgloceItemDto>.ConPaginacion(
                    datos, totalRegistros, pagina.Value, tamanoPagina.Value);
            }

            var requestExportar = new LiquidacionTotalesCabeceraExportarRequest(
                request.FechaHasta,
                request.FechaDesde,
                request.Productos,
                request.Planes,
                request.Sponsors,
                request.GrupoProducto);
            var lista = await _repositorio.ConsultarCobrosNoRealizadosDesgloceParaExportarAsync(requestExportar, cancellationToken);
            return RespuestaConsultaRepositorio<LiquidacionCobrosNoRealizadosDesgloceItemDto>.SinPaginacion(lista);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar liquidación cobros no realizados desglose", ex);
            throw new ErrorOperacionException("Error al consultar liquidación cobros no realizados desglose", ex);
        }
    }
}
