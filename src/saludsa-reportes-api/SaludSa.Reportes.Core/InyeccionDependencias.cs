using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reportes.Aplicacion.CasosUso;
using SaludSa.Compartido.Logging.Abstractions;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.CasosDeUso.Providers;
using Reportes.Aplicacion.Puertos;
using Reportes.Aplicacion.Servicios;

namespace Reportes.Aplicacion;

public static class InyeccionDependencias
{
    public static IServiceCollection AgregarAplicacion(this IServiceCollection services)
    {
        // Registrar casos de uso
        services.AddScoped<ObtenerEmbedTokenPowerBiCasoDeUso>();
        services.AddScoped<IObtenerEmbedTokenPowerBiCasoDeUso>(sp => sp.GetRequiredService<ObtenerEmbedTokenPowerBiCasoDeUso>());
        services.AddScoped<ConsultarVentasCasoDeUso>();
        services.AddScoped<ConsultarTotalesCasoDeUso>();
        services.AddScoped<ConsultarCancelacionesCasoDeUso>();
        services.AddScoped<ObtenerFiltrosVentasDesempenoCasoDeUso>();
        services.AddScoped<ConsultarVentasDesempenoCasoDeUso>();
        services.AddScoped<ObtenerFiltrosCuotasCobradasCasoDeUso>();
        services.AddScoped<ConsultarCuotasCobradasCasoDeUso>();
        services.AddScoped<ConsultarDetallePagosCasoDeUso>();
        services.AddScoped<ConsultarTotalesDetallePagosCasoDeUso>();
        services.AddScoped<ConsultarDetallePagosGrupalesCasoDeUso>();
        services.AddScoped<ObtenerFiltrosAlertasCasoDeUso>();
        services.AddScoped<ConsultarAlertasReventasCasoDeUso>();
        services.AddScoped<ConsultarAlertasCancelacionesCuota01CasoDeUso>();
        services.AddScoped<ConsultarAlertasCancelacionesVendedorCasoDeUso>();
        services.AddScoped<ConsultarAlertasDevolucionesCasoDeUso>();
        services.AddScoped<ConsultarMovimientoAgenciasCasoDeUso>();
        services.AddScoped<ConsultarSiniestrosCasoDeUso>();
        services.AddScoped<ConsultarDigitalizacionCasoDeUso>();
        services.AddScoped<ConsultarRequerimientosCasoDeUso>();
        services.AddScoped<ConsultarLiquidacionResumenCasoDeUso>();
        services.AddScoped<ConsultarLiquidacionMensualProductoCasoDeUso>();
        services.AddScoped<ConsultarLiquidacionDistribucionPrimasCasoDeUso>();
        services.AddScoped<ConsultarLiquidacionTotalesCabeceraCasoDeUso>();
        services.AddScoped<ConsultarLiquidacionPagosMensualesPrimerPagoDesgloseCasoDeUso>();
        services.AddScoped<ConsultarLiquidacionPagosMensualesSegundoPagoDesgloseCasoDeUso>();
        services.AddScoped<ConsultarLiquidacionCobrosNoRealizadosDesgloceCasoDeUso>();
        services.AddScoped<ConsultarLiquidacionCabeceraSubDetalleDiarioCasoDeUso>();
        services.AddScoped<ConsultarTarifaPlanProductoComponentesPrimasCasoDeUso>();
        services.AddScoped<ConsultarLiquidacionTotalesPrimaCasoDeUso>();

        // Registrar servicios de agrupación de casos de uso (reduce parámetros del constructor)
        services.AddScoped<ReporteCasosDeUsoVentas>();
        services.AddScoped<ReporteCasosDeUsoDesempeno>();
        services.AddScoped<ReporteCasosDeUsoCuotasCobradas>();
        services.AddScoped<ReporteCasosDeUsoAlertas>();
        services.AddScoped<ReporteCasosDeUsoMovimientoAgencias>();
        services.AddScoped<ReporteCasosDeUsoSiniestros>();
        services.AddScoped<ReporteCasosDeUsoDigitalizacion>();
        services.AddScoped<ReporteCasosDeUsoRequerimientos>();
        services.AddScoped<ReporteCasosDeUsoLiquidacionResumen>();
        services.AddScoped<ReporteCasosDeUsoLiquidacionMensualProducto>();
        services.AddScoped<ReporteCasosDeUsoLiquidacionDistribucionPrimas>();
        services.AddScoped<ReporteCasosDeUsoLiquidacionTotalesCabecera>();
        services.AddScoped<ReporteCasosDeUsoPagosMensualesPrimerPagoDesglose>();
        services.AddScoped<ReporteCasosDeUsoPagosMensualesSegundoPagoDesglose>();
        services.AddScoped<ReporteCasosDeUsoCobrosNoRealizadosDesgloce>();
        services.AddScoped<ReporteCasosDeUsoLiquidacionCabeceraSubDetalleDiario>();
        services.AddScoped<ReporteCasosDeUsoTarifaPlanProductoComponentesPrimas>();
        services.AddScoped<ReporteCasosDeUsoLiquidacionTotalesPrima>();
        services.AddScoped<ReporteCasosDeUsoFacturacion>();

        // Registrar grupos de casos de uso (reduce parámetros del constructor principal)
        services.AddScoped<ReporteCasosDeUsoOperativos>();
        services.AddScoped<ReporteCasosDeUsoAdministrativos>();
        services.AddScoped<ReporteCasosDeUsoAgrupados>();
        
        // Registrar servicios de exportación (ILoggerPort para métricas de duración y Event Grid)
        services.AddScoped<ExportService>(sp => new ExportService(
            sp,
            sp.GetRequiredService<IConfiguration>(),
            sp.GetService<ILoggerPort>()));
        services.AddScoped<IExportService>(sp => sp.GetRequiredService<ExportService>());
        services.AddScoped<ExportStrategyFactory>();
        
        // Registrar servicio para procesar columnas dinámicas desde JSON
        services.AddScoped<ProcesarColumnasDinamicasService>();
        
        // Registrar providers de datos
        services.AddScoped<IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteVentasExportarRequest, Reportes.Aplicacion.DTOs.ReporteVentasItemDto>, ReporteVentasDataProvider>();
        services.AddScoped<IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteTotalExportarRequest, Reportes.Aplicacion.DTOs.ReporteTotalItemDto>, ReporteTotalDataProvider>();
        services.AddScoped<IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteCancelacionesFiltrosRequest, Reportes.Aplicacion.DTOs.ReporteCancelacionesItemDto>, ReporteCancelacionesDataProvider>();
        services.AddScoped<IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteVentasDesempenoExportarRequest, Reportes.Aplicacion.DTOs.ReporteVentasDesempenoItemDto>, VentasDesempenoDataProvider>();
        services.AddScoped<IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteCuotasCobradasExportarRequest, Reportes.Aplicacion.DTOs.ReporteCuotasCobradasItemDto>, CuotasCobradasDataProvider>();
        services.AddScoped<IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteDetallePagosExportarRequest, Reportes.Aplicacion.DTOs.ReporteDetallePagosItemDto>, DetallePagosDataProvider>();
        services.AddScoped<IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteDetallePagosExportarRequest, Reportes.Aplicacion.DTOs.ReporteDetallePagosGrupalesItemDto>, DetallePagosGrupalesDataProvider>();
        services.AddScoped<IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteAlertasReventasExportarRequest, Reportes.Aplicacion.DTOs.ReporteAlertasReventasItemDto>, AlertasReventasDataProvider>();
        services.AddScoped<IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteAlertasCancelacionesCuota01ExportarRequest, Reportes.Aplicacion.DTOs.ReporteAlertasCancelacionesCuota01ItemDto>, AlertasCancelacionesCuota01DataProvider>();
        services.AddScoped<IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteAlertasCancelacionesVendedorExportarRequest, Reportes.Aplicacion.DTOs.ReporteAlertasCancelacionesVendedorItemDto>, AlertasCancelacionesVendedorDataProvider>();
        services.AddScoped<IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteAlertasDevolucionesExportarRequest, Reportes.Aplicacion.DTOs.ReporteAlertasDevolucionesItemDto>, AlertasDevolucionesDataProvider>();
        services.AddScoped<IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteMovimientoAgenciasExportarRequest, Reportes.Aplicacion.DTOs.ReporteMovimientoAgenciasItemDto>, MovimientoAgenciasDataProvider>();
        services.AddScoped<IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteSiniestrosExportarRequest, Reportes.Aplicacion.DTOs.ReporteSiniestrosItemDto>, ReporteSiniestrosDataProvider>();
        services.AddScoped<IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteDigitalizacionExportarRequest, Reportes.Aplicacion.DTOs.ReporteDigitalizacionItemDto>, ReporteDigitalizacionDataProvider>();
        services.AddScoped<IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteRequerimientosExportarRequest, Reportes.Aplicacion.DTOs.ReporteRequerimientosItemDto>, ReporteRequerimientosDataProvider>();
        services.AddScoped<IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteLiquidacionResumenExportarRequest, Reportes.Aplicacion.DTOs.ReporteLiquidacionResumenItemDto>, ReporteLiquidacionResumenDataProvider>();
        services.AddScoped<IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteLiquidacionMensualProductoExportarRequest, Reportes.Aplicacion.DTOs.ReporteLiquidacionMensualProductoItemDto>, ReporteLiquidacionMensualProductoDataProvider>();
        services.AddScoped<IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteLiquidacionDistribucionPrimasExportarRequest, Reportes.Aplicacion.DTOs.ReporteLiquidacionDistribucionPrimasItemDto>, ReporteLiquidacionDistribucionPrimasDataProvider>();

        return services;
    }
}