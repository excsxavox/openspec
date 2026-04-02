using AutoMapper;
using Moq;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Repositorios;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;

using Microsoft.EntityFrameworkCore;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Mapping;

/// <summary>
/// Pruebas unitarias para <see cref="MovimientoAgenciasRepositorio"/>.
/// </summary>
public class MovimientoAgenciasRepositorioPruebasUnitarias
{
    private readonly Mock<IFabricDbContextFactory<ReportesDbContext>> _mockDbContextFactory;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<IMapper> _mockMapper;
    private readonly MovimientoAgenciasRepositorio _repositorio;

    public MovimientoAgenciasRepositorioPruebasUnitarias()
    {
        _mockDbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _mockLogger = new Mock<ILoggerPort>();
        _mockMapper = new Mock<IMapper>();
        _repositorio = new MovimientoAgenciasRepositorio(
            _mockDbContextFactory.Object,
            _mockLogger.Object,
            _mockMapper.Object);
    }

    [Fact]
    public void Constructor_ConDbContextFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new MovimientoAgenciasRepositorio(null!, _mockLogger.Object, _mockMapper.Object));

        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new MovimientoAgenciasRepositorio(_mockDbContextFactory.Object, null!, _mockMapper.Object));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConMapperNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new MovimientoAgenciasRepositorio(_mockDbContextFactory.Object, _mockLogger.Object, null!));

        Assert.Equal("mapper", ex.ParamName);
    }

    [Fact]
    public async Task ConsultarMovimientoAgenciasAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarInvalidOperationException()
    {
        var request = new ReporteMovimientoAgenciasConsultaRequest(
            FechaHasta: "13/02/2024",
            Sponsors: new List<string> { "SPONSOR-001" });

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarMovimientoAgenciasAsync(request, 1, 25, CancellationToken.None));

        // El repositorio hace throw; directamente, así que la excepción original se propaga
        Assert.Equal(excepcion, ex);

        _mockLogger.Verify(
            l => l.Error(
                "Error al consultar movimientos de agencias",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarMovimientoAgenciasParaExportarAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarInvalidOperationException()
    {
        var request = new ReporteMovimientoAgenciasExportarRequest(
            FechaHasta: "13/02/2024",
            Sponsors: new List<string> { "SPONSOR-001" });

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarMovimientoAgenciasParaExportarAsync(request, CancellationToken.None));

        // El repositorio hace throw; directamente, así que la excepción original se propaga
        Assert.Equal(excepcion, ex);
    }

    [Fact]
    public async Task ConsultarMovimientoAgenciasAsync_ConCancellationTokenCancelado_DeberiaLanzarOperationCanceledException()
    {
        var request = new ReporteMovimientoAgenciasConsultaRequest(
            FechaHasta: "13/02/2024",
            Sponsors: new List<string> { "SPONSOR-001" });

        var cancellationToken = new CancellationToken(true);

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _repositorio.ConsultarMovimientoAgenciasAsync(request, 1, 25, cancellationToken));
    }

    [Fact]
    public async Task ConsultarMovimientoAgenciasAsync_ConFiltrosVarios_AplicaFiltrosYRetornaDatosCorrectos()
    {
        // Arrange - InMemory DB setup to test the queries inside AplicarFiltrosMovimientoAgencias
        var options = new DbContextOptionsBuilder<ReportesDbContext>()
            .UseInMemoryDatabase(databaseName: "ReportesTestDb_Movimientos")
            .Options;

        using (var context = new ReportesDbContext(options))
        {
            // Seed data matching the new Entity structure
            context.MovimientosAgencias.Add(new MovimientoAgencia
            {
                IdAgencia = 72,
                NombreAgencia = "AG. ORELLANA - GUAYAQUIL",
                IdSponsor = 8,
                FechaEntrada = new DateTime(2018, 5, 7),
                FechaSalida = new DateTime(2019, 11, 9),
                NombreVendedor = "JUAN PEREZ",
                Perfil = "ANFITRIONES"
            });
            context.MovimientosAgencias.Add(new MovimientoAgencia
            {
                IdAgencia = 25,
                NombreAgencia = "SUCURSAL QUITO",
                IdSponsor = 9,
                FechaEntrada = new DateTime(2020, 1, 1),
                FechaSalida = new DateTime(2020, 12, 31),
                NombreVendedor = "MARIA ALVAREZ",
                Perfil = "ASESORES"
            });
            await context.SaveChangesAsync();
        }

        var mockFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        mockFactory.Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult(new ReportesDbContext(options)));

        // Use a real mapper to also test interaction
        var mapperConfig = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<ReporteMovimientoAgenciasMappingProfile>();
        });
        var realMapper = mapperConfig.CreateMapper();

        var repositorioLocal = new MovimientoAgenciasRepositorio(
            mockFactory.Object,
            _mockLogger.Object,
            realMapper);

        var request = new ReporteMovimientoAgenciasConsultaRequest(
            FechaHasta: "31/12/2019",
            Sponsors: new List<string> { "8", "9" },
            FechaDesde: "01/01/2018",
            Perfiles: new List<string> { "ANFITRIONES" },
            NombreUsuario: null // EF.Functions.Like is hard to mock in memory, so we skip Like on InMemory, or keep null
        )
        {
            FiltrosDinamicos = null
        };

        // Act
        var result = await repositorioLocal.ConsultarMovimientoAgenciasAsync(request, 1, 10, CancellationToken.None);

        // Assert
        Assert.Equal(1, result.TotalRegistros);
        Assert.Single(result.Datos);
        Assert.Equal("JUAN PEREZ", result.Datos[0].NombreVendedor);
        Assert.Equal("AG ORELLANA - GUAYAQUIL", result.Datos[0].Sucursal);
    }

    [Fact]
    public async Task ConsultarMovimientoAgenciasAsync_FiltrandoPorIdVendedor_RetornaRegistrosCoincidenConId()
    {
        // Arrange
        var dbName = $"ReportesTestDb_Movimientos_IdVendedor_{Guid.NewGuid()}";
        var options = new DbContextOptionsBuilder<ReportesDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;

        using (var context = new ReportesDbContext(options))
        {
            context.MovimientosAgencias.Add(new MovimientoAgencia
            {
                IdAgencia = 1,
                IdSponsor = 8,
                IdVendedor = 100,
                FechaEntrada = new DateTime(2022, 1, 1),
                NombreVendedor = "JUAN PEREZ",
                IdentificacionVendedor = "1234567890"
            });
            context.MovimientosAgencias.Add(new MovimientoAgencia
            {
                IdAgencia = 2,
                IdSponsor = 8,
                IdVendedor = 200,
                FechaEntrada = new DateTime(2022, 1, 1),
                NombreVendedor = "MARIA ALVAREZ",
                IdentificacionVendedor = "0987654321"
            });
            await context.SaveChangesAsync();
        }

        var mockFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        mockFactory.Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult(new ReportesDbContext(options)));

        var mapperConfig = new MapperConfiguration(cfg => cfg.AddProfile<ReporteMovimientoAgenciasMappingProfile>());
        var realMapper = mapperConfig.CreateMapper();
        var repo = new MovimientoAgenciasRepositorio(mockFactory.Object, _mockLogger.Object, realMapper);

        // El frontend envía el ID numérico de Affinity (ID_VENDEDOR) como string
        var request = new ReporteMovimientoAgenciasConsultaRequest(
            FechaHasta: "31/12/2025",
            Sponsors: null,
            FechaDesde: "01/01/2020",
            NombreUsuario: new List<string> { "100" });

        // Act
        var result = await repo.ConsultarMovimientoAgenciasAsync(request, 1, 10, CancellationToken.None);

        // Assert - solo debe retornar el vendedor con IdVendedor=100 (JUAN PEREZ)
        Assert.Equal(1, result.TotalRegistros);
        Assert.Equal("JUAN PEREZ", result.Datos[0].NombreVendedor);
    }

    [Fact]
    public async Task ConsultarMovimientoAgenciasAsync_FiltrandoPorMultiplesIdVendedor_RetornaRegistrosCorrectos()
    {
        // Arrange
        var dbName = $"ReportesTestDb_Movimientos_MultiId_{Guid.NewGuid()}";
        var options = new DbContextOptionsBuilder<ReportesDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;

        using (var context = new ReportesDbContext(options))
        {
            context.MovimientosAgencias.Add(new MovimientoAgencia
            {
                IdAgencia = 1,
                IdSponsor = 8,
                IdVendedor = 100,
                FechaEntrada = new DateTime(2022, 1, 1),
                NombreVendedor = "JUAN PEREZ",
                IdentificacionVendedor = "1234567890"
            });
            context.MovimientosAgencias.Add(new MovimientoAgencia
            {
                IdAgencia = 2,
                IdSponsor = 8,
                IdVendedor = 200,
                FechaEntrada = new DateTime(2022, 1, 1),
                NombreVendedor = "MARIA ALVAREZ",
                IdentificacionVendedor = "0987654321"
            });
            context.MovimientosAgencias.Add(new MovimientoAgencia
            {
                IdAgencia = 3,
                IdSponsor = 8,
                IdVendedor = 300,
                FechaEntrada = new DateTime(2022, 1, 1),
                NombreVendedor = "PEDRO GOMEZ",
                IdentificacionVendedor = "1112223334"
            });
            await context.SaveChangesAsync();
        }

        var mockFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        mockFactory.Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult(new ReportesDbContext(options)));

        var mapperConfig = new MapperConfiguration(cfg => cfg.AddProfile<ReporteMovimientoAgenciasMappingProfile>());
        var realMapper = mapperConfig.CreateMapper();
        var repo = new MovimientoAgenciasRepositorio(mockFactory.Object, _mockLogger.Object, realMapper);

        // El frontend envía lista de IDs numéricos de Affinity (puede ser uno o varios)
        var request = new ReporteMovimientoAgenciasConsultaRequest(
            FechaHasta: "31/12/2025",
            Sponsors: null,
            FechaDesde: "01/01/2020",
            NombreUsuario: new List<string> { "200", "300" });

        // Act
        var result = await repo.ConsultarMovimientoAgenciasAsync(request, 1, 10, CancellationToken.None);

        // Assert - debe retornar los 2 vendedores con IdVendedor 200 y 300
        Assert.Equal(2, result.TotalRegistros);
        Assert.Contains(result.Datos, d => d.NombreVendedor == "MARIA ALVAREZ");
        Assert.Contains(result.Datos, d => d.NombreVendedor == "PEDRO GOMEZ");
    }

    [Fact]
    public async Task ConsultarMovimientoAgenciasAsync_ConNombreUsuarioVacio_NoFiltrarPorNombre()
    {
        // Arrange
        var dbName = $"ReportesTestDb_Movimientos_VacioNombre_{Guid.NewGuid()}";
        var options = new DbContextOptionsBuilder<ReportesDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;

        using (var context = new ReportesDbContext(options))
        {
            context.MovimientosAgencias.Add(new MovimientoAgencia
            {
                IdAgencia = 1,
                IdSponsor = 8,
                FechaEntrada = new DateTime(2022, 1, 1),
                NombreVendedor = "JUAN PEREZ"
            });
            await context.SaveChangesAsync();
        }

        var mockFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        mockFactory.Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult(new ReportesDbContext(options)));

        var mapperConfig = new MapperConfiguration(cfg => cfg.AddProfile<ReporteMovimientoAgenciasMappingProfile>());
        var realMapper = mapperConfig.CreateMapper();
        var repo = new MovimientoAgenciasRepositorio(mockFactory.Object, _mockLogger.Object, realMapper);

        var request = new ReporteMovimientoAgenciasConsultaRequest(
            FechaHasta: "31/12/2025",
            FechaDesde: "01/01/2020",
            NombreUsuario: new List<string> { "   " }); // espacios en blanco = se ignora

        // Act
        var result = await repo.ConsultarMovimientoAgenciasAsync(request, 1, 10, CancellationToken.None);

        // Assert - sin filtro de nombre, retorna todos
        Assert.Equal(1, result.TotalRegistros);
    }
    [Fact]
    public async Task ConsultarMovimientoAgenciasAsync_ConSeleccionadoTodos_DeberiaIgnorarFiltrosCorrespondientes()
    {
        // Arrange
        var dbName = $"ReportesTestDb_Movimientos_Todos_{Guid.NewGuid()}";
        var options = new DbContextOptionsBuilder<ReportesDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;

        using (var context = new ReportesDbContext(options))
        {
            context.MovimientosAgencias.Add(new MovimientoAgencia
            {
                IdAgencia = 1,
                IdSponsor = 8,
                Perfil = "PERFIL1",
                IdVendedor = 100,
                FechaEntrada = new DateTime(2022, 1, 1)
            });
            context.MovimientosAgencias.Add(new MovimientoAgencia
            {
                IdAgencia = 2,
                IdSponsor = 9,
                Perfil = "PERFIL2",
                IdVendedor = 200,
                FechaEntrada = new DateTime(2022, 1, 1)
            });
            await context.SaveChangesAsync();
        }

        var mockFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        mockFactory.Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult(new ReportesDbContext(options)));

        var repo = new MovimientoAgenciasRepositorio(mockFactory.Object, _mockLogger.Object, _mockMapper.Object);

        var request = new ReporteMovimientoAgenciasConsultaRequest(
            FechaHasta: "31/12/2025",
            FechaDesde: "01/01/2020",
            Sponsors: new List<string> { "99" },
            Perfiles: new List<string> { "OTRO_PERFIL" },
            NombreUsuario: new List<string> { "999" }
        )
        {
            SeleccionadoTodos = new List<string> { "perfiles", "sponsor", "usuarios" }
        };

        // Act
        var result = await repo.ConsultarMovimientoAgenciasAsync(request, 1, 10, CancellationToken.None);

        // Assert - Debería retornar los 2 registros a pesar de que los filtros no coinciden
        Assert.Equal(2, result.TotalRegistros);
    }

    [Fact]
    public async Task ConsultarMovimientoAgenciasAsync_SinFechaDesde_AplicaSoloFiltroHasta()
    {
        // Arrange
        var dbName = $"ReportesTestDb_Movimientos_SinDesde_{Guid.NewGuid()}";
        var options = new DbContextOptionsBuilder<ReportesDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;

        using (var context = new ReportesDbContext(options))
        {
            context.MovimientosAgencias.Add(new MovimientoAgencia
            {
                IdAgencia = 1,
                FechaEntrada = new DateTime(2020, 1, 1)
            });
            context.MovimientosAgencias.Add(new MovimientoAgencia
            {
                IdAgencia = 2,
                FechaEntrada = new DateTime(2025, 1, 1) // Fuera del rango hasta
            });
            await context.SaveChangesAsync();
        }

        var mockFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        mockFactory.Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult(new ReportesDbContext(options)));

        var repo = new MovimientoAgenciasRepositorio(mockFactory.Object, _mockLogger.Object, _mockMapper.Object);

        var request = new ReporteMovimientoAgenciasConsultaRequest(
            FechaHasta: "31/12/2024",
            FechaDesde: null
        );

        // Act
        var result = await repo.ConsultarMovimientoAgenciasAsync(request, 1, 10, CancellationToken.None);

        // Assert
        Assert.Equal(1, result.TotalRegistros);
    }

    [Fact]
    public async Task ConsultarMovimientoAgenciasParaExportarAsync_ConDatos_DeberiaRetornarMismoConteoQueConsultaPaginada()
    {
        var dbName = $"ReportesTestDb_Movimientos_Export_{Guid.NewGuid()}";
        var options = new DbContextOptionsBuilder<ReportesDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;

        await using (var context = new ReportesDbContext(options))
        {
            context.MovimientosAgencias.Add(new MovimientoAgencia
            {
                IdAgencia = 72,
                NombreAgencia = "AG. ORELLANA - GUAYAQUIL",
                IdSponsor = 8,
                FechaEntrada = new DateTime(2018, 5, 7),
                FechaSalida = new DateTime(2019, 11, 9),
                NombreVendedor = "JUAN PEREZ",
                Perfil = "ANFITRIONES"
            });
            context.MovimientosAgencias.Add(new MovimientoAgencia
            {
                IdAgencia = 25,
                NombreAgencia = "SUCURSAL QUITO",
                IdSponsor = 8,
                FechaEntrada = new DateTime(2018, 6, 1),
                FechaSalida = new DateTime(2019, 10, 1),
                NombreVendedor = "MARIA ALVAREZ",
                Perfil = "ANFITRIONES"
            });
            await context.SaveChangesAsync();
        }

        var mockFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        mockFactory.Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult(new ReportesDbContext(options)));

        var mapperConfig = new MapperConfiguration(cfg => cfg.AddProfile<ReporteMovimientoAgenciasMappingProfile>());
        var realMapper = mapperConfig.CreateMapper();
        var repositorioLocal = new MovimientoAgenciasRepositorio(mockFactory.Object, _mockLogger.Object, realMapper);

        var request = new ReporteMovimientoAgenciasConsultaRequest(
            FechaHasta: "31/12/2019",
            Sponsors: new List<string> { "8" },
            FechaDesde: "01/01/2018",
            Perfiles: new List<string> { "ANFITRIONES" });

        var paginado = await repositorioLocal.ConsultarMovimientoAgenciasAsync(request, 1, 10, CancellationToken.None);
        var exportRequest = new ReporteMovimientoAgenciasExportarRequest(
            FechaHasta: "31/12/2019",
            Sponsors: new List<string> { "8" },
            FechaDesde: "01/01/2018",
            Perfiles: new List<string> { "ANFITRIONES" });
        var export = await repositorioLocal.ConsultarMovimientoAgenciasParaExportarAsync(exportRequest, CancellationToken.None);

        Assert.Equal(paginado.TotalRegistros, export.Count);
        Assert.Equal(2, export.Count);
        Assert.Contains(export, x => x.NombreVendedor == "JUAN PEREZ");
        Assert.Contains(export, x => x.NombreVendedor == "MARIA ALVAREZ");
    }

    [Fact]
    public async Task ConsultarMovimientoAgenciasParaExportarAsync_SinCoincidencias_DeberiaRetornarListaVacia()
    {
        var dbName = $"ReportesTestDb_Movimientos_ExportVacio_{Guid.NewGuid()}";
        var options = new DbContextOptionsBuilder<ReportesDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;

        await using (var context = new ReportesDbContext(options))
        {
            context.MovimientosAgencias.Add(new MovimientoAgencia
            {
                IdAgencia = 1,
                IdSponsor = 99,
                FechaEntrada = new DateTime(2022, 1, 1),
                NombreVendedor = "SIN FILTRO"
            });
            await context.SaveChangesAsync();
        }

        var mockFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        mockFactory.Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult(new ReportesDbContext(options)));

        var mapperConfig = new MapperConfiguration(cfg => cfg.AddProfile<ReporteMovimientoAgenciasMappingProfile>());
        var realMapper = mapperConfig.CreateMapper();
        var repo = new MovimientoAgenciasRepositorio(mockFactory.Object, _mockLogger.Object, realMapper);

        var export = await repo.ConsultarMovimientoAgenciasParaExportarAsync(
            new ReporteMovimientoAgenciasExportarRequest(
                FechaHasta: "31/12/2025",
                Sponsors: new List<string> { "8" },
                FechaDesde: "01/01/2020"),
            CancellationToken.None);

        Assert.Empty(export);
    }
}
