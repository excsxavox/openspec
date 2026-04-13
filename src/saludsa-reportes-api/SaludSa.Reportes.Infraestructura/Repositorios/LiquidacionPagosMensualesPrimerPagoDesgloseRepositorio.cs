using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Liquidación Pagos Mensuales Primer Pago Desglose (sl_rp_liquidacion_pagos_mensuales_primer_pago_desglose).
/// Aplica filtros por fechas (CMP_FECHA_PAGADA), productos, planes, sponsors y grupo de producto; agrupa por MES, ANIO y MES_LETRAS (COUNT de ID_CLIENTE_PLAN_PRODUCTO no nulo).
/// </summary>
public class LiquidacionPagosMensualesPrimerPagoDesgloseRepositorio : ILiquidacionPagosMensualesPrimerPagoDesgloseRepositorio
{
    private const string MENSAJE_ERROR_CONSULTA = "Error al consultar liquidación pagos mensuales primer pago desglose";
    private const string MENSAJE_ERROR_EXPORTAR = "Error al exportar liquidación pagos mensuales primer pago desglose";

    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el repositorio con la factoría de contexto y el logger.
    /// </summary>
    public LiquidacionPagosMensualesPrimerPagoDesgloseRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public Task<(List<LiquidacionPagosMensualesPrimerPagoDesgloseItemDto> Datos, int TotalRegistros)> ConsultarPagosMensualesPrimerPagoDesgloseAsync(
        LiquidacionTotalesCabeceraConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
        => LiquidacionPagosMensualesDesgloseRepositorioEjecucion.EjecutarConsultaPaginadaAsync(
            _dbContextFactory,
            _loggerEventGrid,
            MENSAJE_ERROR_CONSULTA,
            request,
            pagina,
            tamanoPagina,
            LiquidacionPagosMensualesDesgloseConsultaComun.ConstruirConsultaAgregadaPrimerPago,
            LiquidacionPagosMensualesDesgloseConsultaComun.OrdenarResultadoDesglose,
            cancellationToken);

    /// <inheritdoc />
    public Task<List<LiquidacionPagosMensualesPrimerPagoDesgloseItemDto>> ConsultarPagosMensualesPrimerPagoDesgloseParaExportarAsync(
        LiquidacionTotalesCabeceraExportarRequest request,
        CancellationToken cancellationToken = default)
        => LiquidacionPagosMensualesDesgloseRepositorioEjecucion.EjecutarConsultaExportarAsync(
            _dbContextFactory,
            _loggerEventGrid,
            MENSAJE_ERROR_EXPORTAR,
            request,
            LiquidacionPagosMensualesDesgloseConsultaComun.ConstruirConsultaAgregadaPrimerPago,
            LiquidacionPagosMensualesDesgloseConsultaComun.OrdenarResultadoDesglose,
            cancellationToken);
}
