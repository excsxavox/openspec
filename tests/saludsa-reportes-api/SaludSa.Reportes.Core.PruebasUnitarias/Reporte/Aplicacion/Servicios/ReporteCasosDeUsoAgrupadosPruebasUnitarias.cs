using Microsoft.Extensions.Logging;
using Moq;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.CasosUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Servicios;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.Servicios;

/// <summary>
/// Pruebas unitarias para las clases de agrupación de casos de uso de reportes
/// (<see cref="ReporteCasosDeUsoOperativos"/>, <see cref="ReporteCasosDeUsoAdministrativos"/>,
/// <see cref="ReporteCasosDeUsoAgrupados"/> y agrupadores específicos).
/// </summary>
public class ReporteCasosDeUsoAgrupadosPruebasUnitarias
{
    [Fact]
    public void ReporteCasosDeUsoOperativos_ConVentasNull_DeberiaLanzarArgumentNullException()
    {
        var mockDesempeno = CrearMockDesempeno();
        var mockCuotas = CrearMockCuotasCobradas();
        var mockAlertas = CrearMockAlertas();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReporteCasosDeUsoOperativos(
                null!,
                mockDesempeno,
                mockCuotas,
                mockAlertas));

        Assert.Equal("ventas", ex.ParamName);
    }

    [Fact]
    public void ReporteCasosDeUsoOperativos_ConDesempenoNull_DeberiaLanzarArgumentNullException()
    {
        var mockVentas = CrearMockVentas();
        var mockCuotas = CrearMockCuotasCobradas();
        var mockAlertas = CrearMockAlertas();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReporteCasosDeUsoOperativos(
                mockVentas,
                null!,
                mockCuotas,
                mockAlertas));

        Assert.Equal("desempeno", ex.ParamName);
    }

    [Fact]
    public void ReporteCasosDeUsoOperativos_ConCuotasCobradasNull_DeberiaLanzarArgumentNullException()
    {
        var mockVentas = CrearMockVentas();
        var mockDesempeno = CrearMockDesempeno();
        var mockAlertas = CrearMockAlertas();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReporteCasosDeUsoOperativos(
                mockVentas,
                mockDesempeno,
                null!,
                mockAlertas));

        Assert.Equal("cuotasCobradas", ex.ParamName);
    }

    [Fact]
    public void ReporteCasosDeUsoOperativos_ConAlertasNull_DeberiaLanzarArgumentNullException()
    {
        var mockVentas = CrearMockVentas();
        var mockDesempeno = CrearMockDesempeno();
        var mockCuotas = CrearMockCuotasCobradas();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReporteCasosDeUsoOperativos(
                mockVentas,
                mockDesempeno,
                mockCuotas,
                null!));

        Assert.Equal("alertas", ex.ParamName);
    }

    [Fact]
    public void ReporteCasosDeUsoAdministrativos_ConMovimientoAgenciasNull_DeberiaLanzarArgumentNullException()
    {
        var mockSiniestros = CrearMockSiniestros();
        var mockDigitalizacion = CrearMockDigitalizacion();
        var mockRequerimientos = CrearMockRequerimientos();
        var mockLiquidacionResumen = CrearMockLiquidacionResumen();
        var mockLiquidacionMensualProducto = CrearMockLiquidacionMensualProducto();
        var mockLiquidacionDistribucionPrimas = CrearMockLiquidacionDistribucionPrimas();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReporteCasosDeUsoAdministrativos(
                null!,
                mockSiniestros,
                mockDigitalizacion,
                mockRequerimientos,
                mockLiquidacionResumen,
                mockLiquidacionMensualProducto,
                mockLiquidacionDistribucionPrimas,
                CrearMockLiquidacionTotalesCabecera()));

        Assert.Equal("movimientoAgencias", ex.ParamName);
    }

    [Fact]
    public void ReporteCasosDeUsoAdministrativos_ConSiniestrosNull_DeberiaLanzarArgumentNullException()
    {
        var mockMovimiento = CrearMockMovimientoAgencias();
        var mockDigitalizacion = CrearMockDigitalizacion();
        var mockRequerimientos = CrearMockRequerimientos();
        var mockLiquidacionResumen = CrearMockLiquidacionResumen();
        var mockLiquidacionMensualProducto = CrearMockLiquidacionMensualProducto();
        var mockLiquidacionDistribucionPrimas = CrearMockLiquidacionDistribucionPrimas();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReporteCasosDeUsoAdministrativos(
                mockMovimiento,
                null!,
                mockDigitalizacion,
                mockRequerimientos,
                mockLiquidacionResumen,
                mockLiquidacionMensualProducto,
                mockLiquidacionDistribucionPrimas,
                CrearMockLiquidacionTotalesCabecera()));

        Assert.Equal("siniestros", ex.ParamName);
    }

    [Fact]
    public void ReporteCasosDeUsoAdministrativos_ConDigitalizacionNull_DeberiaLanzarArgumentNullException()
    {
        var mockMovimiento = CrearMockMovimientoAgencias();
        var mockSiniestros = CrearMockSiniestros();
        var mockRequerimientos = CrearMockRequerimientos();
        var mockLiquidacionResumen = CrearMockLiquidacionResumen();
        var mockLiquidacionMensualProducto = CrearMockLiquidacionMensualProducto();
        var mockLiquidacionDistribucionPrimas = CrearMockLiquidacionDistribucionPrimas();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReporteCasosDeUsoAdministrativos(
                mockMovimiento,
                mockSiniestros,
                null!,
                mockRequerimientos,
                mockLiquidacionResumen,
                mockLiquidacionMensualProducto,
                mockLiquidacionDistribucionPrimas,
                CrearMockLiquidacionTotalesCabecera()));

        Assert.Equal("digitalizacion", ex.ParamName);
    }

    [Fact]
    public void ReporteCasosDeUsoAdministrativos_ConRequerimientosNull_DeberiaLanzarArgumentNullException()
    {
        var mockMovimiento = CrearMockMovimientoAgencias();
        var mockSiniestros = CrearMockSiniestros();
        var mockDigitalizacion = CrearMockDigitalizacion();
        var mockLiquidacionResumen = CrearMockLiquidacionResumen();
        var mockLiquidacionMensualProducto = CrearMockLiquidacionMensualProducto();
        var mockLiquidacionDistribucionPrimas = CrearMockLiquidacionDistribucionPrimas();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReporteCasosDeUsoAdministrativos(
                mockMovimiento,
                mockSiniestros,
                mockDigitalizacion,
                null!,
                mockLiquidacionResumen,
                mockLiquidacionMensualProducto,
                mockLiquidacionDistribucionPrimas,
                CrearMockLiquidacionTotalesCabecera()));

        Assert.Equal("requerimientos", ex.ParamName);
    }

    [Fact]
    public void ReporteCasosDeUsoAdministrativos_ConLiquidacionResumenNull_DeberiaLanzarArgumentNullException()
    {
        var mockMovimiento = CrearMockMovimientoAgencias();
        var mockSiniestros = CrearMockSiniestros();
        var mockDigitalizacion = CrearMockDigitalizacion();
        var mockRequerimientos = CrearMockRequerimientos();
        var mockLiquidacionMensualProducto = CrearMockLiquidacionMensualProducto();
        var mockLiquidacionDistribucionPrimas = CrearMockLiquidacionDistribucionPrimas();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReporteCasosDeUsoAdministrativos(
                mockMovimiento,
                mockSiniestros,
                mockDigitalizacion,
                mockRequerimientos,
                null!,
                mockLiquidacionMensualProducto,
                mockLiquidacionDistribucionPrimas,
                CrearMockLiquidacionTotalesCabecera()));

        Assert.Equal("liquidacionResumen", ex.ParamName);
    }

    [Fact]
    public void ReporteCasosDeUsoAdministrativos_ConLiquidacionMensualProductoNull_DeberiaLanzarArgumentNullException()
    {
        var mockMovimiento = CrearMockMovimientoAgencias();
        var mockSiniestros = CrearMockSiniestros();
        var mockDigitalizacion = CrearMockDigitalizacion();
        var mockRequerimientos = CrearMockRequerimientos();
        var mockLiquidacionResumen = CrearMockLiquidacionResumen();
        var mockLiquidacionDistribucionPrimas = CrearMockLiquidacionDistribucionPrimas();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReporteCasosDeUsoAdministrativos(
                mockMovimiento,
                mockSiniestros,
                mockDigitalizacion,
                mockRequerimientos,
                mockLiquidacionResumen,
                null!,
                mockLiquidacionDistribucionPrimas,
                CrearMockLiquidacionTotalesCabecera()));

        Assert.Equal("liquidacionMensualProducto", ex.ParamName);
    }

    [Fact]
    public void ReporteCasosDeUsoAdministrativos_ConLiquidacionDistribucionPrimasNull_DeberiaLanzarArgumentNullException()
    {
        var mockMovimiento = CrearMockMovimientoAgencias();
        var mockSiniestros = CrearMockSiniestros();
        var mockDigitalizacion = CrearMockDigitalizacion();
        var mockRequerimientos = CrearMockRequerimientos();
        var mockLiquidacionResumen = CrearMockLiquidacionResumen();
        var mockLiquidacionMensualProducto = CrearMockLiquidacionMensualProducto();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReporteCasosDeUsoAdministrativos(
                mockMovimiento,
                mockSiniestros,
                mockDigitalizacion,
                mockRequerimientos,
                mockLiquidacionResumen,
                mockLiquidacionMensualProducto,
                null!,
                CrearMockLiquidacionTotalesCabecera()));

        Assert.Equal("liquidacionDistribucionPrimas", ex.ParamName);
    }

    [Fact]
    public void ReporteCasosDeUsoAdministrativos_ConLiquidacionTotalesCabeceraNull_DeberiaLanzarArgumentNullException()
    {
        var mockMovimiento = CrearMockMovimientoAgencias();
        var mockSiniestros = CrearMockSiniestros();
        var mockDigitalizacion = CrearMockDigitalizacion();
        var mockRequerimientos = CrearMockRequerimientos();
        var mockLiquidacionResumen = CrearMockLiquidacionResumen();
        var mockLiquidacionMensualProducto = CrearMockLiquidacionMensualProducto();
        var mockLiquidacionDistribucionPrimas = CrearMockLiquidacionDistribucionPrimas();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReporteCasosDeUsoAdministrativos(
                mockMovimiento,
                mockSiniestros,
                mockDigitalizacion,
                mockRequerimientos,
                mockLiquidacionResumen,
                mockLiquidacionMensualProducto,
                mockLiquidacionDistribucionPrimas,
                null!));

        Assert.Equal("liquidacionTotalesCabecera", ex.ParamName);
    }

    [Fact]
    public void ReporteCasosDeUsoAgrupados_ConOperativosNull_DeberiaLanzarArgumentNullException()
    {
        var administrativos = new ReporteCasosDeUsoAdministrativos(
            CrearMockMovimientoAgencias(),
            CrearMockSiniestros(),
            CrearMockDigitalizacion(),
            CrearMockRequerimientos(),
            CrearMockLiquidacionResumen(),
            CrearMockLiquidacionMensualProducto(),
            CrearMockLiquidacionDistribucionPrimas(),
            CrearMockLiquidacionTotalesCabecera());

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReporteCasosDeUsoAgrupados(null!, administrativos, CrearMockFacturacion()));

        Assert.Equal("operativos", ex.ParamName);
    }

    [Fact]
    public void ReporteCasosDeUsoAgrupados_ConAdministrativosNull_DeberiaLanzarArgumentNullException()
    {
        var operativos = new ReporteCasosDeUsoOperativos(
            CrearMockVentas(),
            CrearMockDesempeno(),
            CrearMockCuotasCobradas(),
            CrearMockAlertas());

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReporteCasosDeUsoAgrupados(operativos, null!, CrearMockFacturacion()));

        Assert.Equal("administrativos", ex.ParamName);
    }

    [Fact]
    public void ReporteCasosDeUsoAgrupados_ConFacturacionNull_DeberiaLanzarArgumentNullException()
    {
        var operativos = new ReporteCasosDeUsoOperativos(
            CrearMockVentas(),
            CrearMockDesempeno(),
            CrearMockCuotasCobradas(),
            CrearMockAlertas());
        var administrativos = new ReporteCasosDeUsoAdministrativos(
            CrearMockMovimientoAgencias(),
            CrearMockSiniestros(),
            CrearMockDigitalizacion(),
            CrearMockRequerimientos(),
            CrearMockLiquidacionResumen(),
            CrearMockLiquidacionMensualProducto(),
            CrearMockLiquidacionDistribucionPrimas(),
            CrearMockLiquidacionTotalesCabecera());

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReporteCasosDeUsoAgrupados(operativos, administrativos, null!));

        Assert.Equal("facturacion", ex.ParamName);
    }

    [Fact]
    public void ReporteCasosDeUsoAgrupados_Propiedades_DeberianRetornarInstanciasDeOperativosYAdministrativos()
    {
        var ventas = CrearMockVentas();
        var desempeno = CrearMockDesempeno();
        var cuotasCobradas = CrearMockCuotasCobradas();
        var alertas = CrearMockAlertas();
        var operativos = new ReporteCasosDeUsoOperativos(ventas, desempeno, cuotasCobradas, alertas);

        var movimientoAgencias = CrearMockMovimientoAgencias();
        var siniestros = CrearMockSiniestros();
        var digitalizacion = CrearMockDigitalizacion();
        var requerimientos = CrearMockRequerimientos();
        var liquidacionResumen = CrearMockLiquidacionResumen();
        var liquidacionMensualProducto = CrearMockLiquidacionMensualProducto();
        var liquidacionDistribucionPrimas = CrearMockLiquidacionDistribucionPrimas();
        var liquidacionTotalesCabecera = CrearMockLiquidacionTotalesCabecera();
        var administrativos = new ReporteCasosDeUsoAdministrativos(
            movimientoAgencias,
            siniestros,
            digitalizacion,
            requerimientos,
            liquidacionResumen,
            liquidacionMensualProducto,
            liquidacionDistribucionPrimas,
            liquidacionTotalesCabecera);

        var facturacion = CrearMockFacturacion(liquidacionTotalesCabecera);
        var agrupados = new ReporteCasosDeUsoAgrupados(operativos, administrativos, facturacion);

        Assert.Same(ventas, agrupados.Ventas);
        Assert.Same(desempeno, agrupados.Desempeno);
        Assert.Same(cuotasCobradas, agrupados.CuotasCobradas);
        Assert.Same(alertas, agrupados.Alertas);
        Assert.Same(movimientoAgencias, agrupados.MovimientoAgencias);
        Assert.Same(siniestros, agrupados.Siniestros);
        Assert.Same(digitalizacion, agrupados.Digitalizacion);
        Assert.Same(requerimientos, agrupados.Requerimientos);
        Assert.Same(liquidacionResumen, agrupados.LiquidacionResumen);
        Assert.Same(liquidacionMensualProducto, agrupados.LiquidacionMensualProducto);
        Assert.Same(liquidacionDistribucionPrimas, agrupados.LiquidacionDistribucionPrimas);
        Assert.Same(liquidacionTotalesCabecera, agrupados.LiquidacionTotalesCabecera);
        Assert.Same(facturacion, agrupados.Facturacion);
    }

    [Fact]
    public void ReporteCasosDeUsoVentas_ConConsultarVentasNull_DeberiaLanzarArgumentNullException()
    {
        var mockTotales = new Mock<ConsultarTotalesCasoDeUso>(new Mock<ITotalRepositorio>().Object, new Mock<ILoggerPort>().Object);
        var mockCancelaciones = new Mock<ConsultarCancelacionesCasoDeUso>(new Mock<ICancelacionRepositorio>().Object, new Mock<ILoggerPort>().Object);
        var mockDetallePagos = new Mock<ConsultarDetallePagosCasoDeUso>(new Mock<IDetallePagosRepositorio>().Object, new Mock<ILoggerPort>().Object);
        var mockTotalesDetallePagos = new Mock<ConsultarTotalesDetallePagosCasoDeUso>(new Mock<IDetallePagosRepositorio>().Object, new Mock<ILoggerPort>().Object);
        var mockDetallePagosGrupales = new Mock<ConsultarDetallePagosGrupalesCasoDeUso>(new Mock<IDetallePagosRepositorio>().Object, new Mock<ILoggerPort>().Object);

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReporteCasosDeUsoVentas(
                null!,
                mockTotales.Object,
                mockCancelaciones.Object,
                mockDetallePagos.Object,
                mockTotalesDetallePagos.Object,
                mockDetallePagosGrupales.Object));

        Assert.Equal("consultarVentas", ex.ParamName);
    }

    [Fact]
    public void ReporteCasosDeUsoVentas_ConConsultarTotalesDetallePagosNull_DeberiaLanzarArgumentNullException()
    {
        var mockVentas = new Mock<ConsultarVentasCasoDeUso>(new Mock<IVentaRepositorio>().Object);
        var mockTotales = new Mock<ConsultarTotalesCasoDeUso>(new Mock<ITotalRepositorio>().Object, new Mock<ILoggerPort>().Object);
        var mockCancelaciones = new Mock<ConsultarCancelacionesCasoDeUso>(new Mock<ICancelacionRepositorio>().Object, new Mock<ILoggerPort>().Object);
        var mockDetallePagos = new Mock<ConsultarDetallePagosCasoDeUso>(new Mock<IDetallePagosRepositorio>().Object, new Mock<ILoggerPort>().Object);
        var mockDetallePagosGrupales = new Mock<ConsultarDetallePagosGrupalesCasoDeUso>(new Mock<IDetallePagosRepositorio>().Object, new Mock<ILoggerPort>().Object);

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReporteCasosDeUsoVentas(
                mockVentas.Object,
                mockTotales.Object,
                mockCancelaciones.Object,
                mockDetallePagos.Object,
                null!,
                mockDetallePagosGrupales.Object));

        Assert.Equal("consultarTotalesDetallePagos", ex.ParamName);
    }

    [Fact]
    public void ReporteCasosDeUsoVentas_ConConsultarDetallePagosGrupalesNull_DeberiaLanzarArgumentNullException()
    {
        var mockVentas = new Mock<ConsultarVentasCasoDeUso>(new Mock<IVentaRepositorio>().Object);
        var mockTotales = new Mock<ConsultarTotalesCasoDeUso>(new Mock<ITotalRepositorio>().Object, new Mock<ILoggerPort>().Object);
        var mockCancelaciones = new Mock<ConsultarCancelacionesCasoDeUso>(new Mock<ICancelacionRepositorio>().Object, new Mock<ILoggerPort>().Object);
        var mockDetallePagos = new Mock<ConsultarDetallePagosCasoDeUso>(new Mock<IDetallePagosRepositorio>().Object, new Mock<ILoggerPort>().Object);
        var mockTotalesDetallePagos = new Mock<ConsultarTotalesDetallePagosCasoDeUso>(new Mock<IDetallePagosRepositorio>().Object, new Mock<ILoggerPort>().Object);

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReporteCasosDeUsoVentas(
                mockVentas.Object,
                mockTotales.Object,
                mockCancelaciones.Object,
                mockDetallePagos.Object,
                mockTotalesDetallePagos.Object,
                null!));

        Assert.Equal("consultarDetallePagosGrupales", ex.ParamName);
    }

    [Fact]
    public void ReporteCasosDeUsoMovimientoAgencias_ConConsultarNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReporteCasosDeUsoMovimientoAgencias(null!));

        Assert.Equal("consultar", ex.ParamName);
    }

    [Fact]
    public void ReporteCasosDeUsoSiniestros_ConConsultarSiniestrosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReporteCasosDeUsoSiniestros(null!));

        Assert.Equal("consultarSiniestros", ex.ParamName);
    }

    [Fact]
    public void ReporteCasosDeUsoDigitalizacion_ConConsultarNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReporteCasosDeUsoDigitalizacion(null!));

        Assert.Equal("consultar", ex.ParamName);
    }

    [Fact]
    public void ReporteCasosDeUsoRequerimientos_ConConsultarNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReporteCasosDeUsoRequerimientos(null!));

        Assert.Equal("consultar", ex.ParamName);
    }

    [Fact]
    public void ReporteCasosDeUsoLiquidacionResumen_ConConsultarNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReporteCasosDeUsoLiquidacionResumen(null!));

        Assert.Equal("consultar", ex.ParamName);
    }

    [Fact]
    public void ReporteCasosDeUsoLiquidacionMensualProducto_ConConsultarNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReporteCasosDeUsoLiquidacionMensualProducto(null!));

        Assert.Equal("consultar", ex.ParamName);
    }

    [Fact]
    public void ReporteCasosDeUsoLiquidacionDistribucionPrimas_ConConsultarNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReporteCasosDeUsoLiquidacionDistribucionPrimas(null!));

        Assert.Equal("consultar", ex.ParamName);
    }

    private static ReporteCasosDeUsoVentas CrearMockVentas()
    {
        var mockVentas = new Mock<ConsultarVentasCasoDeUso>(new Mock<IVentaRepositorio>().Object);
        var mockTotales = new Mock<ConsultarTotalesCasoDeUso>(new Mock<ITotalRepositorio>().Object, new Mock<ILoggerPort>().Object);
        var mockCancelaciones = new Mock<ConsultarCancelacionesCasoDeUso>(new Mock<ICancelacionRepositorio>().Object, new Mock<ILoggerPort>().Object);
        var mockDetallePagos = new Mock<ConsultarDetallePagosCasoDeUso>(new Mock<IDetallePagosRepositorio>().Object, new Mock<ILoggerPort>().Object);
        var mockTotalesDetallePagos = new Mock<ConsultarTotalesDetallePagosCasoDeUso>(new Mock<IDetallePagosRepositorio>().Object, new Mock<ILoggerPort>().Object);
        var mockDetallePagosGrupales = new Mock<ConsultarDetallePagosGrupalesCasoDeUso>(new Mock<IDetallePagosRepositorio>().Object, new Mock<ILoggerPort>().Object);
        return new ReporteCasosDeUsoVentas(mockVentas.Object, mockTotales.Object, mockCancelaciones.Object, mockDetallePagos.Object, mockTotalesDetallePagos.Object, mockDetallePagosGrupales.Object);
    }

    private static ReporteCasosDeUsoDesempeno CrearMockDesempeno()
    {
        var mockObtenerFiltros = new Mock<ObtenerFiltrosVentasDesempenoCasoDeUso>(new Mock<IVentasDesempenoRepositorio>().Object, new Mock<ILoggerPort>().Object);
        var mockConsultar = new Mock<ConsultarVentasDesempenoCasoDeUso>(
            new Mock<IVentasDesempenoRepositorio>().Object,
            new Mock<ILogger<ConsultarVentasDesempenoCasoDeUso>>().Object);
        return new ReporteCasosDeUsoDesempeno(mockObtenerFiltros.Object, mockConsultar.Object);
    }

    private static ReporteCasosDeUsoCuotasCobradas CrearMockCuotasCobradas()
    {
        var mockObtenerFiltros = new Mock<ObtenerFiltrosCuotasCobradasCasoDeUso>(new Mock<ICuotasCobradasRepositorio>().Object, new Mock<ILoggerPort>().Object);
        var mockConsultar = new Mock<ConsultarCuotasCobradasCasoDeUso>(new Mock<ICuotasCobradasRepositorio>().Object, new Mock<ILoggerPort>().Object);
        return new ReporteCasosDeUsoCuotasCobradas(mockObtenerFiltros.Object, mockConsultar.Object);
    }

    private static ReporteCasosDeUsoAlertas CrearMockAlertas()
    {
        var mockObtenerFiltros = new Mock<ObtenerFiltrosAlertasCasoDeUso>(
            new Mock<IAlertasRepositorio>().Object,
            new Mock<ILogger<ObtenerFiltrosAlertasCasoDeUso>>().Object);
        var mockReventas = new Mock<ConsultarAlertasReventasCasoDeUso>(
            new Mock<IAlertasRepositorio>().Object,
            new Mock<ILogger<ConsultarAlertasReventasCasoDeUso>>().Object);
        var mockCuota01 = new Mock<ConsultarAlertasCancelacionesCuota01CasoDeUso>(
            new Mock<IAlertasRepositorio>().Object,
            new Mock<ILogger<ConsultarAlertasCancelacionesCuota01CasoDeUso>>().Object);
        var mockVendedor = new Mock<ConsultarAlertasCancelacionesVendedorCasoDeUso>(
            new Mock<IAlertasRepositorio>().Object,
            new Mock<ILogger<ConsultarAlertasCancelacionesVendedorCasoDeUso>>().Object);
        var mockDevoluciones = new Mock<ConsultarAlertasDevolucionesCasoDeUso>(
            new Mock<IAlertasRepositorio>().Object,
            new Mock<ILogger<ConsultarAlertasDevolucionesCasoDeUso>>().Object);
        return new ReporteCasosDeUsoAlertas(
            mockObtenerFiltros.Object,
            mockReventas.Object,
            mockCuota01.Object,
            mockVendedor.Object,
            mockDevoluciones.Object);
    }

    private static ReporteCasosDeUsoMovimientoAgencias CrearMockMovimientoAgencias()
    {
        var mockConsultar = new Mock<ConsultarMovimientoAgenciasCasoDeUso>(
            new Mock<IMovimientoAgenciasRepositorio>().Object,
            new Mock<Microsoft.Extensions.Logging.ILogger<ConsultarMovimientoAgenciasCasoDeUso>>().Object);
        return new ReporteCasosDeUsoMovimientoAgencias(mockConsultar.Object);
    }

    private static ReporteCasosDeUsoSiniestros CrearMockSiniestros()
    {
        var mockConsultar = new Mock<ConsultarSiniestrosCasoDeUso>(
            new Mock<ISiniestrosRepositorio>().Object,
            new Mock<ILogger<ConsultarSiniestrosCasoDeUso>>().Object);
        return new ReporteCasosDeUsoSiniestros(mockConsultar.Object);
    }

    private static ReporteCasosDeUsoDigitalizacion CrearMockDigitalizacion()
    {
        var mockRepositorio = new Mock<IDigitalizacionRepositorio>();
        var mockLogger = new Mock<ILoggerPort>();
        var casoDeUso = new ConsultarDigitalizacionCasoDeUso(mockRepositorio.Object, mockLogger.Object);
        return new ReporteCasosDeUsoDigitalizacion(casoDeUso);
    }

    private static ReporteCasosDeUsoRequerimientos CrearMockRequerimientos()
    {
        var mockConsultar = new Mock<ConsultarRequerimientosCasoDeUso>(new Mock<IRequerimientosRepositorio>().Object);
        return new ReporteCasosDeUsoRequerimientos(mockConsultar.Object);
    }

    private static ReporteCasosDeUsoLiquidacionResumen CrearMockLiquidacionResumen()
    {
        var mockConsultar = new Mock<ConsultarLiquidacionResumenCasoDeUso>(
            new Mock<ILiquidacionResumenRepositorio>().Object,
            new Mock<ILoggerPort>().Object);
        return new ReporteCasosDeUsoLiquidacionResumen(mockConsultar.Object);
    }

    private static ReporteCasosDeUsoLiquidacionMensualProducto CrearMockLiquidacionMensualProducto()
    {
        var mockConsultar = new Mock<ConsultarLiquidacionMensualProductoCasoDeUso>(
            new Mock<ILiquidacionMensualProductoRepositorio>().Object,
            new Mock<ILoggerPort>().Object);
        return new ReporteCasosDeUsoLiquidacionMensualProducto(mockConsultar.Object);
    }

    private static ReporteCasosDeUsoLiquidacionDistribucionPrimas CrearMockLiquidacionDistribucionPrimas()
    {
        var mockConsultar = new Mock<ConsultarLiquidacionDistribucionPrimasCasoDeUso>(
            new Mock<ILiquidacionDistribucionPrimasRepositorio>().Object,
            new Mock<ILoggerPort>().Object);
        return new ReporteCasosDeUsoLiquidacionDistribucionPrimas(mockConsultar.Object);
    }

    private static ReporteCasosDeUsoLiquidacionTotalesCabecera CrearMockLiquidacionTotalesCabecera()
    {
        var mockConsultar = new Mock<ConsultarLiquidacionTotalesCabeceraCasoDeUso>(
            new Mock<ILiquidacionTotalesCabeceraRepositorio>().Object,
            new Mock<ILoggerPort>().Object);
        return new ReporteCasosDeUsoLiquidacionTotalesCabecera(mockConsultar.Object);
    }

    private static ReporteCasosDeUsoFacturacion CrearMockFacturacion(
        ReporteCasosDeUsoLiquidacionTotalesCabecera? liquidacionTotalesCabecera = null)
    {
        var ltc = liquidacionTotalesCabecera ?? CrearMockLiquidacionTotalesCabecera();
        var mockPrimer = new Mock<ConsultarLiquidacionPagosMensualesPrimerPagoDesgloseCasoDeUso>(
            new Mock<ILiquidacionPagosMensualesPrimerPagoDesgloseRepositorio>().Object,
            new Mock<ILoggerPort>().Object);
        var pagosMensualesPrimerPagoDesglose = new ReporteCasosDeUsoPagosMensualesPrimerPagoDesglose(mockPrimer.Object);
        var mockSegundo = new Mock<ConsultarLiquidacionPagosMensualesSegundoPagoDesgloseCasoDeUso>(
            new Mock<ILiquidacionPagosMensualesSegundoPagoDesgloseRepositorio>().Object,
            new Mock<ILoggerPort>().Object);
        var pagosMensualesSegundoPagoDesglose = new ReporteCasosDeUsoPagosMensualesSegundoPagoDesglose(mockSegundo.Object);
        var mockCobros = new Mock<ConsultarLiquidacionCobrosNoRealizadosDesgloceCasoDeUso>(
            new Mock<ILiquidacionCobrosNoRealizadosDesgloceRepositorio>().Object,
            new Mock<ILoggerPort>().Object);
        var cobrosNoRealizadosDesgloce = new ReporteCasosDeUsoCobrosNoRealizadosDesgloce(mockCobros.Object);
        var mockCabeceraSubDetalle = new Mock<ConsultarLiquidacionCabeceraSubDetalleDiarioCasoDeUso>(
            new Mock<ILiquidacionCabeceraSubDetalleDiarioRepositorio>().Object,
            new Mock<ILoggerPort>().Object);
        var cabeceraSubDetalleDiario = new ReporteCasosDeUsoLiquidacionCabeceraSubDetalleDiario(mockCabeceraSubDetalle.Object);
        var mockTarifaComp = new Mock<ConsultarTarifaPlanProductoComponentesPrimasCasoDeUso>(
            new Mock<ITarifaPlanProductoComponentesPrimasRepositorio>().Object,
            new Mock<ILoggerPort>().Object);
        var tarifaPlanProductoComponentesPrimas = new ReporteCasosDeUsoTarifaPlanProductoComponentesPrimas(mockTarifaComp.Object);
        var mockLiquidacionTotalesPrima = new Mock<ConsultarLiquidacionTotalesPrimaCasoDeUso>(
            new Mock<ILiquidacionTotalesPrimaRepositorio>().Object,
            new Mock<ILoggerPort>().Object);
        var liquidacionTotalesPrima = new ReporteCasosDeUsoLiquidacionTotalesPrima(mockLiquidacionTotalesPrima.Object);
        return new ReporteCasosDeUsoFacturacion(
            ltc,
            pagosMensualesPrimerPagoDesglose,
            pagosMensualesSegundoPagoDesglose,
            cobrosNoRealizadosDesgloce,
            cabeceraSubDetalleDiario,
            tarifaPlanProductoComponentesPrimas,
            liquidacionTotalesPrima);
    }
}
