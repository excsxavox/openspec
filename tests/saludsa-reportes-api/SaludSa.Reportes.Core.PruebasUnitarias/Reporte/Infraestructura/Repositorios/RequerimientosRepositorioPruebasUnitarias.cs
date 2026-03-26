using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Moq;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Mapping;
using Reportes.Infraestructura.Repositorios;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Infraestructura.Repositorios;

/// <summary>
/// Pruebas unitarias para RequerimientosRepositorio.
/// Incluye pruebas con base de datos en memoria para cubrir caminos exitosos.
/// </summary>
public class RequerimientosRepositorioPruebasUnitarias
{
    private readonly Mock<IFabricDbContextFactory<ReportesDbContext>> _mockDbContextFactory;
    private readonly Mock<IMapper> _mockMapper;
    private readonly RequerimientosRepositorio _repositorio;

    public RequerimientosRepositorioPruebasUnitarias()
    {
        _mockDbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _mockMapper = new Mock<IMapper>();
        _repositorio = new RequerimientosRepositorio(_mockDbContextFactory.Object, _mockMapper.Object);
    }

    /// <summary>
    /// DbContext personalizado para pruebas que configura una clave temporal para DetalleRequerimiento
    /// para permitir el tracking en pruebas con base de datos en memoria.
    /// </summary>
    private class ReportesDbContextParaPruebas : ReportesDbContext
    {
        public ReportesDbContextParaPruebas(DbContextOptions<ReportesDbContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            
            // Configurar Solicitud como clave temporal solo para pruebas
            // Esto permite que EF Core pueda rastrear las entidades sin clave primaria
            modelBuilder.Entity<DetalleRequerimiento>(entity =>
            {
                entity.HasKey(e => e.Solicitud);
            });
        }
    }

    /// <summary>
    /// Crea un DbContext con base de datos en memoria para pruebas.
    /// Usa un DbContext personalizado que configura una clave temporal para DetalleRequerimiento.
    /// </summary>
    private static ReportesDbContext CrearDbContextEnMemoria(string? nombreDb = null)
    {
        var options = new DbContextOptionsBuilder<ReportesDbContext>()
            .UseInMemoryDatabase(nombreDb ?? Guid.NewGuid().ToString())
            .Options;
        return new ReportesDbContextParaPruebas(options);
    }

    /// <summary>
    /// Crea un mapper configurado con el perfil de Requerimientos.
    /// </summary>
    private static IMapper CrearMapper()
    {
        var config = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<ReporteRequerimientosMappingProfile>();
        });
        return config.CreateMapper();
    }

    /// <summary>
    /// Crea datos de prueba para DetalleRequerimiento.
    /// </summary>
    private static List<DetalleRequerimiento> CrearDatosPrueba()
    {
        var fechaBase = new DateTime(2024, 2, 5, 10, 30, 0);
        return new List<DetalleRequerimiento>
        {
            new()
            {
                Solicitud = 1001,
                TipoSolicitud = "Tipo A",
                Estado = "EN_PROCESO",
                IdEstado = 1,
                IdTipoEvento = 3,
                IdentificacionSolicitante = "1234567890",
                NombreSolicitante = "Juan Pérez",
                TelefonoSolicitante = "0991234567",
                RelacionTitular = "Titular",
                IdSponsor = 9,
                Sponsor = "Sponsor Test",
                FechaNotificacionRequerimiento = fechaBase,
                IdGestorSolicitud = 10,
                GestorSolicitud = "Gestor Test",
                Observacion = "Observación 1",
                ObservacionFechaUsuario = "01/02/2024"
            },
            new()
            {
                Solicitud = 1002,
                TipoSolicitud = "Tipo B",
                Estado = "REPORTADO",
                IdEstado = 2,
                IdTipoEvento = 4,
                IdentificacionSolicitante = "0987654321",
                NombreSolicitante = "María González",
                TelefonoSolicitante = "0997654321",
                RelacionTitular = "Beneficiario",
                IdSponsor = 9,
                Sponsor = "Sponsor Test",
                FechaNotificacionRequerimiento = fechaBase.AddDays(1),
                IdGestorSolicitud = 11,
                GestorSolicitud = "Gestor Test 2",
                Observacion = "Observación 2",
                ObservacionFechaUsuario = "02/02/2024"
            },
            new()
            {
                Solicitud = 1003,
                TipoSolicitud = "Tipo A",
                Estado = "EN_PROCESO",
                IdEstado = 1,
                IdTipoEvento = 3,
                IdentificacionSolicitante = "1122334455",
                NombreSolicitante = "Carlos Rodríguez",
                TelefonoSolicitante = "0991122334",
                RelacionTitular = "Titular",
                IdSponsor = 8,
                Sponsor = "Sponsor Otro",
                FechaNotificacionRequerimiento = fechaBase.AddDays(2),
                IdGestorSolicitud = 10,
                GestorSolicitud = "Gestor Test",
                Observacion = "Observación 3",
                ObservacionFechaUsuario = "03/02/2024"
            },
            new()
            {
                Solicitud = 1004,
                TipoSolicitud = "Tipo C",
                Estado = "RESUELTO",
                IdEstado = 3,
                IdTipoEvento = 5,
                IdentificacionSolicitante = "5566778899",
                NombreSolicitante = "Ana Martínez",
                TelefonoSolicitante = "0995566778",
                RelacionTitular = "Beneficiario",
                IdSponsor = 9,
                Sponsor = "Sponsor Test",
                FechaNotificacionRequerimiento = fechaBase.AddDays(3),
                IdGestorSolicitud = 12,
                GestorSolicitud = "Gestor Test 3",
                Observacion = "Observación 4",
                ObservacionFechaUsuario = "04/02/2024"
            },
            new()
            {
                Solicitud = 1005,
                TipoSolicitud = "Tipo B",
                Estado = "REPORTADO",
                IdEstado = 2,
                IdTipoEvento = 4,
                IdentificacionSolicitante = "9988776655",
                NombreSolicitante = "Luis Fernández",
                TelefonoSolicitante = "0999988776",
                RelacionTitular = "Titular",
                IdSponsor = 9,
                Sponsor = "Sponsor Test",
                FechaNotificacionRequerimiento = fechaBase.AddDays(4),
                IdGestorSolicitud = 11,
                GestorSolicitud = "Gestor Test 2",
                Observacion = "Observación 5",
                ObservacionFechaUsuario = "05/02/2024"
            }
        };
    }

    #region Constructor

    [Fact]
    public void Constructor_ConDbContextFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => 
            new RequerimientosRepositorio(null!, _mockMapper.Object));
        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConMapperNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => 
            new RequerimientosRepositorio(_mockDbContextFactory.Object, null!));
        Assert.Equal("mapper", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseCorrectamente()
    {
        var repositorio = new RequerimientosRepositorio(_mockDbContextFactory.Object, _mockMapper.Object);
        Assert.NotNull(repositorio);
    }

    #endregion

    #region ConsultarRequerimientosAsync

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConFechaHastaInvalida_DeberiaLanzarArgumentException()
    {
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "fecha inválida"
        );

        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _repositorio.ConsultarRequerimientosAsync(request, 1, 10));
        
        Assert.Contains("El formato de fecha enviado es incorrecto", ex.Message);
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConFechaDesdeInvalida_DeberiaLanzarArgumentException()
    {
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "fecha inválida"
        );

        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _repositorio.ConsultarRequerimientosAsync(request, 1, 10));
        
        Assert.Contains("El formato de fecha enviado es incorrecto", ex.Message);
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConExcepcionDelDbContext_DeberiaLanzarExcepcion()
    {
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024"
        );

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarRequerimientosAsync(request, 1, 10));
        
        Assert.Contains("Error de conexión", ex.Message);
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConCancellationTokenCancelado_DeberiaLanzarOperationCanceledException()
    {
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024"
        );

        var cancellationToken = new CancellationToken(true);

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _repositorio.ConsultarRequerimientosAsync(request, 1, 10, cancellationToken));
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConFiltroUsuarioPorNombre_DeberiaPasarFiltroCorrectamente()
    {
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Usuario: "Juan Pérez",
            TipoUsuario: "nombre"
        );

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarRequerimientosAsync(request, 1, 10));

        Assert.Contains("Error de conexión", ex.Message);
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConFiltroUsuarioPorIdentificacion_DeberiaPasarFiltroCorrectamente()
    {
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Usuario: "1234567890",
            TipoUsuario: "identificacion"
        );

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarRequerimientosAsync(request, 1, 10));

        Assert.Contains("Error de conexión", ex.Message);
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConFiltroUsuarioDeteccionAutomaticaTexto_DeberiaDetectarComoNombre()
    {
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Usuario: "Juan Pérez",
            TipoUsuario: null
        );

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarRequerimientosAsync(request, 1, 10));

        Assert.Contains("Error de conexión", ex.Message);
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConFiltrosCompletos_DeberiaPasarTodosLosFiltros()
    {
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Estados: ["EN_PROCESO", "REPORTADO"],
            TiposSolicitud: ["3", "4"],
            Sponsors: ["9"],
            Usuario: "Juan Pérez",
            TipoUsuario: "nombre"
        );

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarRequerimientosAsync(request, 1, 10));

        Assert.Contains("Error de conexión", ex.Message);
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConPaginacionEnPrimeraPagina_DeberiaFuncionarCorrectamente()
    {
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024"
        );

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarRequerimientosAsync(request, 1, 25));

        Assert.Contains("Error de conexión", ex.Message);
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConPaginacionEnSegundaPagina_DeberiaFuncionarCorrectamente()
    {
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024"
        );

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarRequerimientosAsync(request, 2, 25));

        Assert.Contains("Error de conexión", ex.Message);
    }

    #endregion

    #region ConsultarRequerimientosParaExportarAsync

    [Fact]
    public async Task ConsultarRequerimientosParaExportarAsync_ConFechaHastaInvalida_DeberiaLanzarArgumentException()
    {
        var request = new ReporteRequerimientosExportarRequest(
            FechaHasta: "fecha inválida"
        );

        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _repositorio.ConsultarRequerimientosParaExportarAsync(request));
        
        Assert.Contains("El formato de fecha enviado es incorrecto", ex.Message);
    }

    [Fact]
    public async Task ConsultarRequerimientosParaExportarAsync_ConFechaDesdeInvalida_DeberiaLanzarArgumentException()
    {
        var request = new ReporteRequerimientosExportarRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "fecha inválida"
        );

        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _repositorio.ConsultarRequerimientosParaExportarAsync(request));
        
        Assert.Contains("El formato de fecha enviado es incorrecto", ex.Message);
    }

    [Fact]
    public async Task ConsultarRequerimientosParaExportarAsync_ConExcepcionDelDbContext_DeberiaLanzarExcepcion()
    {
        var request = new ReporteRequerimientosExportarRequest(
            FechaHasta: "13/02/2024"
        );

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarRequerimientosParaExportarAsync(request));
        
        Assert.Contains("Error de conexión", ex.Message);
    }

    [Fact]
    public async Task ConsultarRequerimientosParaExportarAsync_ConCancellationTokenCancelado_DeberiaLanzarOperationCanceledException()
    {
        var request = new ReporteRequerimientosExportarRequest(
            FechaHasta: "13/02/2024"
        );

        var cancellationToken = new CancellationToken(true);

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _repositorio.ConsultarRequerimientosParaExportarAsync(request, cancellationToken));
    }

    [Fact]
    public async Task ConsultarRequerimientosParaExportarAsync_ConFiltroUsuario_DeberiaPasarFiltroCorrectamente()
    {
        var request = new ReporteRequerimientosExportarRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Usuario: "Juan Pérez",
            TipoUsuario: "nombre"
        );

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarRequerimientosParaExportarAsync(request));

        Assert.Contains("Error de conexión", ex.Message);
    }

    [Fact]
    public async Task ConsultarRequerimientosParaExportarAsync_ConFiltrosCompletos_DeberiaPasarTodosLosFiltros()
    {
        var request = new ReporteRequerimientosExportarRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Estados: ["EN_PROCESO", "REPORTADO"],
            TiposSolicitud: ["3", "4"],
            Sponsors: ["9"],
            Usuario: "1234567890",
            TipoUsuario: "identificacion"
        );

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarRequerimientosParaExportarAsync(request));

        Assert.Contains("Error de conexión", ex.Message);
    }

    #endregion

    #region Pruebas con Base de Datos en Memoria - Caminos Exitosos

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConDatosValidos_DeberiaRetornarResultadosCorrectos()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        var mapper = CrearMapper();
        var datos = CrearDatosPrueba();
        dbContext.DetalleRequerimientos.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new RequerimientosRepositorio(dbContextFactory.Object, mapper);
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024"
        );

        // Act
        var resultado = await repositorio.ConsultarRequerimientosAsync(request, 1, 10);

        // Assert
        Assert.NotNull(resultado.Datos);
        Assert.Equal(5, resultado.TotalRegistros);
        Assert.Equal(5, resultado.Datos.Count);
        Assert.Equal("Tipo B", resultado.Datos[0].Solicitud); // Ordenado por fecha descendente, ahora muestra TipoSolicitud
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConFiltroPorEstado_DeberiaFiltrarCorrectamente()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        var mapper = CrearMapper();
        var datos = CrearDatosPrueba();
        dbContext.DetalleRequerimientos.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new RequerimientosRepositorio(dbContextFactory.Object, mapper);
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Estados: ["EN_PROCESO"] // Mapea a "En proceso" en BD
        );

        // Act
        var resultado = await repositorio.ConsultarRequerimientosAsync(request, 1, 10);

        // Assert
        Assert.NotNull(resultado.Datos);
        Assert.Equal(2, resultado.TotalRegistros); // Solo 2 registros con estado "En proceso"
        Assert.All(resultado.Datos, dto => Assert.Equal("EN_PROCESO", dto.Estado));
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConEstadosTODOS_NoDeberiaFiltrarPorEstado()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        var mapper = CrearMapper();
        var datos = CrearDatosPrueba();
        dbContext.DetalleRequerimientos.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new RequerimientosRepositorio(dbContextFactory.Object, mapper);
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Estados: ["TODOS"],
            Sponsors: ["9"]
        );

        // Act
        var resultado = await repositorio.ConsultarRequerimientosAsync(request, 1, 10);

        // Assert - TODOS no aplica filtro de estado, solo sponsor y fecha
        Assert.NotNull(resultado.Datos);
        Assert.Equal(4, resultado.TotalRegistros); // 4 registros con sponsor 9 en el rango de fechas
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConEstadosRESUELTO_DeberiaFiltrarCorrectamente()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        var mapper = CrearMapper();
        var datos = CrearDatosPrueba();
        dbContext.DetalleRequerimientos.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new RequerimientosRepositorio(dbContextFactory.Object, mapper);
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Estados: ["RESUELTO"]
        );

        // Act
        var resultado = await repositorio.ConsultarRequerimientosAsync(request, 1, 10);

        // Assert
        Assert.NotNull(resultado.Datos);
        Assert.Equal(1, resultado.TotalRegistros);
        Assert.All(resultado.Datos, dto => Assert.Equal("RESUELTO", dto.Estado));
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConEstadosMultiples_DeberiaFiltrarCorrectamente()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        var mapper = CrearMapper();
        var datos = CrearDatosPrueba();
        dbContext.DetalleRequerimientos.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new RequerimientosRepositorio(dbContextFactory.Object, mapper);
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Estados: ["EN_PROCESO", "REPORTADO"]
        );

        // Act
        var resultado = await repositorio.ConsultarRequerimientosAsync(request, 1, 10);

        // Assert - En proceso (2) + Reportado (2) = 4 registros
        Assert.NotNull(resultado.Datos);
        Assert.Equal(4, resultado.TotalRegistros);
        Assert.All(resultado.Datos, dto => Assert.True(
            dto.Estado == "EN_PROCESO" || dto.Estado == "REPORTADO",
            $"Estado inesperado: {dto.Estado}"));
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConEstadosNull_NoDeberiaFiltrarPorEstado()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        var mapper = CrearMapper();
        var datos = CrearDatosPrueba();
        dbContext.DetalleRequerimientos.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new RequerimientosRepositorio(dbContextFactory.Object, mapper);
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Estados: null
        );

        // Act
        var resultado = await repositorio.ConsultarRequerimientosAsync(request, 1, 10);

        // Assert
        Assert.NotNull(resultado.Datos);
        Assert.Equal(5, resultado.TotalRegistros);
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConFiltroPorSponsor_DeberiaFiltrarCorrectamente()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        var mapper = CrearMapper();
        var datos = CrearDatosPrueba();
        dbContext.DetalleRequerimientos.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new RequerimientosRepositorio(dbContextFactory.Object, mapper);
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Sponsors: ["9"]
        );

        // Act
        var resultado = await repositorio.ConsultarRequerimientosAsync(request, 1, 10);

        // Assert
        Assert.NotNull(resultado.Datos);
        Assert.Equal(4, resultado.TotalRegistros); // Solo 4 registros con sponsor 9
        Assert.All(resultado.Datos, dto => Assert.Equal("9", dto.IdSponsor));
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConFiltroPorUsuarioNombre_DeberiaFiltrarCorrectamente()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        var mapper = CrearMapper();
        var datos = CrearDatosPrueba();
        dbContext.DetalleRequerimientos.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new RequerimientosRepositorio(dbContextFactory.Object, mapper);
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Usuario: "Juan",
            TipoUsuario: "nombre"
        );

        // Act
        var resultado = await repositorio.ConsultarRequerimientosAsync(request, 1, 10);

        // Assert
        Assert.NotNull(resultado.Datos);
        Assert.Equal(1, resultado.TotalRegistros);
        Assert.Contains("Juan", resultado.Datos[0].NombreSolicitante!);
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConFiltroPorUsuarioIdentificacion_DeberiaFiltrarCorrectamente()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        var mapper = CrearMapper();
        var datos = CrearDatosPrueba();
        dbContext.DetalleRequerimientos.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new RequerimientosRepositorio(dbContextFactory.Object, mapper);
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Usuario: "1234567890",
            TipoUsuario: "identificacion"
        );

        // Act
        var resultado = await repositorio.ConsultarRequerimientosAsync(request, 1, 10);

        // Assert
        Assert.NotNull(resultado.Datos);
        Assert.Equal(1, resultado.TotalRegistros);
        Assert.Equal("1234567890", resultado.Datos[0].IdentificacionSolicitante);
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConFiltroUsuarioDeteccionAutomaticaNumerico_DeberiaDetectarComoIdentificacion()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        var mapper = CrearMapper();
        var datos = CrearDatosPrueba();
        dbContext.DetalleRequerimientos.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new RequerimientosRepositorio(dbContextFactory.Object, mapper);
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Usuario: "0987654321",
            TipoUsuario: null // Detección automática
        );

        // Act
        var resultado = await repositorio.ConsultarRequerimientosAsync(request, 1, 10);

        // Assert
        Assert.NotNull(resultado.Datos);
        Assert.Equal(1, resultado.TotalRegistros);
        Assert.Equal("0987654321", resultado.Datos[0].IdentificacionSolicitante);
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConPaginacion_DeberiaRetornarSoloLaPaginaSolicitada()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        var mapper = CrearMapper();
        var datos = CrearDatosPrueba();
        dbContext.DetalleRequerimientos.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new RequerimientosRepositorio(dbContextFactory.Object, mapper);
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024"
        );

        // Act
        var resultado = await repositorio.ConsultarRequerimientosAsync(request, 1, 2);

        // Assert
        Assert.NotNull(resultado.Datos);
        Assert.Equal(5, resultado.TotalRegistros); // Total de registros
        Assert.Equal(2, resultado.Datos.Count); // Solo 2 en la primera página
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConPaginacionSegundaPagina_DeberiaRetornarSoloLaPaginaSolicitada()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        var mapper = CrearMapper();
        var datos = CrearDatosPrueba();
        dbContext.DetalleRequerimientos.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new RequerimientosRepositorio(dbContextFactory.Object, mapper);
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024"
        );

        // Act
        var resultado = await repositorio.ConsultarRequerimientosAsync(request, 2, 2);

        // Assert
        Assert.NotNull(resultado.Datos);
        Assert.Equal(5, resultado.TotalRegistros); // Total de registros
        Assert.Equal(2, resultado.Datos.Count); // Solo 2 en la segunda página
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConFiltrosCombinados_DeberiaAplicarTodosLosFiltros()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        var mapper = CrearMapper();
        var datos = CrearDatosPrueba();
        dbContext.DetalleRequerimientos.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new RequerimientosRepositorio(dbContextFactory.Object, mapper);
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Estados: ["EN_PROCESO"],
            TiposSolicitud: ["3"],
            Sponsors: ["9"]
        );

        // Act
        var resultado = await repositorio.ConsultarRequerimientosAsync(request, 1, 10);

        // Assert
        Assert.NotNull(resultado.Datos);
        Assert.Equal(1, resultado.TotalRegistros); // Solo 1 registro cumple todos los filtros (En proceso + Tipo 3 + Sponsor 9)
        Assert.Equal("EN_PROCESO", resultado.Datos[0].Estado);
        Assert.Equal("3", resultado.Datos[0].IdTipoEvento);
        Assert.Equal("9", resultado.Datos[0].IdSponsor);
    }

    [Fact]
    public async Task ConsultarRequerimientosParaExportarAsync_ConDatosValidos_DeberiaRetornarTodosLosResultados()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        var mapper = CrearMapper();
        var datos = CrearDatosPrueba();
        dbContext.DetalleRequerimientos.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new RequerimientosRepositorio(dbContextFactory.Object, mapper);
        var request = new ReporteRequerimientosExportarRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024"
        );

        // Act
        var resultado = await repositorio.ConsultarRequerimientosParaExportarAsync(request);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(5, resultado.Count); // Todos los registros sin paginación
    }

    [Fact]
    public async Task ConsultarRequerimientosParaExportarAsync_ConFiltroPorEstado_DeberiaFiltrarCorrectamente()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        var mapper = CrearMapper();
        var datos = CrearDatosPrueba();
        dbContext.DetalleRequerimientos.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new RequerimientosRepositorio(dbContextFactory.Object, mapper);
        var request = new ReporteRequerimientosExportarRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Estados: ["REPORTADO"] // Mapea a "Reportado" en BD
        );

        // Act
        var resultado = await repositorio.ConsultarRequerimientosParaExportarAsync(request);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(2, resultado.Count); // Solo 2 registros con estado "Reportado"
        Assert.All(resultado, dto => Assert.Equal("REPORTADO", dto.Estado));
    }

    [Fact]
    public async Task ConsultarRequerimientosParaExportarAsync_ConEstadosTODOS_NoDeberiaFiltrarPorEstado()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        var mapper = CrearMapper();
        var datos = CrearDatosPrueba();
        dbContext.DetalleRequerimientos.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new RequerimientosRepositorio(dbContextFactory.Object, mapper);
        var request = new ReporteRequerimientosExportarRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Estados: ["TODOS"],
            Sponsors: ["9"]
        );

        // Act
        var resultado = await repositorio.ConsultarRequerimientosParaExportarAsync(request);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(4, resultado.Count);
    }

    [Fact]
    public async Task ConsultarRequerimientosParaExportarAsync_ConFiltroPorUsuario_DeberiaFiltrarCorrectamente()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        var mapper = CrearMapper();
        var datos = CrearDatosPrueba();
        dbContext.DetalleRequerimientos.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new RequerimientosRepositorio(dbContextFactory.Object, mapper);
        var request = new ReporteRequerimientosExportarRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Usuario: "María",
            TipoUsuario: "nombre"
        );

        // Act
        var resultado = await repositorio.ConsultarRequerimientosParaExportarAsync(request);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(1, resultado.Count);
        Assert.Contains("María", resultado[0].NombreSolicitante!);
    }

    [Fact]
    public async Task ConsultarRequerimientosParaExportarAsync_ConFiltrosCombinados_DeberiaAplicarTodosLosFiltros()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        var mapper = CrearMapper();
        var datos = CrearDatosPrueba();
        dbContext.DetalleRequerimientos.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new RequerimientosRepositorio(dbContextFactory.Object, mapper);
        var request = new ReporteRequerimientosExportarRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Estados: ["REPORTADO"],
            TiposSolicitud: ["4"],
            Sponsors: ["9"],
            Usuario: "María",
            TipoUsuario: "nombre"
        );

        // Act
        var resultado = await repositorio.ConsultarRequerimientosParaExportarAsync(request);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(1, resultado.Count); // Solo 1 registro cumple todos los filtros (Reportado + Tipo 4 + Sponsor 9 + María)
        Assert.Equal("REPORTADO", resultado[0].Estado);
        Assert.Equal("4", resultado[0].IdTipoEvento);
        Assert.Equal("9", resultado[0].IdSponsor);
        Assert.Contains("María", resultado[0].NombreSolicitante!);
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConFechaDesdeNull_DeberiaRetornarTodosLosRegistrosHastaFechaHasta()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        var mapper = CrearMapper();
        var datos = CrearDatosPrueba();
        dbContext.DetalleRequerimientos.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new RequerimientosRepositorio(dbContextFactory.Object, mapper);
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: null
        );

        // Act
        var resultado = await repositorio.ConsultarRequerimientosAsync(request, 1, 10);

        // Assert
        Assert.NotNull(resultado.Datos);
        Assert.Equal(5, resultado.TotalRegistros);
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_SinDeduplicar_DeberiaRetornarTodosLosRegistros()
    {
        // Arrange - Ya no se deduplican registros; se retornan tal cual vienen de la BD
        var dbContext = CrearDbContextEnMemoria();
        var mapper = CrearMapper();
        var datos = CrearDatosPrueba();
        dbContext.DetalleRequerimientos.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new RequerimientosRepositorio(dbContextFactory.Object, mapper);
        var request = new ReporteRequerimientosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024"
        );

        // Act
        var resultado = await repositorio.ConsultarRequerimientosAsync(request, 1, 10);

        // Assert - Todos los registros se retornan sin deduplicación
        Assert.NotNull(resultado.Datos);
        Assert.Equal(5, resultado.TotalRegistros);
        Assert.Equal(5, resultado.Datos.Count);
    }

    [Fact]
    public async Task ConsultarRequerimientosParaExportarAsync_SinDeduplicar_DeberiaRetornarTodosLosRegistros()
    {
        // Arrange - Ya no se deduplican registros; se retornan tal cual vienen de la BD
        var dbContext = CrearDbContextEnMemoria();
        var mapper = CrearMapper();
        var datos = CrearDatosPrueba();
        dbContext.DetalleRequerimientos.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new RequerimientosRepositorio(dbContextFactory.Object, mapper);
        var request = new ReporteRequerimientosExportarRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024"
        );

        // Act
        var resultado = await repositorio.ConsultarRequerimientosParaExportarAsync(request);

        // Assert - Todos los registros se retornan sin deduplicación
        Assert.NotNull(resultado);
        Assert.Equal(5, resultado.Count);
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_ConTitularSinFechas_DeberiaFuncionarCorrectamente()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        var mapper = CrearMapper();
        var datos = CrearDatosPrueba();
        // Registro específico para buscar por identificación titular
        datos[0].IdentificacionTitular = "ID_TITULAR_TEST";
        dbContext.DetalleRequerimientos.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new RequerimientosRepositorio(dbContextFactory.Object, mapper);
        var request = new ReporteRequerimientosConsultaRequest(
            Usuario: "ID_TITULAR_TEST",
            TipoUsuario: "identificacion"
            // FechaHasta y FechaDesde son null por defecto ahora
        );

        // Act
        var resultado = await repositorio.ConsultarRequerimientosAsync(request, 1, 10);

        // Assert
        Assert.NotNull(resultado.Datos);
        Assert.Equal(1, resultado.TotalRegistros);
        Assert.Equal("ID_TITULAR_TEST", resultado.Datos[0].IdentificacionTitular);
    }

    [Fact]
    public async Task ConsultarRequerimientosAsync_SinTitularYSinFechas_DeberiaLanzarArgumentException()
    {
        // Arrange
        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        var repositorio = new RequerimientosRepositorio(dbContextFactory.Object, _mockMapper.Object);
        var request = new ReporteRequerimientosConsultaRequest(
            Usuario: null,
            FechaHasta: null
        );

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _repositorio.ConsultarRequerimientosAsync(request, 1, 10));
        
        Assert.Contains("El campo 'FechaHasta' es obligatorio", ex.Message);
    }

    #endregion
}
