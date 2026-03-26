using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.CasosUso;

namespace Reportes.Aplicacion.Servicios;

/// <summary>
/// Agrupa los casos de uso de reportes operativos (ventas, desempeño, cuotas, alertas)
/// </summary>
public class ReporteCasosDeUsoOperativos
{
    public ReporteCasosDeUsoVentas Ventas { get; }
    public ReporteCasosDeUsoDesempeno Desempeno { get; }
    public ReporteCasosDeUsoCuotasCobradas CuotasCobradas { get; }
    public ReporteCasosDeUsoAlertas Alertas { get; }

    public ReporteCasosDeUsoOperativos(
        ReporteCasosDeUsoVentas ventas,
        ReporteCasosDeUsoDesempeno desempeno,
        ReporteCasosDeUsoCuotasCobradas cuotasCobradas,
        ReporteCasosDeUsoAlertas alertas)
    {
        Ventas = ventas ?? throw new ArgumentNullException(nameof(ventas));
        Desempeno = desempeno ?? throw new ArgumentNullException(nameof(desempeno));
        CuotasCobradas = cuotasCobradas ?? throw new ArgumentNullException(nameof(cuotasCobradas));
        Alertas = alertas ?? throw new ArgumentNullException(nameof(alertas));
    }
}

/// <summary>
/// Agrupa los casos de uso de reportes administrativos (movimiento agencias, siniestros, digitalización, requerimientos, liquidación resumen, liquidación mensual producto, liquidación distribución primas)
/// </summary>
public class ReporteCasosDeUsoAdministrativos
{
    public ReporteCasosDeUsoMovimientoAgencias MovimientoAgencias { get; }
    public ReporteCasosDeUsoSiniestros Siniestros { get; }
    public ReporteCasosDeUsoDigitalizacion Digitalizacion { get; }
    public ReporteCasosDeUsoRequerimientos Requerimientos { get; }
    public ReporteCasosDeUsoLiquidacionResumen LiquidacionResumen { get; }
    public ReporteCasosDeUsoLiquidacionMensualProducto LiquidacionMensualProducto { get; }
    public ReporteCasosDeUsoLiquidacionDistribucionPrimas LiquidacionDistribucionPrimas { get; }
    public ReporteCasosDeUsoLiquidacionTotalesCabecera LiquidacionTotalesCabecera { get; }

    // Agrupa ocho subgrupos de casos de uso administrativos; csharpsquid:S107
#pragma warning disable S107
    public ReporteCasosDeUsoAdministrativos(
        ReporteCasosDeUsoMovimientoAgencias movimientoAgencias,
        ReporteCasosDeUsoSiniestros siniestros,
        ReporteCasosDeUsoDigitalizacion digitalizacion,
        ReporteCasosDeUsoRequerimientos requerimientos,
        ReporteCasosDeUsoLiquidacionResumen liquidacionResumen,
        ReporteCasosDeUsoLiquidacionMensualProducto liquidacionMensualProducto,
        ReporteCasosDeUsoLiquidacionDistribucionPrimas liquidacionDistribucionPrimas,
        ReporteCasosDeUsoLiquidacionTotalesCabecera liquidacionTotalesCabecera)
    {
        MovimientoAgencias = movimientoAgencias ?? throw new ArgumentNullException(nameof(movimientoAgencias));
        Siniestros = siniestros ?? throw new ArgumentNullException(nameof(siniestros));
        Digitalizacion = digitalizacion ?? throw new ArgumentNullException(nameof(digitalizacion));
        Requerimientos = requerimientos ?? throw new ArgumentNullException(nameof(requerimientos));
        LiquidacionResumen = liquidacionResumen ?? throw new ArgumentNullException(nameof(liquidacionResumen));
        LiquidacionMensualProducto = liquidacionMensualProducto ?? throw new ArgumentNullException(nameof(liquidacionMensualProducto));
        LiquidacionDistribucionPrimas = liquidacionDistribucionPrimas ?? throw new ArgumentNullException(nameof(liquidacionDistribucionPrimas));
        LiquidacionTotalesCabecera = liquidacionTotalesCabecera ?? throw new ArgumentNullException(nameof(liquidacionTotalesCabecera));
    }
#pragma warning restore S107
}

/// <summary>
/// Agrupa los casos de uso de reportes para reducir el número de parámetros en el constructor del controlador
/// Esta clase sigue el patrón de agrupación de dependencias para cumplir con la regla S107 (máximo 7 parámetros)
/// </summary>
public class ReporteCasosDeUsoAgrupados
{
    public ReporteCasosDeUsoVentas Ventas => Operativos.Ventas;
    public ReporteCasosDeUsoDesempeno Desempeno => Operativos.Desempeno;
    public ReporteCasosDeUsoCuotasCobradas CuotasCobradas => Operativos.CuotasCobradas;
    public ReporteCasosDeUsoAlertas Alertas => Operativos.Alertas;
    public ReporteCasosDeUsoMovimientoAgencias MovimientoAgencias => Administrativos.MovimientoAgencias;
    public ReporteCasosDeUsoSiniestros Siniestros => Administrativos.Siniestros;
    public ReporteCasosDeUsoDigitalizacion Digitalizacion => Administrativos.Digitalizacion;
    public ReporteCasosDeUsoRequerimientos Requerimientos => Administrativos.Requerimientos;
    public ReporteCasosDeUsoLiquidacionResumen LiquidacionResumen => Administrativos.LiquidacionResumen;
    public ReporteCasosDeUsoLiquidacionMensualProducto LiquidacionMensualProducto => Administrativos.LiquidacionMensualProducto;
    public ReporteCasosDeUsoLiquidacionDistribucionPrimas LiquidacionDistribucionPrimas => Administrativos.LiquidacionDistribucionPrimas;
    public ReporteCasosDeUsoLiquidacionTotalesCabecera LiquidacionTotalesCabecera => Administrativos.LiquidacionTotalesCabecera;
    public ReporteCasosDeUsoFacturacion Facturacion { get; }

    private ReporteCasosDeUsoOperativos Operativos { get; }
    private ReporteCasosDeUsoAdministrativos Administrativos { get; }

    public ReporteCasosDeUsoAgrupados(
        ReporteCasosDeUsoOperativos operativos,
        ReporteCasosDeUsoAdministrativos administrativos,
        ReporteCasosDeUsoFacturacion facturacion)
    {
        Operativos = operativos ?? throw new ArgumentNullException(nameof(operativos));
        Administrativos = administrativos ?? throw new ArgumentNullException(nameof(administrativos));
        Facturacion = facturacion ?? throw new ArgumentNullException(nameof(facturacion));
    }
}

/// <summary>
/// Agrupa los casos de uso de reportes de ventas
/// </summary>
public class ReporteCasosDeUsoVentas
{
    public ConsultarVentasCasoDeUso ConsultarVentas { get; }
    public ConsultarTotalesCasoDeUso ConsultarTotales { get; }
    public ConsultarCancelacionesCasoDeUso ConsultarCancelaciones { get; }
    public ConsultarDetallePagosCasoDeUso ConsultarDetallePagos { get; }
    public ConsultarTotalesDetallePagosCasoDeUso ConsultarTotalesDetallePagos { get; }
    public ConsultarDetallePagosGrupalesCasoDeUso ConsultarDetallePagosGrupales { get; }

    public ReporteCasosDeUsoVentas(
        ConsultarVentasCasoDeUso consultarVentas,
        ConsultarTotalesCasoDeUso consultarTotales,
        ConsultarCancelacionesCasoDeUso consultarCancelaciones,
        ConsultarDetallePagosCasoDeUso consultarDetallePagos,
        ConsultarTotalesDetallePagosCasoDeUso consultarTotalesDetallePagos,
        ConsultarDetallePagosGrupalesCasoDeUso consultarDetallePagosGrupales)
    {
        ConsultarVentas = consultarVentas ?? throw new ArgumentNullException(nameof(consultarVentas));
        ConsultarTotales = consultarTotales ?? throw new ArgumentNullException(nameof(consultarTotales));
        ConsultarCancelaciones = consultarCancelaciones ?? throw new ArgumentNullException(nameof(consultarCancelaciones));
        ConsultarDetallePagos = consultarDetallePagos ?? throw new ArgumentNullException(nameof(consultarDetallePagos));
        ConsultarTotalesDetallePagos = consultarTotalesDetallePagos ?? throw new ArgumentNullException(nameof(consultarTotalesDetallePagos));
        ConsultarDetallePagosGrupales = consultarDetallePagosGrupales ?? throw new ArgumentNullException(nameof(consultarDetallePagosGrupales));
    }
}

/// <summary>
/// Agrupa los casos de uso de reportes de desempeño
/// </summary>
public class ReporteCasosDeUsoDesempeno
{
    public ObtenerFiltrosVentasDesempenoCasoDeUso ObtenerFiltros { get; }
    public ConsultarVentasDesempenoCasoDeUso Consultar { get; }

    public ReporteCasosDeUsoDesempeno(
        ObtenerFiltrosVentasDesempenoCasoDeUso obtenerFiltros,
        ConsultarVentasDesempenoCasoDeUso consultar)
    {
        ObtenerFiltros = obtenerFiltros ?? throw new ArgumentNullException(nameof(obtenerFiltros));
        Consultar = consultar ?? throw new ArgumentNullException(nameof(consultar));
    }
}

/// <summary>
/// Agrupa los casos de uso de reportes de cuotas cobradas
/// </summary>
public class ReporteCasosDeUsoCuotasCobradas
{
    public ObtenerFiltrosCuotasCobradasCasoDeUso ObtenerFiltros { get; }
    public ConsultarCuotasCobradasCasoDeUso Consultar { get; }

    public ReporteCasosDeUsoCuotasCobradas(
        ObtenerFiltrosCuotasCobradasCasoDeUso obtenerFiltros,
        ConsultarCuotasCobradasCasoDeUso consultar)
    {
        ObtenerFiltros = obtenerFiltros ?? throw new ArgumentNullException(nameof(obtenerFiltros));
        Consultar = consultar ?? throw new ArgumentNullException(nameof(consultar));
    }
}

/// <summary>
/// Agrupa los casos de uso de reportes de alertas
/// </summary>
public class ReporteCasosDeUsoAlertas
{
    public ObtenerFiltrosAlertasCasoDeUso ObtenerFiltros { get; }
    public ConsultarAlertasReventasCasoDeUso ConsultarReventas { get; }
    public ConsultarAlertasCancelacionesCuota01CasoDeUso ConsultarCancelacionesCuota01 { get; }
    public ConsultarAlertasCancelacionesVendedorCasoDeUso ConsultarCancelacionesVendedor { get; }
    public ConsultarAlertasDevolucionesCasoDeUso ConsultarDevoluciones { get; }

    public ReporteCasosDeUsoAlertas(
        ObtenerFiltrosAlertasCasoDeUso obtenerFiltros,
        ConsultarAlertasReventasCasoDeUso consultarReventas,
        ConsultarAlertasCancelacionesCuota01CasoDeUso consultarCancelacionesCuota01,
        ConsultarAlertasCancelacionesVendedorCasoDeUso consultarCancelacionesVendedor,
        ConsultarAlertasDevolucionesCasoDeUso consultarDevoluciones)
    {
        ObtenerFiltros = obtenerFiltros ?? throw new ArgumentNullException(nameof(obtenerFiltros));
        ConsultarReventas = consultarReventas ?? throw new ArgumentNullException(nameof(consultarReventas));
        ConsultarCancelacionesCuota01 = consultarCancelacionesCuota01 ?? throw new ArgumentNullException(nameof(consultarCancelacionesCuota01));
        ConsultarCancelacionesVendedor = consultarCancelacionesVendedor ?? throw new ArgumentNullException(nameof(consultarCancelacionesVendedor));
        ConsultarDevoluciones = consultarDevoluciones ?? throw new ArgumentNullException(nameof(consultarDevoluciones));
    }
}

/// <summary>
/// Agrupa los casos de uso de reportes de movimiento de agencias
/// </summary>
public class ReporteCasosDeUsoMovimientoAgencias
{
    public ConsultarMovimientoAgenciasCasoDeUso Consultar { get; }

    public ReporteCasosDeUsoMovimientoAgencias(
        ConsultarMovimientoAgenciasCasoDeUso consultar)
    {
        Consultar = consultar ?? throw new ArgumentNullException(nameof(consultar));
    }
}

/// <summary>
/// Agrupa los casos de uso de reportes de siniestros
/// </summary>
public class ReporteCasosDeUsoSiniestros
{
    public ConsultarSiniestrosCasoDeUso ConsultarSiniestros { get; }

    public ReporteCasosDeUsoSiniestros(
        ConsultarSiniestrosCasoDeUso consultarSiniestros)
    {
        ConsultarSiniestros = consultarSiniestros ?? throw new ArgumentNullException(nameof(consultarSiniestros));
    }
}

/// <summary>
/// Agrupa los casos de uso de reportes de digitalización
/// </summary>
public class ReporteCasosDeUsoDigitalizacion
{
    public ConsultarDigitalizacionCasoDeUso Consultar { get; }

    public ReporteCasosDeUsoDigitalizacion(
        ConsultarDigitalizacionCasoDeUso consultar)
    {
        Consultar = consultar ?? throw new ArgumentNullException(nameof(consultar));
    }
}

/// <summary>
/// Agrupa los casos de uso de reportes de requerimientos
/// </summary>
public class ReporteCasosDeUsoRequerimientos
{
    public ConsultarRequerimientosCasoDeUso Consultar { get; }

    public ReporteCasosDeUsoRequerimientos(
        ConsultarRequerimientosCasoDeUso consultar)
    {
        Consultar = consultar ?? throw new ArgumentNullException(nameof(consultar));
    }
}

/// <summary>
/// Agrupa los casos de uso del reporte de liquidación resumen
/// </summary>
public class ReporteCasosDeUsoLiquidacionResumen
{
    public ConsultarLiquidacionResumenCasoDeUso Consultar { get; }

    public ReporteCasosDeUsoLiquidacionResumen(
        ConsultarLiquidacionResumenCasoDeUso consultar)
    {
        Consultar = consultar ?? throw new ArgumentNullException(nameof(consultar));
    }
}

/// <summary>
/// Agrupa el caso de uso del Reporte de Liquidación Mensual por Producto.
/// </summary>
public class ReporteCasosDeUsoLiquidacionMensualProducto
{
    public ConsultarLiquidacionMensualProductoCasoDeUso Consultar { get; }

    public ReporteCasosDeUsoLiquidacionMensualProducto(
        ConsultarLiquidacionMensualProductoCasoDeUso consultar)
    {
        Consultar = consultar ?? throw new ArgumentNullException(nameof(consultar));
    }
}

/// <summary>
/// Agrupa el caso de uso del Reporte de Liquidación Distribución de Primas.
/// </summary>
public class ReporteCasosDeUsoLiquidacionDistribucionPrimas
{
    public ConsultarLiquidacionDistribucionPrimasCasoDeUso Consultar { get; }

    public ReporteCasosDeUsoLiquidacionDistribucionPrimas(
        ConsultarLiquidacionDistribucionPrimasCasoDeUso consultar)
    {
        Consultar = consultar ?? throw new ArgumentNullException(nameof(consultar));
    }
}

/// <summary>
/// Agrupa el caso de uso del Reporte de Liquidación Totales Cabecera (sl_rp_liquidacion_totales_cabecera).
/// </summary>
public class ReporteCasosDeUsoLiquidacionTotalesCabecera
{
    /// <summary>
    /// Caso de uso para consultar liquidación totales cabecera con filtros (fechas, Productos, Planes, Sponsors, GrupoProducto).
    /// </summary>
    public ConsultarLiquidacionTotalesCabeceraCasoDeUso Consultar { get; }

    /// <summary>
    /// Inicializa el grupo con el caso de uso de consulta.
    /// </summary>
    public ReporteCasosDeUsoLiquidacionTotalesCabecera(
        ConsultarLiquidacionTotalesCabeceraCasoDeUso consultar)
    {
        Consultar = consultar ?? throw new ArgumentNullException(nameof(consultar));
    }
}

/// <summary>
/// Agrupa el caso de uso del Reporte de Liquidación Pagos Mensuales Primer Pago Desglose (sl_rp_liquidacion_pagos_mensuales_primer_pago_desglose).
/// </summary>
public class ReporteCasosDeUsoPagosMensualesPrimerPagoDesglose
{
    /// <summary>
    /// Caso de uso para consultar pagos mensuales primer pago desglose con filtros (fechas, Productos, Planes, Sponsors, GrupoProducto).
    /// </summary>
    public ConsultarLiquidacionPagosMensualesPrimerPagoDesgloseCasoDeUso Consultar { get; }

    /// <summary>
    /// Inicializa el grupo con el caso de uso de consulta.
    /// </summary>
    public ReporteCasosDeUsoPagosMensualesPrimerPagoDesglose(
        ConsultarLiquidacionPagosMensualesPrimerPagoDesgloseCasoDeUso consultar)
    {
        Consultar = consultar ?? throw new ArgumentNullException(nameof(consultar));
    }
}

/// <summary>
/// Agrupa los casos de uso de reportes de pagos mensuales segundo pago desglose.
/// </summary>
public class ReporteCasosDeUsoPagosMensualesSegundoPagoDesglose
{
    /// <summary>
    /// Caso de uso para consultar pagos mensuales segundo pago desglose con filtros (fechas, Productos, Planes, Sponsors, GrupoProducto; PRIMER_PAGO = 0).
    /// </summary>
    public ConsultarLiquidacionPagosMensualesSegundoPagoDesgloseCasoDeUso Consultar { get; }

    /// <summary>
    /// Inicializa el grupo con el caso de uso de consulta.
    /// </summary>
    public ReporteCasosDeUsoPagosMensualesSegundoPagoDesglose(
        ConsultarLiquidacionPagosMensualesSegundoPagoDesgloseCasoDeUso consultar)
    {
        Consultar = consultar ?? throw new ArgumentNullException(nameof(consultar));
    }
}

/// <summary>
/// Agrupa los casos de uso de reportes de cobros no realizados desglose.
/// </summary>
public class ReporteCasosDeUsoCobrosNoRealizadosDesgloce
{
    /// <summary>
    /// Caso de uso para consultar cobros no realizados desglose (mes con fin = min(último día mes, hoy); filtros Productos, Planes, Sponsors, GrupoProducto).
    /// </summary>
    public ConsultarLiquidacionCobrosNoRealizadosDesgloceCasoDeUso Consultar { get; }

    /// <summary>
    /// Inicializa el grupo con el caso de uso de consulta.
    /// </summary>
    public ReporteCasosDeUsoCobrosNoRealizadosDesgloce(
        ConsultarLiquidacionCobrosNoRealizadosDesgloceCasoDeUso consultar)
    {
        Consultar = consultar ?? throw new ArgumentNullException(nameof(consultar));
    }
}

/// <summary>
/// Agrupa el caso de uso del reporte sl_rp_liquidacion_cabecera_sub_detalle_diario (vigencia + filtros por listas).
/// </summary>
public class ReporteCasosDeUsoLiquidacionCabeceraSubDetalleDiario
{
    /// <summary>
    /// Caso de uso de consulta / exportación lógica del sub detalle diario.
    /// </summary>
    public ConsultarLiquidacionCabeceraSubDetalleDiarioCasoDeUso Consultar { get; }

    /// <summary>
    /// Inicializa el grupo con el caso de uso de consulta.
    /// </summary>
    public ReporteCasosDeUsoLiquidacionCabeceraSubDetalleDiario(
        ConsultarLiquidacionCabeceraSubDetalleDiarioCasoDeUso consultar)
    {
        Consultar = consultar ?? throw new ArgumentNullException(nameof(consultar));
    }
}

/// <summary>
/// Agrupa el caso de uso del reporte de componentes de tarifa y primas (tarifas plan producto + ASB + pagos cuota).
/// </summary>
public class ReporteCasosDeUsoTarifaPlanProductoComponentesPrimas
{
    /// <summary>
    /// Caso de uso de consulta (mismo <c>LiquidacionTotalesCabeceraConsultaRequest</c> que el resto de facturación).
    /// </summary>
    public ConsultarTarifaPlanProductoComponentesPrimasCasoDeUso Consultar { get; }

    /// <summary>
    /// Inicializa el grupo con el caso de uso de consulta.
    /// </summary>
    public ReporteCasosDeUsoTarifaPlanProductoComponentesPrimas(
        ConsultarTarifaPlanProductoComponentesPrimasCasoDeUso consultar)
    {
        Consultar = consultar ?? throw new ArgumentNullException(nameof(consultar));
    }
}

/// <summary>
/// Agrupa el caso de uso del reporte <c>sl_rp_liquidacion_totales_prima</c> (totales prima / pop-up tarifas, LINQ).
/// </summary>
public class ReporteCasosDeUsoLiquidacionTotalesPrima
{
    /// <summary>
    /// Caso de uso de consulta con el mismo body que el resto de facturación.
    /// </summary>
    public ConsultarLiquidacionTotalesPrimaCasoDeUso Consultar { get; }

    /// <summary>
    /// Inicializa el grupo con el caso de uso de consulta.
    /// </summary>
    public ReporteCasosDeUsoLiquidacionTotalesPrima(ConsultarLiquidacionTotalesPrimaCasoDeUso consultar)
    {
        Consultar = consultar ?? throw new ArgumentNullException(nameof(consultar));
    }
}

/// <summary>
/// Agrupa los casos de uso de reportes de facturación (liquidación totales cabecera, pagos mensuales primer y segundo pago desglose, cobros no realizados desglose).
/// Base de datos: misma conexión Fabric (reportes/facturación).
/// </summary>
public class ReporteCasosDeUsoFacturacion
{
    /// <summary>
    /// Liquidación Totales Cabecera (sl_rp_liquidacion_totales_cabecera).
    /// </summary>
    public ReporteCasosDeUsoLiquidacionTotalesCabecera LiquidacionTotalesCabecera { get; }

    /// <summary>
    /// Pagos Mensuales Primer Pago Desglose (sl_rp_liquidacion_pagos_mensuales_primer_pago_desglose).
    /// </summary>
    public ReporteCasosDeUsoPagosMensualesPrimerPagoDesglose PagosMensualesPrimerPagoDesglose { get; }

    /// <summary>
    /// Pagos Mensuales Segundo Pago Desglose (sl_rp_liquidacion_pagos_mensuales_segundo_pago_desglose; PRIMER_PAGO = 0).
    /// </summary>
    public ReporteCasosDeUsoPagosMensualesSegundoPagoDesglose PagosMensualesSegundoPagoDesglose { get; }

    /// <summary>
    /// Cobros No Realizados Desglose (sl_rp_liquidacion_cobros_no_realizados_desgloce; periodo = mes con fin min(último día, hoy)).
    /// </summary>
    public ReporteCasosDeUsoCobrosNoRealizadosDesgloce CobrosNoRealizadosDesgloce { get; }

    /// <summary>
    /// Cabecera Sub Detalle Diario (sl_rp_liquidacion_cabecera_sub_detalle_diario; rango FECHA_VIGENCIA).
    /// </summary>
    public ReporteCasosDeUsoLiquidacionCabeceraSubDetalleDiario CabeceraSubDetalleDiario { get; }

    /// <summary>
    /// Componentes de tarifa y primas (sl_rp_tarifas_plan_producto + joins ASB y pagos cuota).
    /// </summary>
    public ReporteCasosDeUsoTarifaPlanProductoComponentesPrimas TarifaPlanProductoComponentesPrimas { get; }

    /// <summary>
    /// Liquidación totales prima (<c>sl_rp_liquidacion_totales_prima</c>; agregación LINQ).
    /// </summary>
    public ReporteCasosDeUsoLiquidacionTotalesPrima LiquidacionTotalesPrima { get; }

    /// <summary>
    /// Inicializa el grupo con los casos de uso de facturación.
    /// </summary>
    public ReporteCasosDeUsoFacturacion(
        ReporteCasosDeUsoLiquidacionTotalesCabecera liquidacionTotalesCabecera,
        ReporteCasosDeUsoPagosMensualesPrimerPagoDesglose pagosMensualesPrimerPagoDesglose,
        ReporteCasosDeUsoPagosMensualesSegundoPagoDesglose pagosMensualesSegundoPagoDesglose,
        ReporteCasosDeUsoCobrosNoRealizadosDesgloce cobrosNoRealizadosDesgloce,
        ReporteCasosDeUsoLiquidacionCabeceraSubDetalleDiario cabeceraSubDetalleDiario,
        ReporteCasosDeUsoTarifaPlanProductoComponentesPrimas tarifaPlanProductoComponentesPrimas,
        ReporteCasosDeUsoLiquidacionTotalesPrima liquidacionTotalesPrima)
    {
        LiquidacionTotalesCabecera = liquidacionTotalesCabecera ?? throw new ArgumentNullException(nameof(liquidacionTotalesCabecera));
        PagosMensualesPrimerPagoDesglose = pagosMensualesPrimerPagoDesglose ?? throw new ArgumentNullException(nameof(pagosMensualesPrimerPagoDesglose));
        PagosMensualesSegundoPagoDesglose = pagosMensualesSegundoPagoDesglose ?? throw new ArgumentNullException(nameof(pagosMensualesSegundoPagoDesglose));
        CobrosNoRealizadosDesgloce = cobrosNoRealizadosDesgloce ?? throw new ArgumentNullException(nameof(cobrosNoRealizadosDesgloce));
        CabeceraSubDetalleDiario = cabeceraSubDetalleDiario ?? throw new ArgumentNullException(nameof(cabeceraSubDetalleDiario));
        TarifaPlanProductoComponentesPrimas = tarifaPlanProductoComponentesPrimas ?? throw new ArgumentNullException(nameof(tarifaPlanProductoComponentesPrimas));
        LiquidacionTotalesPrima = liquidacionTotalesPrima ?? throw new ArgumentNullException(nameof(liquidacionTotalesPrima));
    }
}
