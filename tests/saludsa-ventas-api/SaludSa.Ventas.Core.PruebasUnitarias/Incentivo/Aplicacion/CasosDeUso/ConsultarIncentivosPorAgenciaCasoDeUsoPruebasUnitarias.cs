using Moq;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.CadenaResponsabilidad;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Repositorios;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarIncentivosPorAgenciaCasoDeUso"/>.
/// </summary>
public class ConsultarIncentivosPorAgenciaCasoDeUsoPruebasUnitarias
{
    private const string MensajeSponsorRequerido =
        "Debe indicar el sponsor: idTenant (GUID o IdAffinity numérico), idAffinity o idCompania/companiaId (GUID).";
    private const string MensajePeriodoRequerido = "El periodo es requerido.";
    private const string MensajeFechasRequeridas = "Las fechas de inicio y fin del rango son requeridas.";
    private const string MensajeFechaInicioMayorQueFin = "La fecha de inicio no puede ser posterior a la fecha de fin.";
    private const string MensajeNingunFlujoClienteAplica =
        "Ningún manejador de flujo por cliente pudo procesar la solicitud de incentivos por agencia.";

    private static IVentasPeriodoServicio CrearVentasPeriodoServicioFalso() => Mock.Of<IVentasPeriodoServicio>();

    private static IIncentivosPorAgenciaVentasPrimeraCuotaCubPrecargaServicio CrearPrecargaServicioFalso()
    {
        var mock = new Mock<IIncentivosPorAgenciaVentasPrimeraCuotaCubPrecargaServicio>();
        mock.Setup(p => p.PrecargarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        return mock.Object;
    }

    private static ConsultarIncentivosPorAgenciaSolicitudDto CrearSolicitudBaseValida()
    {
        return new ConsultarIncentivosPorAgenciaSolicitudDto
        {
            IdTenant = Guid.NewGuid().ToString(),
            IdAffinity = "9",
            Periodo = "Mensual",
            Region = new List<string> { "Región1" },
            FechaInicio = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Unspecified),
            FechaFin = new DateTime(2025, 1, 31, 0, 0, 0, DateTimeKind.Unspecified)
        };
    }

    [Fact]
    public void Constructor_ConManejadoresNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIncentivosPorAgenciaCasoDeUso(
                null!,
                CrearVentasPeriodoServicioFalso(),
                CrearPrecargaServicioFalso(),
                Mock.Of<IParametrizacionIncentivoRepositorio>(),
                Mock.Of<IServicioUsuarios>(),
                Mock.Of<IPresupuestoRepositorio>(),
                Mock.Of<IObtenerNombrePerfilPorId>(), Mock.Of<IZonificacionVentaRepositorio>()));

        Assert.Equal("manejadoresFlujoCliente", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConVentasPeriodoServicioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIncentivosPorAgenciaCasoDeUso(
                Array.Empty<IIncentivosPorAgenciaFlujoClienteManejador>(),
                null!,
                CrearPrecargaServicioFalso(),
                Mock.Of<IParametrizacionIncentivoRepositorio>(),
                Mock.Of<IServicioUsuarios>(),
                Mock.Of<IPresupuestoRepositorio>(),
                Mock.Of<IObtenerNombrePerfilPorId>(), Mock.Of<IZonificacionVentaRepositorio>()));

        Assert.Equal("ventasPeriodoServicio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConPrecargaVentasPrimeraCuotaCubNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIncentivosPorAgenciaCasoDeUso(
                Array.Empty<IIncentivosPorAgenciaFlujoClienteManejador>(),
                CrearVentasPeriodoServicioFalso(),
                null!,
                Mock.Of<IParametrizacionIncentivoRepositorio>(),
                Mock.Of<IServicioUsuarios>(),
                Mock.Of<IPresupuestoRepositorio>(),
                Mock.Of<IObtenerNombrePerfilPorId>(), Mock.Of<IZonificacionVentaRepositorio>()));

        Assert.Equal("precargaVentasPrimeraCuotaCub", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrizacionIncentivoRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIncentivosPorAgenciaCasoDeUso(
                Array.Empty<IIncentivosPorAgenciaFlujoClienteManejador>(),
                CrearVentasPeriodoServicioFalso(),
                CrearPrecargaServicioFalso(),
                null!,
                Mock.Of<IServicioUsuarios>(),
                Mock.Of<IPresupuestoRepositorio>(),
                Mock.Of<IObtenerNombrePerfilPorId>(), Mock.Of<IZonificacionVentaRepositorio>()));

        Assert.Equal("parametrizacionIncentivoRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioUsuariosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIncentivosPorAgenciaCasoDeUso(
                Array.Empty<IIncentivosPorAgenciaFlujoClienteManejador>(),
                CrearVentasPeriodoServicioFalso(),
                CrearPrecargaServicioFalso(),
                Mock.Of<IParametrizacionIncentivoRepositorio>(),
                null!,
                Mock.Of<IPresupuestoRepositorio>(),
                Mock.Of<IObtenerNombrePerfilPorId>(), Mock.Of<IZonificacionVentaRepositorio>()));

        Assert.Equal("servicioUsuarios", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConPresupuestoRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIncentivosPorAgenciaCasoDeUso(
                Array.Empty<IIncentivosPorAgenciaFlujoClienteManejador>(),
                CrearVentasPeriodoServicioFalso(),
                CrearPrecargaServicioFalso(),
                Mock.Of<IParametrizacionIncentivoRepositorio>(),
                Mock.Of<IServicioUsuarios>(),
                null!,
                Mock.Of<IObtenerNombrePerfilPorId>(), Mock.Of<IZonificacionVentaRepositorio>()));

        Assert.Equal("presupuestoRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConObtenerNombrePerfilPorIdNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIncentivosPorAgenciaCasoDeUso(
                Array.Empty<IIncentivosPorAgenciaFlujoClienteManejador>(),
                CrearVentasPeriodoServicioFalso(),
                CrearPrecargaServicioFalso(),
                Mock.Of<IParametrizacionIncentivoRepositorio>(),
                Mock.Of<IServicioUsuarios>(),
                Mock.Of<IPresupuestoRepositorio>(),
                null!,
                Mock.Of<IZonificacionVentaRepositorio>()));

        Assert.Equal("obtenerNombrePerfilPorId", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConZonificacionVentaRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIncentivosPorAgenciaCasoDeUso(
                Array.Empty<IIncentivosPorAgenciaFlujoClienteManejador>(),
                CrearVentasPeriodoServicioFalso(),
                CrearPrecargaServicioFalso(),
                Mock.Of<IParametrizacionIncentivoRepositorio>(),
                Mock.Of<IServicioUsuarios>(),
                Mock.Of<IPresupuestoRepositorio>(),
                Mock.Of<IObtenerNombrePerfilPorId>(),
                null!));

        Assert.Equal("zonificacionVentaRepositorio", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConSolicitudNull_DeberiaLanzarArgumentNullException()
    {
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            Array.Empty<IIncentivosPorAgenciaFlujoClienteManejador>(),
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IObtenerNombrePerfilPorId>(), Mock.Of<IZonificacionVentaRepositorio>());

        await Assert.ThrowsAsync<ArgumentNullException>(() => sut.EjecutarAsync(null!));
    }

    [Fact]
    public async Task EjecutarAsync_SinIdentificadorSponsor_DeberiaLanzarInvalidOperationException()
    {
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            Array.Empty<IIncentivosPorAgenciaFlujoClienteManejador>(),
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IObtenerNombrePerfilPorId>(), Mock.Of<IZonificacionVentaRepositorio>());
        var solicitud = CrearSolicitudBaseValida();
        solicitud.IdTenant = string.Empty;
        solicitud.IdAffinity = null;
        solicitud.IdCompania = null;
        solicitud.CompaniaId = string.Empty;

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.EjecutarAsync(solicitud));

        Assert.Equal(MensajeSponsorRequerido, ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdAffinityNumerico_DeberiaNoFallarPorSponsor()
    {
        var mock = CrearManejadorFlujoQueProcesa(0);
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            new[] { mock.Object },
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IObtenerNombrePerfilPorId>(), Mock.Of<IZonificacionVentaRepositorio>());
        var solicitud = CrearSolicitudBaseValida();
        solicitud.IdTenant = string.Empty;
        solicitud.IdAffinity = "42";

        await sut.EjecutarAsync(solicitud);

        mock.Verify(
            m => m.IntentarManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoUnFlujoProcesa_DeberiaInvocarPrecargaVentasPrimeraCuotaCubUnaVez()
    {
        var mockPrecarga = new Mock<IIncentivosPorAgenciaVentasPrimeraCuotaCubPrecargaServicio>();
        mockPrecarga
            .Setup(p => p.PrecargarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var mockFlujo = CrearManejadorFlujoQueProcesa(0);
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            new[] { mockFlujo.Object },
            CrearVentasPeriodoServicioFalso(),
            mockPrecarga.Object,
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IObtenerNombrePerfilPorId>(), Mock.Of<IZonificacionVentaRepositorio>());

        await sut.EjecutarAsync(CrearSolicitudBaseValida());

        mockPrecarga.Verify(
            p => p.PrecargarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdCompaniaGuid_DeberiaNoFallarPorSponsor()
    {
        var mock = CrearManejadorFlujoQueProcesa(0);
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            new[] { mock.Object },
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IObtenerNombrePerfilPorId>(), Mock.Of<IZonificacionVentaRepositorio>());
        var solicitud = CrearSolicitudBaseValida();
        solicitud.IdTenant = string.Empty;
        solicitud.IdCompania = Guid.NewGuid().ToString();

        await sut.EjecutarAsync(solicitud);

        mock.Verify(
            m => m.IntentarManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdTenantAffinityNumerico_DeberiaNoFallarPorSponsor()
    {
        var mock = CrearManejadorFlujoQueProcesa(0);
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            new[] { mock.Object },
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IObtenerNombrePerfilPorId>(), Mock.Of<IZonificacionVentaRepositorio>());
        var solicitud = CrearSolicitudBaseValida();
        solicitud.IdTenant = "  99  ";
        solicitud.IdAffinity = null;

        await sut.EjecutarAsync(solicitud);

        mock.Verify(
            m => m.IntentarManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_SinPeriodoNiTipoPeriodo_DeberiaLanzarInvalidOperationException()
    {
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            Array.Empty<IIncentivosPorAgenciaFlujoClienteManejador>(),
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IObtenerNombrePerfilPorId>(), Mock.Of<IZonificacionVentaRepositorio>());
        var solicitud = CrearSolicitudBaseValida();
        solicitud.Periodo = string.Empty;
        solicitud.TipoPeriodo = null;

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.EjecutarAsync(solicitud));

        Assert.Equal(MensajePeriodoRequerido, ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_SoloTipoPeriodoInformado_DeberiaPasarValidacionPeriodo()
    {
        var mock = CrearManejadorFlujoQueProcesa(0);
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            new[] { mock.Object },
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IObtenerNombrePerfilPorId>(), Mock.Of<IZonificacionVentaRepositorio>());
        var solicitud = CrearSolicitudBaseValida();
        solicitud.Periodo = string.Empty;
        solicitud.TipoPeriodo = "MENSUAL";

        await sut.EjecutarAsync(solicitud);

        mock.Verify(
            m => m.IntentarManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_SinFiltroGeografico_DeberiaContinuarValidacionYLanzarSinFlujo()
    {
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            Array.Empty<IIncentivosPorAgenciaFlujoClienteManejador>(),
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IObtenerNombrePerfilPorId>(), Mock.Of<IZonificacionVentaRepositorio>());
        var solicitud = CrearSolicitudBaseValida();
        solicitud.Region = null;
        solicitud.Zona = null;
        solicitud.Agencia = null;
        solicitud.IdLugar = null;

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.EjecutarAsync(solicitud));

        Assert.Equal(MensajeNingunFlujoClienteAplica, ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdLugarGuidValido_DeberiaPasarValidacionGeografica()
    {
        var mock = CrearManejadorFlujoQueProcesa(0);
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            new[] { mock.Object },
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IObtenerNombrePerfilPorId>(), Mock.Of<IZonificacionVentaRepositorio>());
        var solicitud = CrearSolicitudBaseValida();
        solicitud.Region = null;
        solicitud.IdLugar = new List<string> { Guid.NewGuid().ToString() };

        await sut.EjecutarAsync(solicitud);

        mock.Verify(
            m => m.IntentarManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_SinFechas_DeberiaLanzarInvalidOperationException()
    {
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            Array.Empty<IIncentivosPorAgenciaFlujoClienteManejador>(),
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IObtenerNombrePerfilPorId>(), Mock.Of<IZonificacionVentaRepositorio>());
        var solicitud = CrearSolicitudBaseValida();
        solicitud.FechaInicio = null;
        solicitud.FechaFin = new DateTime(2025, 1, 31);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.EjecutarAsync(solicitud));

        Assert.Equal(MensajeFechasRequeridas, ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoFechaInicioPosteriorAFechaFin_DeberiaLanzarInvalidOperationException()
    {
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            Array.Empty<IIncentivosPorAgenciaFlujoClienteManejador>(),
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IObtenerNombrePerfilPorId>(), Mock.Of<IZonificacionVentaRepositorio>());
        var solicitud = CrearSolicitudBaseValida();
        solicitud.TipoPeriodo = null;
        solicitud.Periodo = "Trimestral";
        solicitud.FechaInicio = new DateTime(2025, 2, 1);
        solicitud.FechaFin = new DateTime(2025, 1, 1);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.EjecutarAsync(solicitud));

        Assert.Equal(MensajeFechaInicioMayorQueFin, ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoPeriodoMensual_DeberiaAjustarRangoAlMesCalendarioDeFechaFin()
    {
        var mock = CrearManejadorFlujoQueProcesa(0);
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            new[] { mock.Object },
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IObtenerNombrePerfilPorId>(), Mock.Of<IZonificacionVentaRepositorio>());
        var solicitud = CrearSolicitudBaseValida();
        solicitud.Periodo = "mensual";
        solicitud.FechaFin = new DateTime(2025, 3, 15, 12, 0, 0, DateTimeKind.Utc);
        solicitud.FechaInicio = new DateTime(2025, 2, 1, 0, 0, 0, DateTimeKind.Utc);

        ConsultaIncentivosPorAgenciaContextoConstruccion? contextoCapturado = null;
        mock.Setup(m => m.IntentarManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()))
            .Callback<ConsultaIncentivosPorAgenciaContextoConstruccion, CancellationToken>((c, _) => contextoCapturado = c)
            .ReturnsAsync(true);

        await sut.EjecutarAsync(solicitud);

        Assert.NotNull(contextoCapturado);
        Assert.Equal(new DateTime(2025, 3, 1, 0, 0, 0, DateTimeKind.Utc), contextoCapturado!.Solicitud.FechaInicio);
        Assert.Equal(new DateTime(2025, 3, 31, 0, 0, 0, DateTimeKind.Utc), contextoCapturado.Solicitud.FechaFin);
    }

    [Fact]
    public async Task EjecutarAsync_DeberiaInvocarManejadoresFlujoEnOrdenAscendenteHastaQueUnoProcese()
    {
        var secuencia = new List<int>();
        var mockPrimero = new Mock<IIncentivosPorAgenciaFlujoClienteManejador>();
        mockPrimero.Setup(m => m.Orden).Returns(5);
        mockPrimero.Setup(m => m.IntentarManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()))
            .Callback(() => secuencia.Add(5))
            .ReturnsAsync(false);

        var mockSegundo = new Mock<IIncentivosPorAgenciaFlujoClienteManejador>();
        mockSegundo.Setup(m => m.Orden).Returns(100);
        mockSegundo.Setup(m => m.IntentarManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()))
            .Callback(() => secuencia.Add(100))
            .ReturnsAsync(true);

        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            new[] { mockSegundo.Object, mockPrimero.Object },
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IObtenerNombrePerfilPorId>(), Mock.Of<IZonificacionVentaRepositorio>());

        await sut.EjecutarAsync(CrearSolicitudBaseValida());

        Assert.Equal(new[] { 5, 100 }, secuencia);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoNingunFlujoProcesa_DeberiaLanzarInvalidOperationException()
    {
        var mock = new Mock<IIncentivosPorAgenciaFlujoClienteManejador>();
        mock.Setup(m => m.Orden).Returns(1);
        mock.Setup(m => m.IntentarManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            new[] { mock.Object },
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IObtenerNombrePerfilPorId>(), Mock.Of<IZonificacionVentaRepositorio>());
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.EjecutarAsync(CrearSolicitudBaseValida()));

        Assert.Equal(MensajeNingunFlujoClienteAplica, ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacion_DeberiaRetornarTodasLasFilas()
    {
        var mock = CrearManejadorFlujoQueProcesa(0);
        mock.Setup(m => m.IntentarManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()))
            .Callback<ConsultaIncentivosPorAgenciaContextoConstruccion, CancellationToken>((ctx, _) =>
            {
                ctx.Filas.Add(new FilaTablaIncentivosPorAgenciaDto { Mes = "A" });
                ctx.Filas.Add(new FilaTablaIncentivosPorAgenciaDto { Mes = "B" });
            })
            .ReturnsAsync(true);

        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            new[] { mock.Object },
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IObtenerNombrePerfilPorId>(), Mock.Of<IZonificacionVentaRepositorio>());
        var respuesta = await sut.EjecutarAsync(CrearSolicitudBaseValida());

        Assert.Null(respuesta.Paginado);
        Assert.Equal(2, respuesta.Filas.Count);
        Assert.Empty(respuesta.VentasPrimeraCuotaCubPorPeriodo);
        Assert.Empty(respuesta.DistribucionPrimeraCuotaCubPorZona);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarSliceYMetadatos()
    {
        var mock = CrearManejadorFlujoQueProcesa(0);
        mock.Setup(m => m.IntentarManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()))
            .Callback<ConsultaIncentivosPorAgenciaContextoConstruccion, CancellationToken>((ctx, _) =>
            {
                for (var i = 1; i <= 5; i++)
                {
                    ctx.Filas.Add(new FilaTablaIncentivosPorAgenciaDto { Mes = $"M{i}" });
                }
            })
            .ReturnsAsync(true);

        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            new[] { mock.Object },
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IObtenerNombrePerfilPorId>(), Mock.Of<IZonificacionVentaRepositorio>());
        var solicitud = CrearSolicitudBaseValida();
        solicitud.Pagina = 2;
        solicitud.TamanoPagina = 2;

        var respuesta = await sut.EjecutarAsync(solicitud);

        Assert.NotNull(respuesta.Paginado);
        Assert.Equal(5, respuesta.Paginado.TotalRegistros);
        Assert.Equal(2, respuesta.Paginado.PaginaActual);
        Assert.Equal(2, respuesta.Paginado.TamanoPagina);
        Assert.Equal(2, respuesta.Filas.Count);
        Assert.Equal("M3", respuesta.Filas[0].Mes);
        Assert.Equal("M4", respuesta.Filas[1].Mes);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginaCero_DeberiaTratarComoPrimeraPagina()
    {
        var mock = CrearManejadorFlujoQueProcesa(0);
        mock.Setup(m => m.IntentarManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()))
            .Callback<ConsultaIncentivosPorAgenciaContextoConstruccion, CancellationToken>((ctx, _) =>
            {
                ctx.Filas.Add(new FilaTablaIncentivosPorAgenciaDto { Mes = "P1" });
                ctx.Filas.Add(new FilaTablaIncentivosPorAgenciaDto { Mes = "P2" });
            })
            .ReturnsAsync(true);

        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            new[] { mock.Object },
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IObtenerNombrePerfilPorId>(), Mock.Of<IZonificacionVentaRepositorio>());
        var solicitud = CrearSolicitudBaseValida();
        solicitud.Pagina = 0;
        solicitud.TamanoPagina = 1;

        var respuesta = await sut.EjecutarAsync(solicitud);

        Assert.NotNull(respuesta.Paginado);
        Assert.Equal(0, respuesta.Paginado.PaginaActual);
        Assert.Single(respuesta.Filas);
        Assert.Equal("P1", respuesta.Filas[0].Mes);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoCanceladoAntesDelBucle_DeberiaLanzarOperationCanceledException()
    {
        var mock = CrearManejadorFlujoQueProcesa(0);
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            new[] { mock.Object },
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IObtenerNombrePerfilPorId>(), Mock.Of<IZonificacionVentaRepositorio>());
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            sut.EjecutarAsync(CrearSolicitudBaseValida(), cts.Token));

        mock.Verify(
            m => m.IntentarManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static Mock<IIncentivosPorAgenciaFlujoClienteManejador> CrearManejadorFlujoQueProcesa(int orden)
    {
        var mock = new Mock<IIncentivosPorAgenciaFlujoClienteManejador>();
        mock.Setup(m => m.Orden).Returns(orden);
        mock.Setup(m => m.IntentarManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        return mock;
    }
}
