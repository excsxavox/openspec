using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para consultar el Reporte de Liquidación Pagos Mensuales Primer Pago Desglose (sl_rp_liquidacion_pagos_mensuales_primer_pago_desglose).
/// Filtros por FechaDesde/FechaHasta, Productos, Planes, Sponsors, GrupoProducto (mismos parámetros que liquidación totales cabecera).
/// </summary>
public class ConsultarLiquidacionPagosMensualesPrimerPagoDesgloseCasoDeUso
{
    private readonly ILiquidacionPagosMensualesPrimerPagoDesgloseRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el caso de uso con el repositorio y el logger.
    /// </summary>
    public ConsultarLiquidacionPagosMensualesPrimerPagoDesgloseCasoDeUso(
        ILiquidacionPagosMensualesPrimerPagoDesgloseRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta. Si se indican pagina y tamanoPagina, devuelve datos paginados; si no, todos los datos.
    /// </summary>
    public async Task<RespuestaConsultaRepositorio<LiquidacionPagosMensualesPrimerPagoDesgloseItemDto>> EjecutarAsync(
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
                var (datos, totalRegistros) = await _repositorio.ConsultarPagosMensualesPrimerPagoDesgloseAsync(
                    request, pagina.Value, tamanoPagina.Value, cancellationToken);
                return RespuestaConsultaRepositorio<LiquidacionPagosMensualesPrimerPagoDesgloseItemDto>.ConPaginacion(
                    datos, totalRegistros, pagina.Value, tamanoPagina.Value);
            }

            var requestExportar = new LiquidacionTotalesCabeceraExportarRequest(
                request.FechaHasta,
                request.FechaDesde,
                request.Productos,
                request.Planes,
                request.Sponsors,
                request.GrupoProducto);
            var lista = await _repositorio.ConsultarPagosMensualesPrimerPagoDesgloseParaExportarAsync(requestExportar, cancellationToken);
            return RespuestaConsultaRepositorio<LiquidacionPagosMensualesPrimerPagoDesgloseItemDto>.SinPaginacion(lista);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar liquidación pagos mensuales primer pago desglose", ex);
            throw new ErrorOperacionException("Error al consultar liquidación pagos mensuales primer pago desglose", ex);
        }
    }
}
