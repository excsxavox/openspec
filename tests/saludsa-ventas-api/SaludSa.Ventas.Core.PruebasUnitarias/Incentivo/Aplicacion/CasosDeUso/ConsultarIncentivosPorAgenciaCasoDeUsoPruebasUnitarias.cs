using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.CadenaResponsabilidad;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarIncentivosPorAgenciaCasoDeUso"/>.
/// </summary>
public class ConsultarIncentivosPorAgenciaCasoDeUsoPruebasUnitarias
{
    private const string MensajeSponsorRequerido =
        "Debe indicar el sponsor: idTenant (GUID o IdAffinity numérico), idAffinity o idCompania/companiaId (GUID).";
    private const string MensajePeriodoRequerido = "El periodo es requerido.";
    private const string MensajeFiltroGeograficoRequerido =
        "Debe indicar al menos un filtro geográfico: idLugar (GUID válido), región, zona o agencia.";
    private const string MensajeFechasRequeridas = "Las fechas de inicio y fin del rango son requeridas.";
    private const string MensajeFechaInicioMayorQueFin = "La fecha de inicio no puede ser posterior a la fecha de fin.";

    private static ConsultarIncentivosPorAgenciaSolicitudDto CrearSolicitudBaseValida()
    {
        return new ConsultarIncentivosPorAgenciaSolicitudDto
        {
            IdTenant = Guid.NewGuid().ToString(),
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
            new ConsultarIncentivosPorAgenciaCasoDeUso(null!));

        Assert.Equal("manejadoresTabla", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConSolicitudNull_DeberiaLanzarArgumentNullException()
    {
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(Array.Empty<IIncentivosPorAgenciaTablaManejador>());

        await Assert.ThrowsAsync<ArgumentNullException>(() => sut.EjecutarAsync(null!));
    }

    [Fact]
    public async Task EjecutarAsync_SinIdentificadorSponsor_DeberiaLanzarInvalidOperationException()
    {
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(Array.Empty<IIncentivosPorAgenciaTablaManejador>());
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
        var mock = CrearManejadorQueNoOp(0);
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(new[] { mock.Object });
        var solicitud = CrearSolicitudBaseValida();
        solicitud.IdTenant = string.Empty;
        solicitud.IdAffinity = "42";

        await sut.EjecutarAsync(solicitud);

        mock.Verify(m => m.ManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdCompaniaGuid_DeberiaNoFallarPorSponsor()
    {
        var mock = CrearManejadorQueNoOp(0);
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(new[] { mock.Object });
        var solicitud = CrearSolicitudBaseValida();
        solicitud.IdTenant = string.Empty;
        solicitud.IdCompania = Guid.NewGuid().ToString();

        await sut.EjecutarAsync(solicitud);

        mock.Verify(m => m.ManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdTenantAffinityNumerico_DeberiaNoFallarPorSponsor()
    {
        var mock = CrearManejadorQueNoOp(0);
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(new[] { mock.Object });
        var solicitud = CrearSolicitudBaseValida();
        solicitud.IdTenant = "  99  ";

        await sut.EjecutarAsync(solicitud);

        mock.Verify(m => m.ManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_SinPeriodoNiTipoPeriodo_DeberiaLanzarInvalidOperationException()
    {
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(Array.Empty<IIncentivosPorAgenciaTablaManejador>());
        var solicitud = CrearSolicitudBaseValida();
        solicitud.Periodo = string.Empty;
        solicitud.TipoPeriodo = null;

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.EjecutarAsync(solicitud));

        Assert.Equal(MensajePeriodoRequerido, ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_SoloTipoPeriodoInformado_DeberiaPasarValidacionPeriodo()
    {
        var mock = CrearManejadorQueNoOp(0);
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(new[] { mock.Object });
        var solicitud = CrearSolicitudBaseValida();
        solicitud.Periodo = string.Empty;
        solicitud.TipoPeriodo = "MENSUAL";

        await sut.EjecutarAsync(solicitud);

        mock.Verify(m => m.ManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_SinFiltroGeografico_DeberiaLanzarInvalidOperationException()
    {
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(Array.Empty<IIncentivosPorAgenciaTablaManejador>());
        var solicitud = CrearSolicitudBaseValida();
        solicitud.Region = null;
        solicitud.Zona = null;
        solicitud.Agencia = null;
        solicitud.IdLugar = null;

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.EjecutarAsync(solicitud));

        Assert.Equal(MensajeFiltroGeograficoRequerido, ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdLugarGuidValido_DeberiaPasarValidacionGeografica()
    {
        var mock = CrearManejadorQueNoOp(0);
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(new[] { mock.Object });
        var solicitud = CrearSolicitudBaseValida();
        solicitud.Region = null;
        solicitud.IdLugar = new List<string> { Guid.NewGuid().ToString() };

        await sut.EjecutarAsync(solicitud);

        mock.Verify(m => m.ManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_SinFechas_DeberiaLanzarInvalidOperationException()
    {
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(Array.Empty<IIncentivosPorAgenciaTablaManejador>());
        var solicitud = CrearSolicitudBaseValida();
        solicitud.FechaInicio = null;
        solicitud.FechaFin = new DateTime(2025, 1, 31);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.EjecutarAsync(solicitud));

        Assert.Equal(MensajeFechasRequeridas, ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoFechaInicioPosteriorAFechaFin_DeberiaLanzarInvalidOperationException()
    {
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(Array.Empty<IIncentivosPorAgenciaTablaManejador>());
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
        var mock = CrearManejadorQueNoOp(0);
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(new[] { mock.Object });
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
    public async Task EjecutarAsync_DeberiaInvocarManejadoresEnOrdenAscendente()
    {
        var secuencia = new List<int>();
        var mockAlto = new Mock<IIncentivosPorAgenciaTablaManejador>();
        mockAlto.Setup(m => m.Orden).Returns(100);
        mockAlto.Setup(m => m.ManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()))
            .Callback(() => secuencia.Add(100))
            .Returns(Task.CompletedTask);

        var mockBajo = new Mock<IIncentivosPorAgenciaTablaManejador>();
        mockBajo.Setup(m => m.Orden).Returns(5);
        mockBajo.Setup(m => m.ManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()))
            .Callback(() => secuencia.Add(5))
            .Returns(Task.CompletedTask);

        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(new[] { mockAlto.Object, mockBajo.Object });

        await sut.EjecutarAsync(CrearSolicitudBaseValida());

        Assert.Equal(new[] { 5, 100 }, secuencia);
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacion_DeberiaRetornarTodasLasFilas()
    {
        var mock = CrearManejadorQueNoOp(0);
        mock.Setup(m => m.ManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()))
            .Callback<ConsultaIncentivosPorAgenciaContextoConstruccion, CancellationToken>((ctx, _) =>
            {
                ctx.Filas.Add(new FilaTablaIncentivosPorAgenciaDto { Mes = "A" });
                ctx.Filas.Add(new FilaTablaIncentivosPorAgenciaDto { Mes = "B" });
            })
            .Returns(Task.CompletedTask);

        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(new[] { mock.Object });
        var respuesta = await sut.EjecutarAsync(CrearSolicitudBaseValida());

        Assert.False(respuesta.EsPaginada);
        Assert.Equal(2, respuesta.Datos.Count);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarSliceYMetadatos()
    {
        var mock = CrearManejadorQueNoOp(0);
        mock.Setup(m => m.ManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()))
            .Callback<ConsultaIncentivosPorAgenciaContextoConstruccion, CancellationToken>((ctx, _) =>
            {
                for (var i = 1; i <= 5; i++)
                {
                    ctx.Filas.Add(new FilaTablaIncentivosPorAgenciaDto { Mes = $"M{i}" });
                }
            })
            .Returns(Task.CompletedTask);

        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(new[] { mock.Object });
        var solicitud = CrearSolicitudBaseValida();
        solicitud.Pagina = 2;
        solicitud.TamanoPagina = 2;

        var respuesta = await sut.EjecutarAsync(solicitud);

        Assert.True(respuesta.EsPaginada);
        Assert.Equal(5, respuesta.TotalRegistros);
        Assert.Equal(2, respuesta.Pagina);
        Assert.Equal(2, respuesta.TamanoPagina);
        Assert.Equal(2, respuesta.Datos.Count);
        Assert.Equal("M3", respuesta.Datos[0].Mes);
        Assert.Equal("M4", respuesta.Datos[1].Mes);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginaCero_DeberiaTratarComoPrimeraPagina()
    {
        var mock = CrearManejadorQueNoOp(0);
        mock.Setup(m => m.ManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()))
            .Callback<ConsultaIncentivosPorAgenciaContextoConstruccion, CancellationToken>((ctx, _) =>
            {
                ctx.Filas.Add(new FilaTablaIncentivosPorAgenciaDto { Mes = "P1" });
                ctx.Filas.Add(new FilaTablaIncentivosPorAgenciaDto { Mes = "P2" });
            })
            .Returns(Task.CompletedTask);

        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(new[] { mock.Object });
        var solicitud = CrearSolicitudBaseValida();
        solicitud.Pagina = 0;
        solicitud.TamanoPagina = 1;

        var respuesta = await sut.EjecutarAsync(solicitud);

        Assert.Single(respuesta.Datos);
        Assert.Equal("P1", respuesta.Datos[0].Mes);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoCanceladoAntesDelBucle_DeberiaLanzarOperationCanceledException()
    {
        var mock = CrearManejadorQueNoOp(0);
        var sut = new ConsultarIncentivosPorAgenciaCasoDeUso(new[] { mock.Object });
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            sut.EjecutarAsync(CrearSolicitudBaseValida(), cts.Token));

        mock.Verify(
            m => m.ManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static Mock<IIncentivosPorAgenciaTablaManejador> CrearManejadorQueNoOp(int orden)
    {
        var mock = new Mock<IIncentivosPorAgenciaTablaManejador>();
        mock.Setup(m => m.Orden).Returns(orden);
        mock.Setup(m => m.ManejarAsync(It.IsAny<ConsultaIncentivosPorAgenciaContextoConstruccion>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        return mock;
    }
}
