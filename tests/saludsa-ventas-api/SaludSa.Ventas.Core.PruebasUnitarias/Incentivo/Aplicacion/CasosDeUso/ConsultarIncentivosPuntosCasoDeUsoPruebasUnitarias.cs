using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarIncentivosPuntosCasoDeUso"/> (resumen por mes, detalle listado, detalle por persona).
/// </summary>
public class ConsultarIncentivosPuntosCasoDeUsoPruebasUnitarias
{
    private static readonly DateTime InicioMes = new(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime FinMes = new(2024, 6, 30, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => new ConsultarIncentivosPuntosCasoDeUso(null!));
        Assert.Equal("incentivosPuntosConsultaRepositorio", ex.ParamName);
    }

    [Fact]
    public async Task ConsultarResumenPorMesAsync_SolicitudNull_DeberiaLanzarArgumentNullException()
    {
        var casoDeUso = new ConsultarIncentivosPuntosCasoDeUso(Mock.Of<IIncentivosPuntosConsultaRepositorio>());

        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            casoDeUso.ConsultarResumenPorMesAsync(null!, CancellationToken.None));
    }

    [Fact]
    public async Task ConsultarResumenPorMesAsync_SinFechas_DeberiaLanzarValidacionDominioException()
    {
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        var casoDeUso = new ConsultarIncentivosPuntosCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto { CompaniaId = Guid.NewGuid().ToString() };

        var ex = await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            casoDeUso.ConsultarResumenPorMesAsync(solicitud, CancellationToken.None));

        Assert.Contains("FechaInicio", ex.Message, StringComparison.Ordinal);
        mockRepo.Verify(
            r => r.ObtenerResumenPorMesAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ConsultarResumenPorMesAsync_RangoDistintoMes_DeberiaLanzarValidacionDominioException()
    {
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        var casoDeUso = new ConsultarIncentivosPuntosCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc),
            FechaFin = new DateTime(2024, 7, 1, 0, 0, 0, DateTimeKind.Utc)
        };

        await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            casoDeUso.ConsultarResumenPorMesAsync(solicitud, CancellationToken.None));

        mockRepo.Verify(
            r => r.ObtenerResumenPorMesAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ConsultarResumenPorMesAsync_Cancelado_DeberiaLanzarOperationCanceledException()
    {
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        var casoDeUso = new ConsultarIncentivosPuntosCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes
        };
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            casoDeUso.ConsultarResumenPorMesAsync(solicitud, cts.Token));

        mockRepo.Verify(
            r => r.ObtenerResumenPorMesAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ConsultarResumenPorMesAsync_SinPaginacion_DeberiaRetornarTodasLasFilas()
    {
        var filas = new List<IncentivosPuntosResumenMesFilaDto>
        {
            new() { Anio = 2024, Mes = 6, EtiquetaMes = "JUN - 2024" }
        };
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        mockRepo
            .Setup(r => r.ObtenerResumenPorMesAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(filas);
        var casoDeUso = new ConsultarIncentivosPuntosCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes
        };

        var resultado = await casoDeUso.ConsultarResumenPorMesAsync(solicitud, CancellationToken.None);

        Assert.False(resultado.EsPaginada);
        Assert.Single(resultado.Datos);
        Assert.Equal(2024, resultado.Datos[0].Anio);
        mockRepo.Verify(
            r => r.ObtenerResumenPorMesAsync(solicitud, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarResumenPorMesAsync_ConPaginacion_DeberiaRetornarSliceYTotal()
    {
        var filas = Enumerable.Range(1, 5)
            .Select(i => new IncentivosPuntosResumenMesFilaDto { Anio = 2024, Mes = 6, EtiquetaMes = $"F{i}" })
            .ToList();
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        mockRepo
            .Setup(r => r.ObtenerResumenPorMesAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(filas);
        var casoDeUso = new ConsultarIncentivosPuntosCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Pagina = 2,
            TamanoPagina = 2
        };

        var resultado = await casoDeUso.ConsultarResumenPorMesAsync(solicitud, CancellationToken.None);

        Assert.True(resultado.EsPaginada);
        Assert.Equal(5, resultado.TotalRegistros);
        Assert.Equal(2, resultado.Pagina);
        Assert.Equal(2, resultado.TamanoPagina);
        Assert.Equal(2, resultado.Datos.Count);
        Assert.Equal("F3", resultado.Datos[0].EtiquetaMes);
        Assert.Equal("F4", resultado.Datos[1].EtiquetaMes);
    }

    [Fact]
    public async Task ConsultarResumenPorMesAsync_PaginaMenorQueUno_DeberiaTratarComoPrimeraPagina()
    {
        var filas = new List<IncentivosPuntosResumenMesFilaDto>
        {
            new() { EtiquetaMes = "A" },
            new() { EtiquetaMes = "B" }
        };
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        mockRepo
            .Setup(r => r.ObtenerResumenPorMesAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(filas);
        var casoDeUso = new ConsultarIncentivosPuntosCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Pagina = 0,
            TamanoPagina = 1
        };

        var resultado = await casoDeUso.ConsultarResumenPorMesAsync(solicitud, CancellationToken.None);

        Assert.Single(resultado.Datos);
        Assert.Equal("A", resultado.Datos[0].EtiquetaMes);
    }

    [Fact]
    public async Task ConsultarDetalleListadoAsync_SolicitudNull_DeberiaLanzarArgumentNullException()
    {
        var casoDeUso = new ConsultarIncentivosPuntosCasoDeUso(Mock.Of<IIncentivosPuntosConsultaRepositorio>());

        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            casoDeUso.ConsultarDetalleListadoAsync(null!, CancellationToken.None));
    }

    [Fact]
    public async Task ConsultarDetallePorPersonaAsync_SolicitudNull_DeberiaLanzarArgumentNullException()
    {
        var casoDeUso = new ConsultarIncentivosPuntosCasoDeUso(Mock.Of<IIncentivosPuntosConsultaRepositorio>());

        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            casoDeUso.ConsultarDetallePorPersonaAsync(null!, CancellationToken.None));
    }

    [Fact]
    public async Task ConsultarDetalleListadoAsync_MismoMes_DeberiaDelegarEnRepositorio()
    {
        var filas = new List<IncentivosPuntosDetalleListadoFilaDto> { new() };
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        mockRepo
            .Setup(r => r.ObtenerDetalleListadoAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(filas);
        var casoDeUso = new ConsultarIncentivosPuntosCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes
        };

        var resultado = await casoDeUso.ConsultarDetalleListadoAsync(solicitud, CancellationToken.None);

        Assert.Single(resultado.Datos);
        mockRepo.Verify(
            r => r.ObtenerDetalleListadoAsync(solicitud, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarDetalleListadoAsync_FechasInvalidas_NoLlamaRepositorio()
    {
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        var casoDeUso = new ConsultarIncentivosPuntosCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = InicioMes.AddMonths(1)
        };

        await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            casoDeUso.ConsultarDetalleListadoAsync(solicitud, CancellationToken.None));

        mockRepo.Verify(
            r => r.ObtenerDetalleListadoAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ConsultarDetallePorPersonaAsync_FechasDistintoMes_NoValidaPersonasNiLlamaRepositorio()
    {
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        var casoDeUso = new ConsultarIncentivosPuntosCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = InicioMes.AddMonths(1),
            Vendedores = new List<string> { Guid.NewGuid().ToString(), Guid.NewGuid().ToString() }
        };

        await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            casoDeUso.ConsultarDetallePorPersonaAsync(solicitud, CancellationToken.None));

        mockRepo.Verify(
            r => r.ObtenerDetallePorPersonaAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ConsultarDetallePorPersonaAsync_DosVendedores_DeberiaLanzarInvalidOperationException()
    {
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        var casoDeUso = new ConsultarIncentivosPuntosCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Vendedores = new List<string> { Guid.NewGuid().ToString(), Guid.NewGuid().ToString() }
        };

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            casoDeUso.ConsultarDetallePorPersonaAsync(solicitud, CancellationToken.None));

        Assert.Contains("máximo un vendedor", ex.Message, StringComparison.OrdinalIgnoreCase);
        mockRepo.Verify(
            r => r.ObtenerDetallePorPersonaAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ConsultarDetallePorPersonaAsync_VendedorYGerente_DeberiaLanzarInvalidOperationException()
    {
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        var casoDeUso = new ConsultarIncentivosPuntosCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Vendedores = new List<string> { Guid.NewGuid().ToString() },
            Gerentes = new List<string> { Guid.NewGuid().ToString() }
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            casoDeUso.ConsultarDetallePorPersonaAsync(solicitud, CancellationToken.None));

        mockRepo.Verify(
            r => r.ObtenerDetallePorPersonaAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ConsultarDetallePorPersonaAsync_UnSoloGerente_DeberiaConsultarRepositorio()
    {
        var filas = new List<IncentivosPuntosDetallePorPersonaDto> { new() };
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        mockRepo
            .Setup(r => r.ObtenerDetallePorPersonaAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(filas);
        var casoDeUso = new ConsultarIncentivosPuntosCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Gerentes = new List<string> { Guid.NewGuid().ToString() }
        };

        var resultado = await casoDeUso.ConsultarDetallePorPersonaAsync(solicitud, CancellationToken.None);

        Assert.Single(resultado.Datos);
        mockRepo.Verify(
            r => r.ObtenerDetallePorPersonaAsync(solicitud, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarDetallePorPersonaAsync_ListasSoloEspacios_NoCuentanComoPersonas()
    {
        var filas = new List<IncentivosPuntosDetallePorPersonaDto> { new() };
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        mockRepo
            .Setup(r => r.ObtenerDetallePorPersonaAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(filas);
        var casoDeUso = new ConsultarIncentivosPuntosCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Vendedores = new List<string> { "  ", "" },
            Gerentes = new List<string> { "\t" }
        };

        var resultado = await casoDeUso.ConsultarDetallePorPersonaAsync(solicitud, CancellationToken.None);

        Assert.Single(resultado.Datos);
    }

    [Fact]
    public async Task ConsultarDetallePorPersonaAsync_ConPaginacion_DeberiaAplicarSkipTake()
    {
        var filas = Enumerable.Range(1, 4).Select(_ => new IncentivosPuntosDetallePorPersonaDto()).ToList();
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        mockRepo
            .Setup(r => r.ObtenerDetallePorPersonaAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(filas);
        var casoDeUso = new ConsultarIncentivosPuntosCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Vendedores = new List<string> { Guid.NewGuid().ToString() },
            Pagina = 2,
            TamanoPagina = 2
        };

        var resultado = await casoDeUso.ConsultarDetallePorPersonaAsync(solicitud, CancellationToken.None);

        Assert.Equal(4, resultado.TotalRegistros);
        Assert.Equal(2, resultado.Datos.Count);
    }

    [Fact]
    public async Task ConsultarDetalleListadoAsync_Cancelado_DeberiaLanzarOperationCanceledException()
    {
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        var casoDeUso = new ConsultarIncentivosPuntosCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes
        };
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            casoDeUso.ConsultarDetalleListadoAsync(solicitud, cts.Token));

        mockRepo.Verify(
            r => r.ObtenerDetalleListadoAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ConsultarDetalleListadoAsync_ConPaginacion_DeberiaAplicarSkipTake()
    {
        var filas = Enumerable.Range(1, 3).Select(_ => new IncentivosPuntosDetalleListadoFilaDto()).ToList();
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        mockRepo
            .Setup(r => r.ObtenerDetalleListadoAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(filas);
        var casoDeUso = new ConsultarIncentivosPuntosCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Pagina = 2,
            TamanoPagina = 1
        };

        var resultado = await casoDeUso.ConsultarDetalleListadoAsync(solicitud, CancellationToken.None);

        Assert.Equal(3, resultado.TotalRegistros);
        Assert.Single(resultado.Datos);
    }

    [Fact]
    public async Task ConsultarDetallePorPersonaAsync_Cancelado_DeberiaLanzarOperationCanceledException()
    {
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        var casoDeUso = new ConsultarIncentivosPuntosCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Vendedores = new List<string> { Guid.NewGuid().ToString() }
        };
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            casoDeUso.ConsultarDetallePorPersonaAsync(solicitud, cts.Token));

        mockRepo.Verify(
            r => r.ObtenerDetallePorPersonaAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
