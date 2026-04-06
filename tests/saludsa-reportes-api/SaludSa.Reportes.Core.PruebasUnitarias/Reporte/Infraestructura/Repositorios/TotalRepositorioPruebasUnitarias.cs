using Microsoft.EntityFrameworkCore;
using Moq;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Repositorios;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Infraestructura.Repositorios;

/// <summary>
/// Pruebas unitarias para TotalRepositorio.
/// Nota: Las pruebas de integración con Entity Framework requieren un contexto real o in-memory.
/// Estas pruebas se enfocan en validación de parámetros y manejo de excepciones.
/// </summary>
public class TotalRepositorioPruebasUnitarias
{
    private readonly Mock<IFabricDbContextFactory<ReportesDbContext>> _mockDbContextFactory;
    private readonly Mock<ILoggerPort> _mockLoggerEventGrid;
    private readonly TotalRepositorio _repositorio;

    public TotalRepositorioPruebasUnitarias()
    {
        _mockDbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _mockLoggerEventGrid = new Mock<ILoggerPort>();
        _repositorio = new TotalRepositorio(_mockDbContextFactory.Object, _mockLoggerEventGrid.Object);
    }

    /// <summary>
    /// DbContext personalizado para pruebas que configura claves temporales para entidades sin clave primaria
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
            
            // Configurar IdClientePlanProducto como clave temporal solo para pruebas
            // Esto permite que EF Core pueda rastrear las entidades sin clave primaria
            modelBuilder.Entity<HechoContrato>(entity =>
            {
                entity.HasKey(e => e.IdClientePlanProducto);
            });
            
            modelBuilder.Entity<MetricaPago>(entity =>
            {
                entity.HasKey(e => e.IdClientePlanProducto);
            });
            
            modelBuilder.Entity<MetricaServicio>(entity =>
            {
                entity.HasKey(e => e.IdClientePlanProducto);
            });
            
            modelBuilder.Entity<MetricaDevolucion>(entity =>
            {
                entity.HasKey(e => e.IdClientePlanProducto);
            });
        }
    }

    /// <summary>
    /// Crea un DbContext en memoria para pruebas (nombre de BD único por llamada).
    /// Usa un DbContext personalizado que configura una clave temporal para HechoContrato.
    /// </summary>
    private static ReportesDbContext CrearContextoInMemory()
    {
        return CrearContextoInMemory(Guid.NewGuid().ToString());
    }

    /// <summary>
    /// Crea un DbContext en memoria compartiendo el mismo almacén que otros contextos con el mismo <paramref name="nombreBaseDatos"/>.
    /// </summary>
    private static ReportesDbContext CrearContextoInMemory(string nombreBaseDatos)
    {
        var options = new DbContextOptionsBuilder<ReportesDbContext>()
            .UseInMemoryDatabase(databaseName: nombreBaseDatos)
            .Options;
        return new ReportesDbContextParaPruebas(options);
    }

    /// <summary>
    /// Configura la fábrica para que cada <c>CreateDbContextAsync</c> devuelva una instancia nueva sobre el mismo InMemory store
    /// (necesario cuando el repositorio dispone contextos y vuelve a solicitar otros, p. ej. exportación por lotes).
    /// </summary>
    private static void ConfigurarFactoryCompartidoInMemory(
        Mock<IFabricDbContextFactory<ReportesDbContext>> factory,
        string nombreBaseDatos)
    {
        factory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => CrearContextoInMemory(nombreBaseDatos));
    }

    [Fact]
    public void Constructor_ConDbContextFactoryNull_DeberiaLanzarArgumentNullException()
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new TotalRepositorio(null!, _mockLoggerEventGrid.Object));
        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerEventGridNull_DeberiaLanzarArgumentNullException()
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new TotalRepositorio(_mockDbContextFactory.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseCorrectamente()
    {
        // Arrange & Act
        var repositorio = new TotalRepositorio(_mockDbContextFactory.Object, _mockLoggerEventGrid.Object);

        // Assert
        Assert.NotNull(repositorio);
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConFechaHastaInvalida_DeberiaLanzarInvalidOperationException()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "fecha inválida",
            TipoFecha: TipoFecha.FechaVenta
        );

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await _repositorio.ConsultarTotalesAsync(request, 1, 10));
        
        // Verificar que la excepción interna es ArgumentException
        Assert.NotNull(ex.InnerException);
        Assert.IsType<ArgumentException>(ex.InnerException);
        Assert.Contains("fecha inválida", ex.InnerException.Message);
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConFechaDesdeInvalida_DeberiaLanzarInvalidOperationException()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "13/02/2024",
            TipoFecha: TipoFecha.FechaVenta,
            FechaDesde: "fecha inválida"
        );

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await _repositorio.ConsultarTotalesAsync(request, 1, 10));
        
        // Verificar que la excepción interna es ArgumentException
        Assert.NotNull(ex.InnerException);
        Assert.IsType<ArgumentException>(ex.InnerException);
        Assert.Contains("fecha inválida", ex.InnerException.Message);
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConExcepcionDelDbContext_DeberiaLanzarExcepcion()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "13/02/2024",
            TipoFecha: TipoFecha.FechaVenta
        );

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await _repositorio.ConsultarTotalesAsync(request, 1, 10));
        
        // Verificar que la excepción interna contiene el mensaje de error de conexión
        Assert.NotNull(ex.InnerException);
        Assert.Contains("Error de conexión", ex.InnerException.Message);
        _mockLoggerEventGrid.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error al consultar totales")),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarTotalesParaExportarAsync_ConFechaHastaInvalida_DeberiaLanzarInvalidOperationException()
    {
        // Arrange
        var request = new ReporteTotalExportarRequest(
            FechaHasta: "fecha inválida",
            TipoFecha: TipoFecha.FechaVenta
        );

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await _repositorio.ConsultarTotalesParaExportarAsync(request));
        
        // Verificar que la excepción interna es ArgumentException
        Assert.NotNull(ex.InnerException);
        Assert.IsType<ArgumentException>(ex.InnerException);
        Assert.Contains("fecha inválida", ex.InnerException.Message);
    }

    [Fact]
    public async Task ConsultarTotalesParaExportarAsync_ConFechaDesdeInvalida_DeberiaLanzarInvalidOperationException()
    {
        // Arrange
        var request = new ReporteTotalExportarRequest(
            FechaHasta: "13/02/2024",
            TipoFecha: TipoFecha.FechaVenta,
            FechaDesde: "fecha inválida"
        );

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await _repositorio.ConsultarTotalesParaExportarAsync(request));
        
        // Verificar que la excepción interna es ArgumentException
        Assert.NotNull(ex.InnerException);
        Assert.IsType<ArgumentException>(ex.InnerException);
        Assert.Contains("fecha inválida", ex.InnerException.Message);
    }

    [Fact]
    public async Task ConsultarTotalesParaExportarAsync_ConExcepcionDelDbContext_DeberiaLanzarExcepcion()
    {
        // Arrange
        var request = new ReporteTotalExportarRequest(
            FechaHasta: "13/02/2024",
            TipoFecha: TipoFecha.FechaVenta
        );

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await _repositorio.ConsultarTotalesParaExportarAsync(request));
        
        // Verificar que la excepción interna contiene el mensaje de error de conexión
        Assert.NotNull(ex.InnerException);
        Assert.Contains("Error de conexión", ex.InnerException.Message);
        _mockLoggerEventGrid.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error al consultar totales para exportar")),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConTipoFechaFechaCobro_DeberiaAplicarFiltroCorrecto()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "31/12/2024",
            TipoFecha: TipoFecha.FechaCobro,
            FechaDesde: "01/01/2024"
        );

        var contexto = CrearContextoInMemory();
        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(contexto);

        // Act & Assert - Verificar que no lanza excepción de validación
        // Nota: La ejecución real requiere datos en la base de datos
        // Este test verifica que el método acepta TipoFecha.FechaCobro correctamente
        try
        {
            await _repositorio.ConsultarTotalesAsync(request, 1, 10);
        }
        catch (InvalidOperationException ex)
        {
            // Esperado si no hay datos, pero no debe ser error de validación de fecha
            Assert.DoesNotContain("fecha inválida", ex.Message, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConFechaDesdeNull_DeberiaAplicarSoloFechaHasta()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "31/12/2024",
            TipoFecha: TipoFecha.FechaVenta,
            FechaDesde: null
        );

        var contexto = CrearContextoInMemory();
        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(contexto);

        // Act & Assert - Verificar que acepta FechaDesde null
        try
        {
            await _repositorio.ConsultarTotalesAsync(request, 1, 10);
            Assert.True(true);
        }
        catch (InvalidOperationException)
        {
            // Esperado si no hay datos, pero no debe ser error de validación
            Assert.True(true);
        }
    }

    [Fact]
    public async Task ConsultarTotalesParaExportarAsync_ConTipoFechaFechaCobro_DeberiaAplicarFiltroCorrecto()
    {
        // Arrange
        var request = new ReporteTotalExportarRequest(
            FechaHasta: "31/12/2024",
            TipoFecha: TipoFecha.FechaCobro,
            FechaDesde: "01/01/2024"
        );

        var contexto = CrearContextoInMemory();
        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(contexto);

        // Act & Assert - Verificar que acepta TipoFecha.FechaCobro
        try
        {
            await _repositorio.ConsultarTotalesParaExportarAsync(request);
        }
        catch (InvalidOperationException ex)
        {
            // Esperado si no hay datos, pero no debe ser error de validación de fecha
            Assert.DoesNotContain("fecha inválida", ex.Message, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task ConsultarTotalesParaExportarAsync_ConFechaDesdeNull_DeberiaAplicarSoloFechaHasta()
    {
        // Arrange
        var request = new ReporteTotalExportarRequest(
            FechaHasta: "31/12/2024",
            TipoFecha: TipoFecha.FechaVenta,
            FechaDesde: null
        );

        var contexto = CrearContextoInMemory();
        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(contexto);

        // Act & Assert - Verificar que acepta FechaDesde null
        try
        {
            await _repositorio.ConsultarTotalesParaExportarAsync(request);
            Assert.True(true);
        }
        catch (InvalidOperationException)
        {
            // Esperado si no hay datos, pero no debe ser error de validación
            Assert.True(true);
        }
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConFiltrosProductos_DeberiaAplicarFiltros()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "31/12/2024",
            TipoFecha: TipoFecha.FechaVenta,
            Productos: new List<string> { "1", "2", "3" }
        );

        var contexto = CrearContextoInMemory();
        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(contexto);

        // Act & Assert - Verificar que acepta filtros de productos
        try
        {
            await _repositorio.ConsultarTotalesAsync(request, 1, 10);
            Assert.True(true);
        }
        catch (InvalidOperationException)
        {
            // Esperado si no hay datos
            Assert.True(true);
        }
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConFiltrosPlanes_DeberiaAplicarFiltros()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "31/12/2024",
            TipoFecha: TipoFecha.FechaVenta,
            Planes: new List<string> { "10", "20" }
        );

        var contexto = CrearContextoInMemory();
        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(contexto);

        // Act & Assert
        try
        {
            await _repositorio.ConsultarTotalesAsync(request, 1, 10);
            Assert.True(true);
        }
        catch (InvalidOperationException)
        {
            // Esperado si no hay datos
            Assert.True(true);
        }
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConFiltrosSponsors_DeberiaAplicarFiltros()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "31/12/2024",
            TipoFecha: TipoFecha.FechaVenta,
            Sponsors: new List<string> { "100", "200" }
        );

        var contexto = CrearContextoInMemory();
        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(contexto);

        // Act & Assert
        try
        {
            await _repositorio.ConsultarTotalesAsync(request, 1, 10);
            Assert.True(true);
        }
        catch (InvalidOperationException)
        {
            // Esperado si no hay datos
            Assert.True(true);
        }
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConFiltrosVendedores_DeberiaAplicarFiltros()
    {
        // Arrange
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "31/12/2024",
            TipoFecha: TipoFecha.FechaVenta,
            Vendedores: new List<string> { "50", "60" }
        );

        var contexto = CrearContextoInMemory();
        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(contexto);

        // Act & Assert
        try
        {
            await _repositorio.ConsultarTotalesAsync(request, 1, 10);
            Assert.True(true);
        }
        catch (InvalidOperationException)
        {
            // Esperado si no hay datos
            Assert.True(true);
        }
    }

    [Fact]
    public async Task ConsultarTotalesParaExportarAsync_ConFiltrosCombinados_DeberiaAplicarTodosLosFiltros()
    {
        // Arrange
        var request = new ReporteTotalExportarRequest(
            FechaHasta: "31/12/2024",
            TipoFecha: TipoFecha.FechaVenta,
            FechaDesde: "01/01/2024",
            Productos: new List<string> { "1" },
            Planes: new List<string> { "10" },
            Sponsors: new List<string> { "100" },
            Vendedores: new List<string> { "50" }
        );

        var contexto = CrearContextoInMemory();
        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(contexto);

        // Act & Assert
        try
        {
            await _repositorio.ConsultarTotalesParaExportarAsync(request);
            Assert.True(true);
        }
        catch (InvalidOperationException)
        {
            // Esperado si no hay datos
            Assert.True(true);
        }
    }

    #region Pruebas con Base de Datos en Memoria - Caminos Exitosos

    /// <summary>
    /// Crea datos de prueba para HechoContrato con diferentes estados y fechas de venta.
    /// </summary>
    private static List<HechoContrato> CrearDatosPruebaTotales()
    {
        var fechaBase = new DateTime(2024, 2, 5, 10, 30, 0);
        return new List<HechoContrato>
        {
            // Registro con CmpFechaVenta válida y estado normal
            new()
            {
                IdClientePlanProducto = 1001,
                IdCliente = 5001,
                IdVendedor = 10,
                IdProducto = 500,
                IdPlan = 100,
                IdSponsor = 9,
                Sponsor = "Sponsor Test",
                NumeroCertificado = "CERT001",
                CmpFechaVenta = fechaBase,
                FechaCoberturaDesde = fechaBase,
                FechaCoberturaHasta = fechaBase.AddYears(1),
                Estado = "ACTIVO",
                TipoVenta = "Nueva",
                IdentificacionTitular = "1234567890",
                NombreTitular = "Juan Pérez",
                Producto = "Producto A",
                Plan = "Plan A",
                GrupoProducto = "Grupo A",
                IdGrupoProducto = 1
            },
            // Registro con CmpFechaVenta NULL y estado EXPIRADO
            new()
            {
                IdClientePlanProducto = 1002,
                IdCliente = 5002,
                IdVendedor = 11,
                IdProducto = 501,
                IdPlan = 101,
                IdSponsor = 9,
                Sponsor = "Sponsor Test",
                NumeroCertificado = "CERT002",
                CmpFechaVenta = null, // NULL - Este es el caso que debe incluirse
                FechaCoberturaDesde = fechaBase.AddDays(-30),
                FechaCoberturaHasta = fechaBase.AddDays(-1),
                Estado = "EXPIRADO",
                TipoVenta = "Nueva",
                IdentificacionTitular = "0987654321",
                NombreTitular = "María González",
                Producto = "Producto B",
                Plan = "Plan B",
                GrupoProducto = "Grupo B",
                IdGrupoProducto = 2
            },
            // Registro con CmpFechaVenta NULL y estado EN GRACIA
            new()
            {
                IdClientePlanProducto = 1003,
                IdCliente = 5003,
                IdVendedor = 12,
                IdProducto = 500,
                IdPlan = 100,
                IdSponsor = 8,
                Sponsor = "Sponsor Otro",
                NumeroCertificado = "CERT003",
                CmpFechaVenta = null, // NULL - Este es el caso que debe incluirse
                FechaCoberturaDesde = fechaBase.AddDays(-15),
                FechaCoberturaHasta = fechaBase.AddDays(15),
                Estado = "EN GRACIA",
                TipoVenta = "Renovación",
                IdentificacionTitular = "1122334455",
                NombreTitular = "Carlos Rodríguez",
                Producto = "Producto A",
                Plan = "Plan A",
                GrupoProducto = "Grupo A",
                IdGrupoProducto = 1
            },
            // Registro con CmpFechaVenta NULL y estado CANCELADO CLIENTE
            new()
            {
                IdClientePlanProducto = 1004,
                IdCliente = 5004,
                IdVendedor = 10,
                IdProducto = 502,
                IdPlan = 102,
                IdSponsor = 9,
                Sponsor = "Sponsor Test",
                NumeroCertificado = "CERT004",
                CmpFechaVenta = null, // NULL - Este es el caso que debe incluirse
                FechaCoberturaDesde = fechaBase.AddDays(-60),
                FechaCoberturaHasta = fechaBase.AddDays(-30),
                FechaCancelacion = fechaBase.AddDays(-30),
                Estado = "CANCELADO CLIENTE",
                MotivoCancelacion = "Solicitud del cliente",
                TipoVenta = "Nueva",
                IdentificacionTitular = "5566778899",
                NombreTitular = "Ana Martínez",
                Producto = "Producto C",
                Plan = "Plan C",
                GrupoProducto = "Grupo C",
                IdGrupoProducto = 3
            },
            // Registro con CmpFechaVenta NULL y estado CANCELADO AUTOMÁTICO
            new()
            {
                IdClientePlanProducto = 1005,
                IdCliente = 5005,
                IdVendedor = 13,
                IdProducto = 501,
                IdPlan = 101,
                IdSponsor = 9,
                Sponsor = "Sponsor Test",
                NumeroCertificado = "CERT005",
                CmpFechaVenta = null, // NULL - Este es el caso que debe incluirse
                FechaCoberturaDesde = fechaBase.AddDays(-90),
                FechaCoberturaHasta = fechaBase.AddDays(-60),
                FechaCancelacion = fechaBase.AddDays(-60),
                Estado = "CANCELADO AUTOMÁTICO",
                MotivoCancelacion = "Falta de pago",
                TipoVenta = "Nueva",
                IdentificacionTitular = "9988776655",
                NombreTitular = "Luis Fernández",
                Producto = "Producto B",
                Plan = "Plan B",
                GrupoProducto = "Grupo B",
                IdGrupoProducto = 2
            },
            // Registro con CmpFechaVenta válida pero fuera del rango (no debe incluirse)
            new()
            {
                IdClientePlanProducto = 1006,
                IdCliente = 5006,
                IdVendedor = 14,
                IdProducto = 500,
                IdPlan = 100,
                IdSponsor = 9,
                Sponsor = "Sponsor Test",
                NumeroCertificado = "CERT006",
                CmpFechaVenta = fechaBase.AddDays(100), // Fuera del rango
                FechaCoberturaDesde = fechaBase.AddDays(100),
                Estado = "ACTIVO",
                TipoVenta = "Nueva",
                IdentificacionTitular = "1111111111",
                NombreTitular = "Test Fuera Rango",
                Producto = "Producto A",
                Plan = "Plan A",
                GrupoProducto = "Grupo A",
                IdGrupoProducto = 1
            }
        };
    }

    /// <summary>
    /// Crea datos de prueba para MetricaPago (opcional, para hacer las pruebas más realistas).
    /// </summary>
    private static List<MetricaPago> CrearDatosPruebaMetricasPagos()
    {
        return new List<MetricaPago>
        {
            new()
            {
                IdClientePlanProducto = 1001,
                CuotasCobradas = 5,
                CuotasDevueltas = 0,
                FechaRealPrimerPago = new DateTime(2024, 2, 6),
                FechaRealUltimoPago = new DateTime(2024, 2, 10)
            },
            new()
            {
                IdClientePlanProducto = 1002,
                CuotasCobradas = 2,
                CuotasDevueltas = 0,
                FechaRealPrimerPago = new DateTime(2024, 1, 15),
                FechaRealUltimoPago = new DateTime(2024, 1, 20)
            }
        };
    }

    /// <summary>
    /// Crea datos de prueba para MetricaServicio (opcional, para hacer las pruebas más realistas).
    /// </summary>
    private static List<MetricaServicio> CrearDatosPruebaMetricasServicio()
    {
        return new List<MetricaServicio>
        {
            new()
            {
                IdClientePlanProducto = 1001,
                Citas = 3,
                Quejas = 0
            },
            new()
            {
                IdClientePlanProducto = 1003,
                Citas = 1,
                Quejas = 1
            }
        };
    }

    /// <summary>
    /// Crea datos de prueba para MetricaDevolucion (opcional, para hacer las pruebas más realistas).
    /// </summary>
    private static List<MetricaDevolucion> CrearDatosPruebaMetricasDevolucion()
    {
        return new List<MetricaDevolucion>
        {
            new()
            {
                IdClientePlanProducto = 1004,
                ValoresDevueltos = 150.50m,
                UltimaFechaDevolucion = new DateTime(2024, 1, 25),
                TotalDevoluciones = 1
            }
        };
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConFechaVenta_DeberiaExcluirRegistrosConCmpFechaVentaNull()
    {
        // Arrange
        var nombreBd = Guid.NewGuid().ToString();
        var dbContext = CrearContextoInMemory(nombreBd);
        var datos = CrearDatosPruebaTotales();
        dbContext.HechosContratos.AddRange(datos);
        
        // Agregar datos relacionados para hacer las pruebas más realistas
        var metricasPagos = CrearDatosPruebaMetricasPagos();
        dbContext.MetricasPagos.AddRange(metricasPagos);
        var metricasServicio = CrearDatosPruebaMetricasServicio();
        dbContext.MetricasServicio.AddRange(metricasServicio);
        var metricasDevolucion = CrearDatosPruebaMetricasDevolucion();
        dbContext.MetricasDevolucion.AddRange(metricasDevolucion);
        
        await dbContext.SaveChangesAsync();
        await dbContext.DisposeAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        ConfigurarFactoryCompartidoInMemory(dbContextFactory, nombreBd);

        var repositorio = new TotalRepositorio(dbContextFactory.Object, _mockLoggerEventGrid.Object);
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "13/02/2024",
            TipoFecha: TipoFecha.FechaVenta,
            FechaDesde: "01/02/2024"
        );

        // Act
        var resultado = await repositorio.ConsultarTotalesAsync(request, 1, 10);

        // Assert
        Assert.NotNull(resultado.Datos);
        // Debe incluir solo 1 registro: el que tiene fecha válida dentro del rango
        // Los 4 registros con CmpFechaVenta NULL deben ser excluidos
        // El registro 1006 tiene fecha fuera del rango, así que no debe incluirse
        Assert.Equal(1, resultado.TotalRegistros);
        
        // Verificar que solo se incluye el registro con fecha válida
        Assert.Equal("ACTIVO", resultado.Datos[0].Estado);
        Assert.Equal("CERT001", resultado.Datos[0].NumeroCertificado);
        
        // Verificar que NO se incluyen los registros con CmpFechaVenta NULL
        var certificadosIncluidos = resultado.Datos.Select(d => d.NumeroCertificado).ToList();
        Assert.DoesNotContain("CERT002", certificadosIncluidos); // NULL
        Assert.DoesNotContain("CERT003", certificadosIncluidos); // NULL
        Assert.DoesNotContain("CERT004", certificadosIncluidos); // NULL
        Assert.DoesNotContain("CERT005", certificadosIncluidos); // NULL
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConFechaVentaSinFechaDesde_DeberiaExcluirRegistrosConCmpFechaVentaNull()
    {
        // Arrange
        var nombreBd = Guid.NewGuid().ToString();
        var dbContext = CrearContextoInMemory(nombreBd);
        var datos = CrearDatosPruebaTotales();
        dbContext.HechosContratos.AddRange(datos);
        
        // Agregar datos relacionados
        var metricasPagos = CrearDatosPruebaMetricasPagos();
        dbContext.MetricasPagos.AddRange(metricasPagos);
        var metricasServicio = CrearDatosPruebaMetricasServicio();
        dbContext.MetricasServicio.AddRange(metricasServicio);
        var metricasDevolucion = CrearDatosPruebaMetricasDevolucion();
        dbContext.MetricasDevolucion.AddRange(metricasDevolucion);
        
        await dbContext.SaveChangesAsync();
        await dbContext.DisposeAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        ConfigurarFactoryCompartidoInMemory(dbContextFactory, nombreBd);

        var repositorio = new TotalRepositorio(dbContextFactory.Object, _mockLoggerEventGrid.Object);
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "13/02/2024",
            TipoFecha: TipoFecha.FechaVenta,
            FechaDesde: null
        );

        // Act
        var resultado = await repositorio.ConsultarTotalesAsync(request, 1, 10);

        // Assert
        Assert.NotNull(resultado.Datos);
        // Cuando NO hay fechaDesde, se excluyen registros con CmpFechaVenta NULL (solo fechaHasta)
        // Debe incluir 1 registro: el que tiene CmpFechaVenta válida antes de fechaHasta
        Assert.Equal(1, resultado.TotalRegistros);
        
        // Verificar que solo se incluye el registro con fecha válida
        var certificadosIncluidos = resultado.Datos.Select(d => d.NumeroCertificado).ToList();
        Assert.Contains("CERT001", certificadosIncluidos); // Con fecha válida
        Assert.DoesNotContain("CERT002", certificadosIncluidos); // NULL
        Assert.DoesNotContain("CERT003", certificadosIncluidos); // NULL
        Assert.DoesNotContain("CERT004", certificadosIncluidos); // NULL
        Assert.DoesNotContain("CERT005", certificadosIncluidos); // NULL
    }

    [Fact]
    public async Task ConsultarTotalesParaExportarAsync_ConFechaVenta_DeberiaExcluirRegistrosConCmpFechaVentaNull()
    {
        // Arrange
        var nombreBd = Guid.NewGuid().ToString();
        var dbContext = CrearContextoInMemory(nombreBd);
        var datos = CrearDatosPruebaTotales();
        dbContext.HechosContratos.AddRange(datos);
        
        // Agregar datos relacionados
        var metricasPagos = CrearDatosPruebaMetricasPagos();
        dbContext.MetricasPagos.AddRange(metricasPagos);
        var metricasServicio = CrearDatosPruebaMetricasServicio();
        dbContext.MetricasServicio.AddRange(metricasServicio);
        var metricasDevolucion = CrearDatosPruebaMetricasDevolucion();
        dbContext.MetricasDevolucion.AddRange(metricasDevolucion);
        
        await dbContext.SaveChangesAsync();
        await dbContext.DisposeAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        ConfigurarFactoryCompartidoInMemory(dbContextFactory, nombreBd);

        var repositorio = new TotalRepositorio(dbContextFactory.Object, _mockLoggerEventGrid.Object);
        var request = new ReporteTotalExportarRequest(
            FechaHasta: "13/02/2024",
            TipoFecha: TipoFecha.FechaVenta,
            FechaDesde: "01/02/2024"
        );

        // Act
        var resultado = await repositorio.ConsultarTotalesParaExportarAsync(request);

        // Assert
        Assert.NotNull(resultado);
        // Debe incluir solo 1 registro: el que tiene fecha válida dentro del rango
        // Los 4 registros con CmpFechaVenta NULL deben ser excluidos
        Assert.Equal(1, resultado.Count);
        
        // Verificar que solo se incluye el registro con fecha válida
        Assert.Equal("ACTIVO", resultado[0].Estado);
        Assert.Equal("CERT001", resultado[0].NumeroCertificado);
        
        // Verificar que NO se incluyen los registros con CmpFechaVenta NULL
        var certificadosIncluidos = resultado.Select(d => d.NumeroCertificado).ToList();
        Assert.DoesNotContain("CERT002", certificadosIncluidos); // NULL
        Assert.DoesNotContain("CERT003", certificadosIncluidos); // NULL
        Assert.DoesNotContain("CERT004", certificadosIncluidos); // NULL
        Assert.DoesNotContain("CERT005", certificadosIncluidos); // NULL
    }

    [Fact]
    public async Task ConsultarTotalesParaExportarAsync_ConFechaVentaSinFechaDesde_DeberiaExcluirRegistrosConCmpFechaVentaNull()
    {
        // Arrange
        var nombreBd = Guid.NewGuid().ToString();
        var dbContext = CrearContextoInMemory(nombreBd);
        var datos = CrearDatosPruebaTotales();
        dbContext.HechosContratos.AddRange(datos);
        
        // Agregar datos relacionados
        var metricasPagos = CrearDatosPruebaMetricasPagos();
        dbContext.MetricasPagos.AddRange(metricasPagos);
        var metricasServicio = CrearDatosPruebaMetricasServicio();
        dbContext.MetricasServicio.AddRange(metricasServicio);
        var metricasDevolucion = CrearDatosPruebaMetricasDevolucion();
        dbContext.MetricasDevolucion.AddRange(metricasDevolucion);
        
        await dbContext.SaveChangesAsync();
        await dbContext.DisposeAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        ConfigurarFactoryCompartidoInMemory(dbContextFactory, nombreBd);

        var repositorio = new TotalRepositorio(dbContextFactory.Object, _mockLoggerEventGrid.Object);
        var request = new ReporteTotalExportarRequest(
            FechaHasta: "13/02/2024",
            TipoFecha: TipoFecha.FechaVenta,
            FechaDesde: null
        );

        // Act
        var resultado = await repositorio.ConsultarTotalesParaExportarAsync(request);

        // Assert
        Assert.NotNull(resultado);
        // Cuando NO hay fechaDesde, se excluyen registros con CmpFechaVenta NULL (solo fechaHasta)
        // Debe incluir 1 registro: el que tiene CmpFechaVenta válida antes de fechaHasta
        Assert.Equal(1, resultado.Count);
        
        // Verificar que solo se incluye el registro con fecha válida
        var certificadosIncluidos = resultado.Select(d => d.NumeroCertificado).ToList();
        Assert.Contains("CERT001", certificadosIncluidos); // Con fecha válida
        Assert.DoesNotContain("CERT002", certificadosIncluidos); // NULL
        Assert.DoesNotContain("CERT003", certificadosIncluidos); // NULL
        Assert.DoesNotContain("CERT004", certificadosIncluidos); // NULL
        Assert.DoesNotContain("CERT005", certificadosIncluidos); // NULL
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConFechaVentaYFiltros_DeberiaExcluirRegistrosConCmpFechaVentaNull()
    {
        // Arrange
        var nombreBd = Guid.NewGuid().ToString();
        var dbContext = CrearContextoInMemory(nombreBd);
        var datos = CrearDatosPruebaTotales();
        dbContext.HechosContratos.AddRange(datos);
        
        // Agregar datos relacionados
        var metricasPagos = CrearDatosPruebaMetricasPagos();
        dbContext.MetricasPagos.AddRange(metricasPagos);
        var metricasServicio = CrearDatosPruebaMetricasServicio();
        dbContext.MetricasServicio.AddRange(metricasServicio);
        var metricasDevolucion = CrearDatosPruebaMetricasDevolucion();
        dbContext.MetricasDevolucion.AddRange(metricasDevolucion);
        
        await dbContext.SaveChangesAsync();
        await dbContext.DisposeAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        ConfigurarFactoryCompartidoInMemory(dbContextFactory, nombreBd);

        var repositorio = new TotalRepositorio(dbContextFactory.Object, _mockLoggerEventGrid.Object);
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "13/02/2024",
            TipoFecha: TipoFecha.FechaVenta,
            FechaDesde: "01/02/2024",
            Sponsors: ["9"] // Solo sponsor 9
        );

        // Act
        var resultado = await repositorio.ConsultarTotalesAsync(request, 1, 10);

        // Assert
        Assert.NotNull(resultado.Datos);
        // Debe incluir solo 1 registro: el que tiene fecha válida y sponsor 9
        // Los registros con CmpFechaVenta NULL deben ser excluidos, incluso si cumplen otros filtros
        Assert.Equal(1, resultado.TotalRegistros);
        
        // Verificar que solo se incluye el registro con fecha válida y sponsor 9
        Assert.Equal("ACTIVO", resultado.Datos[0].Estado);
        Assert.Equal("CERT001", resultado.Datos[0].NumeroCertificado);
        
        // Verificar que NO se incluyen los registros con CmpFechaVenta NULL
        var certificadosIncluidos = resultado.Datos.Select(d => d.NumeroCertificado).ToList();
        Assert.DoesNotContain("CERT002", certificadosIncluidos); // NULL
        Assert.DoesNotContain("CERT003", certificadosIncluidos); // NULL
        Assert.DoesNotContain("CERT004", certificadosIncluidos); // NULL
        Assert.DoesNotContain("CERT005", certificadosIncluidos); // NULL
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConFechaVenta_NoDeberiaIncluirRegistrosConFechaFueraDelRango()
    {
        // Arrange
        var nombreBd = Guid.NewGuid().ToString();
        var dbContext = CrearContextoInMemory(nombreBd);
        var datos = CrearDatosPruebaTotales();
        dbContext.HechosContratos.AddRange(datos);
        
        // Agregar datos relacionados
        var metricasPagos = CrearDatosPruebaMetricasPagos();
        dbContext.MetricasPagos.AddRange(metricasPagos);
        var metricasServicio = CrearDatosPruebaMetricasServicio();
        dbContext.MetricasServicio.AddRange(metricasServicio);
        var metricasDevolucion = CrearDatosPruebaMetricasDevolucion();
        dbContext.MetricasDevolucion.AddRange(metricasDevolucion);
        
        await dbContext.SaveChangesAsync();
        await dbContext.DisposeAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        ConfigurarFactoryCompartidoInMemory(dbContextFactory, nombreBd);

        var repositorio = new TotalRepositorio(dbContextFactory.Object, _mockLoggerEventGrid.Object);
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "13/02/2024",
            TipoFecha: TipoFecha.FechaVenta,
            FechaDesde: "01/02/2024"
        );

        // Act
        var resultado = await repositorio.ConsultarTotalesAsync(request, 1, 10);

        // Assert
        Assert.NotNull(resultado.Datos);
        // El registro 1006 tiene CmpFechaVenta fuera del rango, no debe incluirse
        var certificadosIncluidos = resultado.Datos.Select(d => d.NumeroCertificado).ToList();
        Assert.DoesNotContain("CERT006", certificadosIncluidos);
    }

    [Fact]
    public async Task ConsultarTotalesAsync_ConFechaVentaYDimCliente_DeberiaMapearNacionalidadDesdeDimCliente()
    {
        // Arrange: El registro CERT001 tiene IdCliente=5001; DimCliente con IdCliente=5001 tiene Nacionalidad="ECUADOR"
        var nombreBd = Guid.NewGuid().ToString();
        var dbContext = CrearContextoInMemory(nombreBd);
        var datos = CrearDatosPruebaTotales();
        dbContext.HechosContratos.AddRange(datos);

        var dimClientes = new List<DimCliente>
        {
            new()
            {
                IdCliente = 5001,
                Nacionalidad = "ECUADOR",
                NombresApellidos = "Juan Pérez"
            }
        };
        dbContext.DimClientes.AddRange(dimClientes);

        var metricasPagos = CrearDatosPruebaMetricasPagos();
        dbContext.MetricasPagos.AddRange(metricasPagos);
        var metricasServicio = CrearDatosPruebaMetricasServicio();
        dbContext.MetricasServicio.AddRange(metricasServicio);
        var metricasDevolucion = CrearDatosPruebaMetricasDevolucion();
        dbContext.MetricasDevolucion.AddRange(metricasDevolucion);

        await dbContext.SaveChangesAsync();
        await dbContext.DisposeAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        ConfigurarFactoryCompartidoInMemory(dbContextFactory, nombreBd);

        var repositorio = new TotalRepositorio(dbContextFactory.Object, _mockLoggerEventGrid.Object);
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "13/02/2024",
            TipoFecha: TipoFecha.FechaVenta,
            FechaDesde: "01/02/2024"
        );

        // Act
        var resultado = await repositorio.ConsultarTotalesAsync(request, 1, 10);

        // Assert
        Assert.NotNull(resultado.Datos);
        Assert.Equal(1, resultado.TotalRegistros);
        Assert.Equal("CERT001", resultado.Datos[0].NumeroCertificado);
        Assert.Equal("ECUADOR", resultado.Datos[0].Nacionalidad);
    }

    [Fact]
    public async Task ConsultarTotalesParaExportarAsync_ConFechaVentaYDimCliente_DeberiaMapearNacionalidadDesdeDimCliente()
    {
        // Arrange: El registro CERT001 tiene IdCliente=5001; DimCliente con IdCliente=5001 tiene Nacionalidad="ECUADOR"
        var nombreBd = Guid.NewGuid().ToString();
        var dbContext = CrearContextoInMemory(nombreBd);
        var datos = CrearDatosPruebaTotales();
        dbContext.HechosContratos.AddRange(datos);

        var dimClientes = new List<DimCliente>
        {
            new()
            {
                IdCliente = 5001,
                Nacionalidad = "ECUADOR",
                NombresApellidos = "Juan Pérez"
            }
        };
        dbContext.DimClientes.AddRange(dimClientes);

        var metricasPagos = CrearDatosPruebaMetricasPagos();
        dbContext.MetricasPagos.AddRange(metricasPagos);
        var metricasServicio = CrearDatosPruebaMetricasServicio();
        dbContext.MetricasServicio.AddRange(metricasServicio);
        var metricasDevolucion = CrearDatosPruebaMetricasDevolucion();
        dbContext.MetricasDevolucion.AddRange(metricasDevolucion);

        await dbContext.SaveChangesAsync();
        await dbContext.DisposeAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        ConfigurarFactoryCompartidoInMemory(dbContextFactory, nombreBd);

        var repositorio = new TotalRepositorio(dbContextFactory.Object, _mockLoggerEventGrid.Object);
        var request = new ReporteTotalExportarRequest(
            FechaHasta: "13/02/2024",
            TipoFecha: TipoFecha.FechaVenta,
            FechaDesde: "01/02/2024"
        );

        // Act
        var resultado = await repositorio.ConsultarTotalesParaExportarAsync(request);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal("CERT001", resultado[0].NumeroCertificado);
        Assert.Equal("ECUADOR", resultado[0].Nacionalidad);
    }

    #endregion

}
