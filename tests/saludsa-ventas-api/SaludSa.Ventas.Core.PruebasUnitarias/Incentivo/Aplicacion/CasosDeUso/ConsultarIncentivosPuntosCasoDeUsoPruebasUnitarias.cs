using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Configuracion;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using SaludSa.Ventas.Infraestructura.Incentivos;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarIncentivosPuntosCasoDeUso"/> (resumen por mes, detalle listado, detalle por persona).
/// </summary>
public class ConsultarIncentivosPuntosCasoDeUsoPruebasUnitarias
{
    private static readonly DateTime InicioMes = new(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime FinMes = new(2024, 6, 30, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>Incluye VENDEDOR y GERENTE para cubrir cualquier <c>CodigoPerfil</c> de raíz en pruebas.</summary>
    private static List<PerfilIncentivoExportacionEntrada> PerfilesPruebaFlexibles() =>
        new()
        {
            new()
            {
                IdPerfil = Guid.Parse("3fa85f64-5717-4562-b3fc-2c963f66afa6"),
                CodigoPerfil = "VENDEDOR"
            },
            new()
            {
                IdPerfil = Guid.Parse("4fa85f64-5717-4562-b3fc-2c963f66afa7"),
                CodigoPerfil = "GERENTE"
            }
        };

    private static ConsultarIncentivosPuntosCasoDeUso CrearCasoDeUso(IIncentivosPuntosConsultaRepositorio repositorio)
    {
        var services = new ServiceCollection();
        services.AddScoped<IIncentivosPuntosConsultaRepositorio>(_ => repositorio);
        var provider = services.BuildServiceProvider();
        return new ConsultarIncentivosPuntosCasoDeUso(
            repositorio,
            provider.GetRequiredService<IServiceScopeFactory>(),
            new IncentivosPuntosRespuestaCacheNula(),
            CrearOpcionesCacheDeshabilitado(),
            Mock.Of<ILoggerPort>());
    }

    private static IOptionsSnapshot<IncentivosPuntosCacheOpciones> CrearOpcionesCacheDeshabilitado()
    {
        var mock = new Mock<IOptionsSnapshot<IncentivosPuntosCacheOpciones>>();
        mock.Setup(o => o.Value).Returns(new IncentivosPuntosCacheOpciones { Habilitado = false });
        return mock.Object;
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIncentivosPuntosCasoDeUso(
                null!,
                Mock.Of<IServiceScopeFactory>(),
                Mock.Of<IIncentivosPuntosRespuestaCachePuerto>(),
                CrearOpcionesCacheDeshabilitado(),
                Mock.Of<ILoggerPort>()));
        Assert.Equal("incentivosPuntosConsultaRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServiceScopeFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIncentivosPuntosCasoDeUso(
                Mock.Of<IIncentivosPuntosConsultaRepositorio>(),
                null!,
                Mock.Of<IIncentivosPuntosRespuestaCachePuerto>(),
                CrearOpcionesCacheDeshabilitado(),
                Mock.Of<ILoggerPort>()));
        Assert.Equal("serviceScopeFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConRespuestaCachePuertoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIncentivosPuntosCasoDeUso(
                Mock.Of<IIncentivosPuntosConsultaRepositorio>(),
                Mock.Of<IServiceScopeFactory>(),
                null!,
                CrearOpcionesCacheDeshabilitado(),
                Mock.Of<ILoggerPort>()));
        Assert.Equal("incentivosPuntosRespuestaCachePuerto", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConOpcionesCacheNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIncentivosPuntosCasoDeUso(
                Mock.Of<IIncentivosPuntosConsultaRepositorio>(),
                Mock.Of<IServiceScopeFactory>(),
                Mock.Of<IIncentivosPuntosRespuestaCachePuerto>(),
                null!,
                Mock.Of<ILoggerPort>()));
        Assert.Equal("opcionesCacheIncentivosPuntos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIncentivosPuntosCasoDeUso(
                Mock.Of<IIncentivosPuntosConsultaRepositorio>(),
                Mock.Of<IServiceScopeFactory>(),
                Mock.Of<IIncentivosPuntosRespuestaCachePuerto>(),
                CrearOpcionesCacheDeshabilitado(),
                null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task ConsultarResumenPorMesAsync_SolicitudNull_DeberiaLanzarArgumentNullException()
    {
        var casoDeUso = CrearCasoDeUso(Mock.Of<IIncentivosPuntosConsultaRepositorio>());

        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            casoDeUso.ConsultarResumenPorMesAsync(null!, CancellationToken.None));
    }

    [Fact]
    public async Task ConsultarResumenPorMesAsync_SinFechas_DeberiaLanzarValidacionDominioException()
    {
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        var casoDeUso = CrearCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto { CompaniaId = Guid.NewGuid().ToString() };

        var ex = await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            casoDeUso.ConsultarResumenPorMesAsync(solicitud, CancellationToken.None));

        Assert.Contains("FechaInicio", ex.Message, StringComparison.Ordinal);
        mockRepo.Verify(
            r => r.ObtenerResumenPorMesAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ConsultarResumenPorMesAsync_RangoVariosMeses_DeberiaConsultarPorMesYUnirResultados()
    {
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        var finJunio = new DateTime(2024, 6, 30, 0, 0, 0, DateTimeKind.Utc);
        var finJulioDia = new DateTime(2024, 7, 1, 0, 0, 0, DateTimeKind.Utc);
        mockRepo
            .Setup(r => r.ObtenerResumenPorMesAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ConsultarIncentivosPuntosSolicitudDto s, CancellationToken _) =>
            {
                if (s.FechaFin == finJunio)
                {
                    return new List<IncentivosPuntosResumenMesFilaDto>
                    {
                        new() { Anio = 2024, Mes = 6, EtiquetaMes = "JUN - 2024", IdVendedor = Guid.NewGuid() }
                    };
                }

                if (s.FechaFin == finJulioDia)
                {
                    return new List<IncentivosPuntosResumenMesFilaDto>
                    {
                        new() { Anio = 2024, Mes = 7, EtiquetaMes = "JUL - 2024", IdVendedor = Guid.NewGuid() }
                    };
                }

                return new List<IncentivosPuntosResumenMesFilaDto>();
            });
        var casoDeUso = CrearCasoDeUso(mockRepo.Object);
        var companiaId = Guid.NewGuid().ToString();
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = companiaId,
            Perfiles = PerfilesPruebaFlexibles(),
            FechaInicio = new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc),
            FechaFin = new DateTime(2024, 7, 1, 0, 0, 0, DateTimeKind.Utc)
        };

        var resultado = await casoDeUso.ConsultarResumenPorMesAsync(solicitud, CancellationToken.None);

        Assert.False(resultado.EsPaginada);
        Assert.Equal(2, resultado.Datos.Count);
        Assert.Equal(6, resultado.Datos[0].Mes);
        Assert.Equal(7, resultado.Datos[1].Mes);
        mockRepo.Verify(
            r => r.ObtenerResumenPorMesAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()),
            Times.Exactly(2));
        mockRepo.Verify(
            r => r.ObtenerResumenPorMesAsync(
                It.Is<ConsultarIncentivosPuntosSolicitudDto>(s =>
                    s.CompaniaId == companiaId
                    && s.FechaInicio == new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc)
                    && s.FechaFin == new DateTime(2024, 6, 30, 0, 0, 0, DateTimeKind.Utc)),
                It.IsAny<CancellationToken>()),
            Times.Once);
        mockRepo.Verify(
            r => r.ObtenerResumenPorMesAsync(
                It.Is<ConsultarIncentivosPuntosSolicitudDto>(s =>
                    s.CompaniaId == companiaId
                    && s.FechaInicio == new DateTime(2024, 7, 1, 0, 0, 0, DateTimeKind.Utc)
                    && s.FechaFin == new DateTime(2024, 7, 1, 0, 0, 0, DateTimeKind.Utc)),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarResumenPorMesAsync_Cancelado_DeberiaLanzarOperationCanceledException()
    {
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        var casoDeUso = CrearCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            Perfiles = PerfilesPruebaFlexibles(),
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
        var casoDeUso = CrearCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            Perfiles = PerfilesPruebaFlexibles(),
            FechaInicio = InicioMes,
            FechaFin = FinMes
        };

        var resultado = await casoDeUso.ConsultarResumenPorMesAsync(solicitud, CancellationToken.None);

        Assert.False(resultado.EsPaginada);
        Assert.Single(resultado.Datos);
        Assert.Equal(2024, resultado.Datos[0].Anio);
        mockRepo.Verify(
            r => r.ObtenerResumenPorMesAsync(
                It.Is<ConsultarIncentivosPuntosSolicitudDto>(s =>
                    s.CompaniaId == solicitud.CompaniaId
                    && s.FechaInicio == InicioMes
                    && s.FechaFin == FinMes),
                It.IsAny<CancellationToken>()),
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
        var casoDeUso = CrearCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            Perfiles = PerfilesPruebaFlexibles(),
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
        var casoDeUso = CrearCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            Perfiles = PerfilesPruebaFlexibles(),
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
    public async Task ConsultarResumenPorMesAsync_PaginarPorVendedor_TotalRegistrosEsCantidadDeVendedoresYPrimeraPaginaTraeTodosSusMeses()
    {
        var idA = Guid.Parse("00000000-0000-0000-0000-000000000001");
        var idB = Guid.Parse("00000000-0000-0000-0000-000000000002");
        var filas = new List<IncentivosPuntosResumenMesFilaDto>
        {
            new() { Anio = 2024, Mes = 6, EtiquetaMes = "JUN-A", IdVendedor = idA },
            new() { Anio = 2024, Mes = 6, EtiquetaMes = "JUN-B", IdVendedor = idB },
            new() { Anio = 2024, Mes = 7, EtiquetaMes = "JUL-A", IdVendedor = idA },
            new() { Anio = 2024, Mes = 7, EtiquetaMes = "JUL-B", IdVendedor = idB }
        };
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        mockRepo
            .Setup(r => r.ObtenerResumenPorMesAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(filas);
        var casoDeUso = CrearCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            Perfiles = PerfilesPruebaFlexibles(),
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Pagina = 1,
            TamanoPagina = 1,
            PaginarResumenPorVendedor = true
        };

        var resultado = await casoDeUso.ConsultarResumenPorMesAsync(solicitud, CancellationToken.None);

        Assert.True(resultado.EsPaginada);
        Assert.Equal(2, resultado.TotalRegistros);
        Assert.Equal(2, resultado.Datos.Count);
        Assert.All(resultado.Datos, f => Assert.Equal(idA, f.IdVendedor));
        Assert.Equal("JUN-A", resultado.Datos[0].EtiquetaMes);
        Assert.Equal("JUL-A", resultado.Datos[1].EtiquetaMes);
    }

    [Fact]
    public async Task ConsultarResumenPorMesAsync_PaginarPorVendedor_SegundaPaginaDevuelveFilasDelSegundoVendedor()
    {
        var idA = Guid.Parse("00000000-0000-0000-0000-000000000001");
        var idB = Guid.Parse("00000000-0000-0000-0000-000000000002");
        var filas = new List<IncentivosPuntosResumenMesFilaDto>
        {
            new() { Anio = 2024, Mes = 6, EtiquetaMes = "JUN-A", IdVendedor = idA },
            new() { Anio = 2024, Mes = 6, EtiquetaMes = "JUN-B", IdVendedor = idB },
            new() { Anio = 2024, Mes = 7, EtiquetaMes = "JUL-A", IdVendedor = idA },
            new() { Anio = 2024, Mes = 7, EtiquetaMes = "JUL-B", IdVendedor = idB }
        };
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        mockRepo
            .Setup(r => r.ObtenerResumenPorMesAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(filas);
        var casoDeUso = CrearCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            Perfiles = PerfilesPruebaFlexibles(),
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Pagina = 2,
            TamanoPagina = 1,
            PaginarResumenPorVendedor = true
        };

        var resultado = await casoDeUso.ConsultarResumenPorMesAsync(solicitud, CancellationToken.None);

        Assert.Equal(2, resultado.TotalRegistros);
        Assert.Equal(2, resultado.Datos.Count);
        Assert.All(resultado.Datos, f => Assert.Equal(idB, f.IdVendedor));
    }

    [Fact]
    public async Task ConsultarResumenPorMesAsync_PaginarPorVendedor_UnaPaginaConDosVendedoresDevuelveTodasLasFilas()
    {
        var idA = Guid.Parse("00000000-0000-0000-0000-000000000001");
        var idB = Guid.Parse("00000000-0000-0000-0000-000000000002");
        var filas = new List<IncentivosPuntosResumenMesFilaDto>
        {
            new() { Anio = 2024, Mes = 6, IdVendedor = idA },
            new() { Anio = 2024, Mes = 6, IdVendedor = idB },
            new() { Anio = 2024, Mes = 7, IdVendedor = idA },
            new() { Anio = 2024, Mes = 7, IdVendedor = idB }
        };
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        mockRepo
            .Setup(r => r.ObtenerResumenPorMesAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(filas);
        var casoDeUso = CrearCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            Perfiles = PerfilesPruebaFlexibles(),
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Pagina = 1,
            TamanoPagina = 2,
            PaginarResumenPorVendedor = true
        };

        var resultado = await casoDeUso.ConsultarResumenPorMesAsync(solicitud, CancellationToken.None);

        Assert.Equal(2, resultado.TotalRegistros);
        Assert.Equal(4, resultado.Datos.Count);
    }

    [Fact]
    public async Task ConsultarDetalleListadoAsync_SolicitudNull_DeberiaLanzarArgumentNullException()
    {
        var casoDeUso = CrearCasoDeUso(Mock.Of<IIncentivosPuntosConsultaRepositorio>());

        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            casoDeUso.ConsultarDetalleListadoAsync(null!, CancellationToken.None));
    }

    [Fact]
    public async Task ConsultarDetallePorPersonaAsync_SolicitudNull_DeberiaLanzarArgumentNullException()
    {
        var casoDeUso = CrearCasoDeUso(Mock.Of<IIncentivosPuntosConsultaRepositorio>());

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
        var casoDeUso = CrearCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            Perfiles = PerfilesPruebaFlexibles(),
            FechaInicio = InicioMes,
            FechaFin = FinMes
        };

        var resultado = await casoDeUso.ConsultarDetalleListadoAsync(solicitud, CancellationToken.None);

        Assert.Single(resultado.Datos);
        mockRepo.Verify(
            r => r.ObtenerDetalleListadoAsync(
                It.Is<ConsultarIncentivosPuntosSolicitudDto>(s =>
                    s.CompaniaId == solicitud.CompaniaId
                    && s.FechaInicio == InicioMes
                    && s.FechaFin == FinMes),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarDetalleListadoAsync_RangoVariosMeses_DeberiaConsultarPorMesYUnirResultados()
    {
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        var idA = Guid.NewGuid();
        var idB = Guid.NewGuid();
        var finJunio = new DateTime(2024, 6, 30, 0, 0, 0, DateTimeKind.Utc);
        var finJulioDia = new DateTime(2024, 7, 1, 0, 0, 0, DateTimeKind.Utc);
        mockRepo
            .Setup(r => r.ObtenerDetalleListadoAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ConsultarIncentivosPuntosSolicitudDto s, CancellationToken _) =>
            {
                if (s.FechaFin == finJunio)
                    return new List<IncentivosPuntosDetalleListadoFilaDto> { new() { IdVendedor = idA } };
                if (s.FechaFin == finJulioDia)
                    return new List<IncentivosPuntosDetalleListadoFilaDto> { new() { IdVendedor = idB } };
                return new List<IncentivosPuntosDetalleListadoFilaDto>();
            });
        var casoDeUso = CrearCasoDeUso(mockRepo.Object);
        var companiaId = Guid.NewGuid().ToString();
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = companiaId,
            Perfiles = PerfilesPruebaFlexibles(),
            FechaInicio = new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc),
            FechaFin = new DateTime(2024, 7, 1, 0, 0, 0, DateTimeKind.Utc)
        };

        var resultado = await casoDeUso.ConsultarDetalleListadoAsync(solicitud, CancellationToken.None);

        Assert.False(resultado.EsPaginada);
        Assert.Equal(2, resultado.Datos.Count);
        Assert.Equal(idA, resultado.Datos[0].IdVendedor);
        Assert.Equal(idB, resultado.Datos[1].IdVendedor);
        mockRepo.Verify(
            r => r.ObtenerDetalleListadoAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()),
            Times.Exactly(2));
        mockRepo.Verify(
            r => r.ObtenerDetalleListadoAsync(
                It.Is<ConsultarIncentivosPuntosSolicitudDto>(s =>
                    s.CompaniaId == companiaId
                    && s.FechaInicio == new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc)
                    && s.FechaFin == new DateTime(2024, 6, 30, 0, 0, 0, DateTimeKind.Utc)),
                It.IsAny<CancellationToken>()),
            Times.Once);
        mockRepo.Verify(
            r => r.ObtenerDetalleListadoAsync(
                It.Is<ConsultarIncentivosPuntosSolicitudDto>(s =>
                    s.CompaniaId == companiaId
                    && s.FechaInicio == new DateTime(2024, 7, 1, 0, 0, 0, DateTimeKind.Utc)
                    && s.FechaFin == new DateTime(2024, 7, 1, 0, 0, 0, DateTimeKind.Utc)),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarDetallePorPersonaAsync_FechasDistintoMes_DosVendedores_DeberiaLanzarInvalidOperationAntesDelRepositorio()
    {
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        var casoDeUso = CrearCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            Perfiles = PerfilesPruebaFlexibles(),
            FechaInicio = InicioMes,
            FechaFin = InicioMes.AddMonths(1),
            Vendedores = new List<string> { Guid.NewGuid().ToString(), Guid.NewGuid().ToString() }
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            casoDeUso.ConsultarDetallePorPersonaAsync(solicitud, CancellationToken.None));

        mockRepo.Verify(
            r => r.ObtenerDetalleListadoAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ConsultarDetallePorPersonaAsync_DosVendedores_DeberiaLanzarInvalidOperationException()
    {
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        var casoDeUso = CrearCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            Perfiles = PerfilesPruebaFlexibles(),
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Vendedores = new List<string> { Guid.NewGuid().ToString(), Guid.NewGuid().ToString() }
        };

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            casoDeUso.ConsultarDetallePorPersonaAsync(solicitud, CancellationToken.None));

        Assert.Contains("máximo un vendedor", ex.Message, StringComparison.OrdinalIgnoreCase);
        mockRepo.Verify(
            r => r.ObtenerDetalleListadoAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ConsultarDetallePorPersonaAsync_VendedorYGerente_DeberiaLanzarInvalidOperationException()
    {
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        var casoDeUso = CrearCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            Perfiles = PerfilesPruebaFlexibles(),
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Vendedores = new List<string> { Guid.NewGuid().ToString() },
            Gerentes = new List<string> { Guid.NewGuid().ToString() }
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            casoDeUso.ConsultarDetallePorPersonaAsync(solicitud, CancellationToken.None));

        mockRepo.Verify(
            r => r.ObtenerDetalleListadoAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ConsultarDetallePorPersonaAsync_UnSoloGerente_DeberiaConsultarListadoYMapear()
    {
        var filasListado = new List<IncentivosPuntosDetalleListadoFilaDto> { new() { IdVendedor = Guid.NewGuid() } };
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        mockRepo
            .Setup(r => r.ObtenerDetalleListadoAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(filasListado);
        var casoDeUso = CrearCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            Perfiles = PerfilesPruebaFlexibles(),
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Gerentes = new List<string> { Guid.NewGuid().ToString() }
        };

        var resultado = await casoDeUso.ConsultarDetallePorPersonaAsync(solicitud, CancellationToken.None);

        Assert.Single(resultado.Datos);
        Assert.Equal(filasListado[0].IdVendedor, resultado.Datos[0].IdVendedor);
        mockRepo.Verify(
            r => r.ObtenerDetalleListadoAsync(
                It.Is<ConsultarIncentivosPuntosSolicitudDto>(s =>
                    s.CompaniaId == solicitud.CompaniaId
                    && s.FechaInicio == InicioMes
                    && s.FechaFin == FinMes
                    && !s.AgruparDetalleListadoPorVendedor),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarDetallePorPersonaAsync_ListasSoloEspacios_NoCuentanComoPersonas()
    {
        var filas = new List<IncentivosPuntosDetalleListadoFilaDto> { new() };
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        mockRepo
            .Setup(r => r.ObtenerDetalleListadoAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(filas);
        var casoDeUso = CrearCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            Perfiles = PerfilesPruebaFlexibles(),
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
        var filas = Enumerable.Range(1, 4)
            .Select(i => new IncentivosPuntosDetalleListadoFilaDto
            {
                IdVendedor = Guid.Parse($"00000000-0000-0000-0000-00000000000{i}")
            })
            .ToList();
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        mockRepo
            .Setup(r => r.ObtenerDetalleListadoAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(filas);
        var casoDeUso = CrearCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            Perfiles = PerfilesPruebaFlexibles(),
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
        var casoDeUso = CrearCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            Perfiles = PerfilesPruebaFlexibles(),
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
        var casoDeUso = CrearCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            Perfiles = PerfilesPruebaFlexibles(),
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
    public async Task ConsultarDetalleListadoAsync_AgruparPorVendedor_MismoIdUnaFilaYSumaTotales()
    {
        var idV = Guid.Parse("00000000-0000-0000-0000-0000000000cc");
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        mockRepo
            .Setup(r => r.ObtenerDetalleListadoAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<IncentivosPuntosDetalleListadoFilaDto>
            {
                new()
                {
                    IdVendedor = idV,
                    TotalPuntosGanados = 2,
                    TotalPuntosDigitalizados = 1,
                    TotalPuntosReglaMotor = 1,
                    NumeroVendedores = 0,
                    Comision = 3
                },
                new()
                {
                    IdVendedor = idV,
                    TotalPuntosGanados = 4,
                    TotalPuntosDigitalizados = 0,
                    TotalPuntosReglaMotor = 2,
                    NumeroVendedores = 0,
                    Comision = 5
                }
            });
        var casoDeUso = CrearCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            Perfiles = PerfilesPruebaFlexibles(),
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            AgruparDetalleListadoPorVendedor = true
        };

        var resultado = await casoDeUso.ConsultarDetalleListadoAsync(solicitud, CancellationToken.None);

        Assert.False(resultado.EsPaginada);
        Assert.Single(resultado.Datos);
        Assert.Equal(6, resultado.Datos[0].TotalPuntosGanados);
        Assert.Equal(1, resultado.Datos[0].TotalPuntosDigitalizados);
        Assert.Equal(3, resultado.Datos[0].TotalPuntosReglaMotor);
        Assert.Equal(8, resultado.Datos[0].Comision);
    }

    [Fact]
    public async Task ConsultarDetallePorPersonaAsync_Cancelado_DeberiaLanzarOperationCanceledException()
    {
        var mockRepo = new Mock<IIncentivosPuntosConsultaRepositorio>();
        var casoDeUso = CrearCasoDeUso(mockRepo.Object);
        var solicitud = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            Perfiles = PerfilesPruebaFlexibles(),
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Vendedores = new List<string> { Guid.NewGuid().ToString() }
        };
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            casoDeUso.ConsultarDetallePorPersonaAsync(solicitud, cts.Token));

        mockRepo.Verify(
            r => r.ObtenerDetalleListadoAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
