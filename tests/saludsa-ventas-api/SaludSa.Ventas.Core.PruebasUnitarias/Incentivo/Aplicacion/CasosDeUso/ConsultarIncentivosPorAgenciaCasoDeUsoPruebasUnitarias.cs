using Moq;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.CadenaResponsabilidad;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarIncentivosPorAgenciaCasoDeUso"/>.
/// </summary>
public class ConsultarIncentivosPorAgenciaCasoDeUsoPruebasUnitarias
{
    private const string MensajeSponsorRequerido =
        "Debe indicar el sponsor: idCompania o companiaId (GUID de Ventas), y/o idTenant (GUID de compañía negocio; opcionalmente IdAffinity numérico como texto en idTenant). Otras APIs pueden enviar además idAffinity numérico en su propio campo.";
    private const string MensajePeriodoRequerido = "El periodo es requerido.";
    private const string MensajeFechasRequeridas = "Las fechas de inicio y fin del rango son requeridas.";
    private const string MensajeFechaInicioMayorQueFin = "La fecha de inicio no puede ser posterior a la fecha de fin.";
    private const string MensajeSinManejadoresTabla =
        "No hay manejadores de tabla registrados para construir incentivos por agencia.";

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
                Mock.Of<IIncentivosPorAgenciaZonificacionNombrePerfilPuerto>(),
                Mock.Of<Microsoft.Extensions.Logging.ILogger<ConsultarIncentivosPorAgenciaCasoDeUso>>())); 

        Assert.Equal("manejadoresTabla", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConVentasPeriodoServicioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIncentivosPorAgenciaCasoDeUso(
                Array.Empty<IIncentivosPorAgenciaTablaManejador>(),
                null!,
                CrearPrecargaServicioFalso(),
                Mock.Of<IParametrizacionIncentivoRepositorio>(),
                Mock.Of<IServicioUsuarios>(),
                Mock.Of<IPresupuestoRepositorio>(),
                Mock.Of<IIncentivosPorAgenciaZonificacionNombrePerfilPuerto>(),
                Mock.Of<Microsoft.Extensions.Logging.ILogger<ConsultarIncentivosPorAgenciaCasoDeUso>>())); 

        Assert.Equal("ventasPeriodoServicio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConPrecargaVentasPrimeraCuotaCubNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIncentivosPorAgenciaCasoDeUso(
                Array.Empty<IIncentivosPorAgenciaTablaManejador>(),
                CrearVentasPeriodoServicioFalso(),
                null!,
                Mock.Of<IParametrizacionIncentivoRepositorio>(),
                Mock.Of<IServicioUsuarios>(),
                Mock.Of<IPresupuestoRepositorio>(),
                Mock.Of<IIncentivosPorAgenciaZonificacionNombrePerfilPuerto>(),
                Mock.Of<Microsoft.Extensions.Logging.ILogger<ConsultarIncentivosPorAgenciaCasoDeUso>>())); 

        Assert.Equal("precargaVentasPrimeraCuotaCub", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrizacionIncentivoRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIncentivosPorAgenciaCasoDeUso(
                Array.Empty<IIncentivosPorAgenciaTablaManejador>(),
                CrearVentasPeriodoServicioFalso(),
                CrearPrecargaServicioFalso(),
                null!,
                Mock.Of<IServicioUsuarios>(),
                Mock.Of<IPresupuestoRepositorio>(),
                Mock.Of<IIncentivosPorAgenciaZonificacionNombrePerfilPuerto>(),
                Mock.Of<Microsoft.Extensions.Logging.ILogger<ConsultarIncentivosPorAgenciaCasoDeUso>>())); 

        Assert.Equal("parametrizacionIncentivoRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioUsuariosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIncentivosPorAgenciaCasoDeUso(
                Array.Empty<IIncentivosPorAgenciaTablaManejador>(),
                CrearVentasPeriodoServicioFalso(),
                CrearPrecargaServicioFalso(),
                Mock.Of<IParametrizacionIncentivoRepositorio>(),
                null!,
                Mock.Of<IPresupuestoRepositorio>(),
                Mock.Of<IIncentivosPorAgenciaZonificacionNombrePerfilPuerto>(),
                Mock.Of<Microsoft.Extensions.Logging.ILogger<ConsultarIncentivosPorAgenciaCasoDeUso>>())); 

        Assert.Equal("servicioUsuarios", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConPresupuestoRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIncentivosPorAgenciaCasoDeUso(
                Array.Empty<IIncentivosPorAgenciaTablaManejador>(),
                CrearVentasPeriodoServicioFalso(),
                CrearPrecargaServicioFalso(),
                Mock.Of<IParametrizacionIncentivoRepositorio>(),
                Mock.Of<IServicioUsuarios>(),
                null!,
                Mock.Of<IIncentivosPorAgenciaZonificacionNombrePerfilPuerto>(),
                Mock.Of<Microsoft.Extensions.Logging.ILogger<ConsultarIncentivosPorAgenciaCasoDeUso>>())); 

        Assert.Equal("presupuestoRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConZonificacionNombrePerfilPuertoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIncentivosPorAgenciaCasoDeUso(
                Array.Empty<IIncentivosPorAgenciaTablaManejador>(),
                CrearVentasPeriodoServicioFalso(),
                CrearPrecargaServicioFalso(),
                Mock.Of<IParametrizacionIncentivoRepositorio>(),
                Mock.Of<IServicioUsuarios>(),
                Mock.Of<IPresupuestoRepositorio>(),
                null!,
                Mock.Of<Microsoft.Extensions.Logging.ILogger<ConsultarIncentivosPorAgenciaCasoDeUso>>()));

        Assert.Equal("zonificacionNombrePerfilPuerto", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConSolicitudNull_DeberiaLanzarArgumentNullException()
    {
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            Array.Empty<IIncentivosPorAgenciaTablaManejador>(),
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IIncentivosPorAgenciaZonificacionNombrePerfilPuerto>(),
            Mock.Of<Microsoft.Extensions.Logging.ILogger<ConsultarIncentivosPorAgenciaCasoDeUso>>());

        await Assert.ThrowsAsync<ArgumentNullException>(() => sut.EjecutarAsync(null!));
    }

    [Fact]
    public async Task EjecutarAsync_SinIdentificadorSponsor_DeberiaLanzarInvalidOperationException()
    {
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            Array.Empty<IIncentivosPorAgenciaTablaManejador>(),
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IIncentivosPorAgenciaZonificacionNombrePerfilPuerto>(),
            Mock.Of<Microsoft.Extensions.Logging.ILogger<ConsultarIncentivosPorAgenciaCasoDeUso>>());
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
        var mock = CrearManejadorTabla(0);
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            new[] { mock.Object },
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IIncentivosPorAgenciaZonificacionNombrePerfilPuerto>(),
            Mock.Of<Microsoft.Extensions.Logging.ILogger<ConsultarIncentivosPorAgenciaCasoDeUso>>());
        var solicitud = CrearSolicitudBaseValida();
        solicitud.IdTenant = string.Empty;
        solicitud.IdAffinity = "42";

        await sut.EjecutarAsync(solicitud);

        mock.Verify(
            m => m.ManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoHayManejadorTabla_DeberiaInvocarPrecargaVentasPrimeraCuotaCubUnaVez()
    {
        var mockPrecarga = new Mock<IIncentivosPorAgenciaVentasPrimeraCuotaCubPrecargaServicio>();
        mockPrecarga
            .Setup(p => p.PrecargarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var mockTabla = CrearManejadorTabla(0);
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            new[] { mockTabla.Object },
            CrearVentasPeriodoServicioFalso(),
            mockPrecarga.Object,
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IIncentivosPorAgenciaZonificacionNombrePerfilPuerto>(),
            Mock.Of<Microsoft.Extensions.Logging.ILogger<ConsultarIncentivosPorAgenciaCasoDeUso>>());

        await sut.EjecutarAsync(CrearSolicitudBaseValida());

        mockPrecarga.Verify(
            p => p.PrecargarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdCompaniaGuid_DeberiaNoFallarPorSponsor()
    {
        var mock = CrearManejadorTabla(0);
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            new[] { mock.Object },
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IIncentivosPorAgenciaZonificacionNombrePerfilPuerto>(),
            Mock.Of<Microsoft.Extensions.Logging.ILogger<ConsultarIncentivosPorAgenciaCasoDeUso>>());
        var solicitud = CrearSolicitudBaseValida();
        solicitud.IdTenant = string.Empty;
        solicitud.IdCompania = Guid.NewGuid().ToString();

        await sut.EjecutarAsync(solicitud);

        mock.Verify(
            m => m.ManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdTenantAffinityNumerico_DeberiaNoFallarPorSponsor()
    {
        var mock = CrearManejadorTabla(0);
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            new[] { mock.Object },
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IIncentivosPorAgenciaZonificacionNombrePerfilPuerto>(),
            Mock.Of<Microsoft.Extensions.Logging.ILogger<ConsultarIncentivosPorAgenciaCasoDeUso>>());
        var solicitud = CrearSolicitudBaseValida();
        solicitud.IdTenant = "  99  ";
        solicitud.IdAffinity = null;

        await sut.EjecutarAsync(solicitud);

        mock.Verify(
            m => m.ManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_SinPeriodoNiTipoPeriodo_DeberiaLanzarInvalidOperationException()
    {
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            Array.Empty<IIncentivosPorAgenciaTablaManejador>(),
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IIncentivosPorAgenciaZonificacionNombrePerfilPuerto>(),
            Mock.Of<Microsoft.Extensions.Logging.ILogger<ConsultarIncentivosPorAgenciaCasoDeUso>>());
        var solicitud = CrearSolicitudBaseValida();
        solicitud.Periodo = string.Empty;
        solicitud.TipoPeriodo = null;

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.EjecutarAsync(solicitud));

        Assert.Equal(MensajePeriodoRequerido, ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_SoloTipoPeriodoInformado_DeberiaPasarValidacionPeriodo()
    {
        var mock = CrearManejadorTabla(0);
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            new[] { mock.Object },
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IIncentivosPorAgenciaZonificacionNombrePerfilPuerto>(),
            Mock.Of<Microsoft.Extensions.Logging.ILogger<ConsultarIncentivosPorAgenciaCasoDeUso>>());
        var solicitud = CrearSolicitudBaseValida();
        solicitud.Periodo = string.Empty;
        solicitud.TipoPeriodo = "MENSUAL";

        await sut.EjecutarAsync(solicitud);

        mock.Verify(
            m => m.ManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_SinManejadoresTabla_DeberiaLanzarInvalidOperationException()
    {
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            Array.Empty<IIncentivosPorAgenciaTablaManejador>(),
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IIncentivosPorAgenciaZonificacionNombrePerfilPuerto>(),
            Mock.Of<Microsoft.Extensions.Logging.ILogger<ConsultarIncentivosPorAgenciaCasoDeUso>>());
        var solicitud = CrearSolicitudBaseValida();
        solicitud.Region = null;
        solicitud.Zona = null;
        solicitud.Agencia = null;
        solicitud.IdLugar = null;

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.EjecutarAsync(solicitud));

        Assert.Equal(MensajeSinManejadoresTabla, ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdLugarGuidValido_DeberiaPasarValidacionGeografica()
    {
        var mock = CrearManejadorTabla(0);
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            new[] { mock.Object },
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IIncentivosPorAgenciaZonificacionNombrePerfilPuerto>(),
            Mock.Of<Microsoft.Extensions.Logging.ILogger<ConsultarIncentivosPorAgenciaCasoDeUso>>());
        var solicitud = CrearSolicitudBaseValida();
        solicitud.Region = null;
        solicitud.IdLugar = new List<string> { Guid.NewGuid().ToString() };

        await sut.EjecutarAsync(solicitud);

        mock.Verify(
            m => m.ManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_SinFechas_DeberiaLanzarInvalidOperationException()
    {
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            Array.Empty<IIncentivosPorAgenciaTablaManejador>(),
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IIncentivosPorAgenciaZonificacionNombrePerfilPuerto>(),
            Mock.Of<Microsoft.Extensions.Logging.ILogger<ConsultarIncentivosPorAgenciaCasoDeUso>>());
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
            Array.Empty<IIncentivosPorAgenciaTablaManejador>(),
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IIncentivosPorAgenciaZonificacionNombrePerfilPuerto>(),
            Mock.Of<Microsoft.Extensions.Logging.ILogger<ConsultarIncentivosPorAgenciaCasoDeUso>>());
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
        var mock = CrearManejadorTabla(0);
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            new[] { mock.Object },
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IIncentivosPorAgenciaZonificacionNombrePerfilPuerto>(),
            Mock.Of<Microsoft.Extensions.Logging.ILogger<ConsultarIncentivosPorAgenciaCasoDeUso>>());
        var solicitud = CrearSolicitudBaseValida();
        solicitud.Periodo = "mensual";
        solicitud.FechaFin = new DateTime(2025, 3, 15, 12, 0, 0, DateTimeKind.Utc);
        solicitud.FechaInicio = new DateTime(2025, 2, 1, 0, 0, 0, DateTimeKind.Utc);

        ConsultaIncentivosPorAgenciaContextoConstruccion? contextoCapturado = null;
        mock.Setup(m => m.ManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()))
            .Callback<ConsultaIncentivosPorAgenciaContextoConstruccion, CancellationToken>((c, _) => contextoCapturado = c)
            .Returns(Task.CompletedTask);

        await sut.EjecutarAsync(solicitud);

        Assert.NotNull(contextoCapturado);
        Assert.Equal(new DateTime(2025, 3, 1, 0, 0, 0, DateTimeKind.Utc), contextoCapturado!.Solicitud.FechaInicio);
        Assert.Equal(new DateTime(2025, 3, 31, 0, 0, 0, DateTimeKind.Utc), contextoCapturado.Solicitud.FechaFin);
    }

    [Fact]
    public async Task EjecutarAsync_DeberiaInvocarTodosLosManejadoresTablaEnOrdenAscendente()
    {
        var secuencia = new List<int>();
        var mockPrimero = new Mock<IIncentivosPorAgenciaTablaManejador>();
        mockPrimero.Setup(m => m.Orden).Returns(5);
        mockPrimero.Setup(m => m.ManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()))
            .Callback(() => secuencia.Add(5))
            .Returns(Task.CompletedTask);

        var mockSegundo = new Mock<IIncentivosPorAgenciaTablaManejador>();
        mockSegundo.Setup(m => m.Orden).Returns(100);
        mockSegundo.Setup(m => m.ManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()))
            .Callback(() => secuencia.Add(100))
            .Returns(Task.CompletedTask);

        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            new[] { mockSegundo.Object, mockPrimero.Object },
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IIncentivosPorAgenciaZonificacionNombrePerfilPuerto>(),
            Mock.Of<Microsoft.Extensions.Logging.ILogger<ConsultarIncentivosPorAgenciaCasoDeUso>>());

        await sut.EjecutarAsync(CrearSolicitudBaseValida());

        Assert.Equal(new[] { 5, 100 }, secuencia);
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacion_DeberiaRetornarTodasLasFilas()
    {
        var mock = CrearManejadorTabla(0);
        mock.Setup(m => m.ManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()))
            .Callback<ConsultaIncentivosPorAgenciaContextoConstruccion, CancellationToken>((ctx, _) =>
            {
                ctx.Filas.Add(new FilaTablaIncentivosPorAgenciaDto { Mes = "A" });
                ctx.Filas.Add(new FilaTablaIncentivosPorAgenciaDto { Mes = "B" });
            })
            .Returns(Task.CompletedTask);

        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            new[] { mock.Object },
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IIncentivosPorAgenciaZonificacionNombrePerfilPuerto>(),
            Mock.Of<Microsoft.Extensions.Logging.ILogger<ConsultarIncentivosPorAgenciaCasoDeUso>>());
        var respuesta = await sut.EjecutarAsync(CrearSolicitudBaseValida());

        Assert.Null(respuesta.Paginado);
        Assert.Equal(2, respuesta.Filas.Count);
        Assert.Empty(respuesta.VentasPrimeraCuotaCubPorPeriodo);
        Assert.Empty(respuesta.DistribucionPrimeraCuotaCubPorZona);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarSliceYMetadatos()
    {
        var mock = CrearManejadorTabla(0);
        mock.Setup(m => m.ManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()))
            .Callback<ConsultaIncentivosPorAgenciaContextoConstruccion, CancellationToken>((ctx, _) =>
            {
                for (var i = 1; i <= 5; i++)
                {
                    ctx.Filas.Add(new FilaTablaIncentivosPorAgenciaDto { Mes = $"M{i}" });
                }
            })
            .Returns(Task.CompletedTask);

        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            new[] { mock.Object },
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IIncentivosPorAgenciaZonificacionNombrePerfilPuerto>(),
            Mock.Of<Microsoft.Extensions.Logging.ILogger<ConsultarIncentivosPorAgenciaCasoDeUso>>());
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
        var mock = CrearManejadorTabla(0);
        mock.Setup(m => m.ManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()))
            .Callback<ConsultaIncentivosPorAgenciaContextoConstruccion, CancellationToken>((ctx, _) =>
            {
                ctx.Filas.Add(new FilaTablaIncentivosPorAgenciaDto { Mes = "P1" });
                ctx.Filas.Add(new FilaTablaIncentivosPorAgenciaDto { Mes = "P2" });
            })
            .Returns(Task.CompletedTask);

        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            new[] { mock.Object },
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IIncentivosPorAgenciaZonificacionNombrePerfilPuerto>(),
            Mock.Of<Microsoft.Extensions.Logging.ILogger<ConsultarIncentivosPorAgenciaCasoDeUso>>());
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
        var mock = CrearManejadorTabla(0);
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(
            new[] { mock.Object },
            CrearVentasPeriodoServicioFalso(),
            CrearPrecargaServicioFalso(),
            Mock.Of<IParametrizacionIncentivoRepositorio>(),
            Mock.Of<IServicioUsuarios>(),
            Mock.Of<IPresupuestoRepositorio>(),
            Mock.Of<IIncentivosPorAgenciaZonificacionNombrePerfilPuerto>(),
            Mock.Of<Microsoft.Extensions.Logging.ILogger<ConsultarIncentivosPorAgenciaCasoDeUso>>());
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            sut.EjecutarAsync(CrearSolicitudBaseValida(), cts.Token));

        mock.Verify(
            m => m.ManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static Mock<IIncentivosPorAgenciaTablaManejador> CrearManejadorTabla(int orden)
    {
        var mock = new Mock<IIncentivosPorAgenciaTablaManejador>();
        mock.Setup(m => m.Orden).Returns(orden);
        mock.Setup(m => m.ManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        return mock;
    }
}
