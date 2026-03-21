using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Liquidación Pagos Mensuales Segundo Pago Desglose (sl_rp_liquidacion_pagos_mensuales_segundo_pago_desglose).
/// Aplica filtros por fechas (CMP_FECHA_PAGADA), PRIMER_PAGO = 0, Productos, Planes, Sponsors, GrupoProducto y agrupa por empresa, producto, grupo, plan, plan detalle, mes, año, mes letras.
/// </summary>
public class LiquidacionPagosMensualesSegundoPagoDesgloseRepositorio : ILiquidacionPagosMensualesSegundoPagoDesgloseRepositorio
{
    private const string MENSAJE_ERROR_CONSULTA = "Error al consultar liquidación pagos mensuales segundo pago desglose";
    private const string MENSAJE_ERROR_EXPORTAR = "Error al exportar liquidación pagos mensuales segundo pago desglose";

    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el repositorio con la factoría de contexto y el logger.
    /// </summary>
    public LiquidacionPagosMensualesSegundoPagoDesgloseRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public Task<(List<LiquidacionPagosMensualesSegundoPagoDesgloseItemDto> Datos, int TotalRegistros)> ConsultarPagosMensualesSegundoPagoDesgloseAsync(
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
            LiquidacionPagosMensualesDesgloseConsultaComun.ConstruirConsultaAgregadaSegundoPago,
            LiquidacionPagosMensualesDesgloseConsultaComun.OrdenarResultadoDesglose,
            cancellationToken);

    /// <inheritdoc />
    public Task<List<LiquidacionPagosMensualesSegundoPagoDesgloseItemDto>> ConsultarPagosMensualesSegundoPagoDesgloseParaExportarAsync(
        LiquidacionTotalesCabeceraExportarRequest request,
        CancellationToken cancellationToken = default)
        => LiquidacionPagosMensualesDesgloseRepositorioEjecucion.EjecutarConsultaExportarAsync(
            _dbContextFactory,
            _loggerEventGrid,
            MENSAJE_ERROR_EXPORTAR,
            request,
            LiquidacionPagosMensualesDesgloseConsultaComun.ConstruirConsultaAgregadaSegundoPago,
            LiquidacionPagosMensualesDesgloseConsultaComun.OrdenarResultadoDesglose,
            cancellationToken);
}
