using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Moq;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Contexto de prueba: en producción <see cref="DetallePagosPorProducto"/> es sin clave (vista Fabric);
/// para sembrar datos en InMemory se redefine una clave (válido en EF Core 6+ tras <see cref="ReportesDbContext"/>).
/// </summary>
internal sealed class ReportesDbContextDetallePagosGrupalesPruebas : ReportesDbContext
{
    public ReportesDbContextDetallePagosGrupalesPruebas(DbContextOptions<ReportesDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<DetallePagosPorProducto>(entity =>
        {
            entity.HasKey(e => e.Identificacion!);
        });
    }
}

/// <summary>
/// Pruebas de <see cref="DetallePagosRepositorio.ConsultarDetallePagosGrupalesAsync"/> con EF InMemory.
/// Cubre constantes grupales, consulta, agregación, fila TOTAL y paginación.
/// </summary>
public class DetallePagosRepositorioGrupalesPruebasUnitarias
{
    private static readonly DateTime FechaSentinelaSinCancelacion = new(1900, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);

    private readonly Mock<IFabricDbContextFactory<ReportesDbContext>> _mockDbContextFactory;
    private readonly Mock<ILoggerPort> _mockLoggerPort;
    private readonly DetallePagosRepositorio _repositorio;

    private static IConfiguration CrearConfiguracionPredeterminada() => new ConfigurationBuilder().Build();

    public DetallePagosRepositorioGrupalesPruebasUnitarias()
    {
        _mockDbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _mockLoggerPort = new Mock<ILoggerPort>();
        _repositorio = new DetallePagosRepositorio(
            _mockDbContextFactory.Object,
            _mockLoggerPort.Object,
            CrearConfiguracionPredeterminada());
    }

    /// <summary>
    /// Crea opciones InMemory con datos insertados; cada llamada a la fábrica debe instanciar un nuevo contexto con estas opciones
    /// (la exportación por lotes usa <c>Parallel.ForEachAsync</c> y dispone cada contexto al terminar).
    /// </summary>
    private static DbContextOptions<ReportesDbContext> CrearOpcionesSembradas(Action<ReportesDbContext> sembrar)
    {
        var options = new DbContextOptionsBuilder<ReportesDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        using (var ctx = new ReportesDbContextDetallePagosGrupalesPruebas(options))
        {
            sembrar(ctx);
            ctx.SaveChanges();
        }

        return options;
    }

    private void ConfigurarFabricaNuevoContextoPorLlamada(DbContextOptions<ReportesDbContext> options)
    {
        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult<ReportesDbContext>(new ReportesDbContextDetallePagosGrupalesPruebas(options)));
    }

    /// <summary>
    /// Fecha corte &gt;= 2026-02-01: venta anterior al mes; cancelación sentinela o &gt;= corte.
    /// </summary>
    private static void SembrarFilasValidas(ReportesDbContext context)
    {
        context.DetallePagosPorProducto.AddRange(
            new DetallePagosPorProducto
            {
                IdEmpresa = 1,
                IdProducto = 100,
                Producto = "ProdA",
                IdPlan = 200,
                PlanProducto = "PlanX",
                Identificacion = "T1",
                NombreCompleto = "Uno",
                TotalTarifa = 50m,
                FechaVenta = new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Unspecified),
                FechaCancelacion = FechaSentinelaSinCancelacion
            },
            new DetallePagosPorProducto
            {
                IdEmpresa = 1,
                IdProducto = 100,
                Producto = "ProdA",
                IdPlan = 200,
                PlanProducto = "PlanX",
                Identificacion = "T2",
                NombreCompleto = "Dos",
                TotalTarifa = 50m,
                FechaVenta = new DateTime(2026, 1, 12, 0, 0, 0, DateTimeKind.Unspecified),
                FechaCancelacion = FechaSentinelaSinCancelacion
            },
            new DetallePagosPorProducto
            {
                IdEmpresa = 1,
                IdProducto = 101,
                Producto = "ProdB",
                IdPlan = 201,
                PlanProducto = "PlanY",
                Identificacion = "T3",
                NombreCompleto = "Tres",
                TotalTarifa = 120m,
                FechaVenta = new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Unspecified),
                FechaCancelacion = new DateTime(2026, 2, 15, 0, 0, 0, DateTimeKind.Unspecified)
            });
        context.SaveChanges();
    }

    [Fact]
    public async Task ConsultarDetallePagosGrupalesAsync_ConDatos_DeberiaAgruparYAgregarFilaTotal()
    {
        var options = CrearOpcionesSembradas(SembrarFilasValidas);
        ConfigurarFabricaNuevoContextoPorLlamada(options);

        var request = new ReporteDetallePagosConsultaRequest(FechaHasta: "09/02/2026", FechaDesde: "01/02/2026");
        var fechaDesde = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Unspecified);

        var (datos, totalRegistros) = await _repositorio.ConsultarDetallePagosGrupalesAsync(
            request,
            fechaDesde,
            pagina: null,
            tamanoPagina: null,
            CancellationToken.None);

        Assert.Equal(2, totalRegistros);
        Assert.Equal(3, datos.Count);
        var filaTotal = datos.Last();
        Assert.Equal("TOTAL", filaTotal.Producto);
        Assert.Equal("", filaTotal.PlanProducto);
        Assert.Equal(3, filaTotal.TotalTitulares);
        Assert.Null(filaTotal.PrimaTotal);
        Assert.NotNull(filaTotal.Total);
    }

    [Fact]
    public async Task ConsultarDetallePagosGrupalesAsync_ConPaginacion_DeberiaAplicarSkipTake()
    {
        var options = CrearOpcionesSembradas(SembrarFilasValidas);
        ConfigurarFabricaNuevoContextoPorLlamada(options);

        var request = new ReporteDetallePagosConsultaRequest(FechaHasta: "09/02/2026", FechaDesde: "01/02/2026");
        var fechaDesde = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Unspecified);

        var (pagina, totalRegistros) = await _repositorio.ConsultarDetallePagosGrupalesAsync(
            request,
            fechaDesde,
            pagina: 1,
            tamanoPagina: 1,
            CancellationToken.None);

        Assert.Equal(2, totalRegistros);
        Assert.Single(pagina);
    }

    [Fact]
    public async Task ConsultarDetallePagosGrupalesAsync_ConFiltroProductoPorId_DeberiaFiltrar()
    {
        var options = CrearOpcionesSembradas(SembrarFilasValidas);
        ConfigurarFabricaNuevoContextoPorLlamada(options);

        var request = new ReporteDetallePagosConsultaRequest(
            FechaHasta: "09/02/2026",
            FechaDesde: "01/02/2026",
            Productos: new List<string> { "101" });
        var fechaDesde = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Unspecified);

        var (datos, totalRegistros) = await _repositorio.ConsultarDetallePagosGrupalesAsync(
            request,
            fechaDesde,
            null,
            null,
            CancellationToken.None);

        Assert.Equal(1, totalRegistros);
        Assert.Equal(2, datos.Count);
        Assert.DoesNotContain(datos, x => x.Producto == "ProdA");
    }

    [Fact]
    public async Task ConsultarDetallePagosGrupalesFilasDetalleAsync_ConDatos_DeberiaOrdenarPorIdentificacionYMapearColumnas()
    {
        var options = CrearOpcionesSembradas(SembrarFilasValidas);
        ConfigurarFabricaNuevoContextoPorLlamada(options);

        var request = new ReporteDetallePagosConsultaRequest(FechaHasta: "09/02/2026", FechaDesde: "01/02/2026");
        var fechaDesde = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Unspecified);

        var filas = await _repositorio.ConsultarDetallePagosGrupalesFilasDetalleAsync(
            request,
            fechaDesde,
            CancellationToken.None);

        Assert.Equal(3, filas.Count);
        Assert.Equal(new[] { "T1", "T2", "T3" }, filas.Select(f => f.Identificacion));
        var f1 = filas[0];
        Assert.Equal("ProdA", f1.Producto);
        Assert.Equal("PlanX", f1.PlanProducto);
        Assert.Equal("Uno", f1.NombreCompleto);
        Assert.Equal(50m, f1.TotalTarifa);
    }

    [Fact]
    public async Task ConsultarDetallePagosGrupalesFilasDetalleAsync_ConExcepcionAlCrearContexto_DeberiaRegistrarYLanzarErrorOperacionException()
    {
        var excepcion = new InvalidOperationException("fallo de contexto");
        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var request = new ReporteDetallePagosConsultaRequest(FechaHasta: "09/02/2026", FechaDesde: "01/02/2026");

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarDetallePagosGrupalesFilasDetalleAsync(
                request,
                new DateTime(2026, 2, 1),
                CancellationToken.None));

        Assert.Contains("filas de detalle de pagos grupales", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Same(excepcion, ex.InnerException);
        _mockLoggerPort.Verify(
            l => l.Error("Error al consultar filas de detalle de pagos grupales", excepcion),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarDetallePagosGrupalesAsync_ConExcepcionAlCrearContexto_DeberiaRegistrarYLanzarErrorOperacionException()
    {
        var excepcion = new InvalidOperationException("fallo de contexto");
        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var request = new ReporteDetallePagosConsultaRequest(FechaHasta: "09/02/2026", FechaDesde: "01/02/2026");

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarDetallePagosGrupalesAsync(
                request,
                new DateTime(2026, 2, 1),
                null,
                null,
                CancellationToken.None));

        Assert.Contains("detalle de pagos grupales", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Same(excepcion, ex.InnerException);
        _mockLoggerPort.Verify(
            l => l.Error("Error al consultar detalle de pagos grupales", excepcion),
            Times.Once);
    }
}
