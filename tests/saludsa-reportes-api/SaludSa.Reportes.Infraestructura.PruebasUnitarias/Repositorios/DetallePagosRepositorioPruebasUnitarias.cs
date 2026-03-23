using Microsoft.EntityFrameworkCore;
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
/// Pruebas unitarias para <see cref="DetallePagosRepositorio"/>.
/// Cubre validación del constructor, manejo de excepciones (log + ErrorOperacionException) y
/// consultas sobre base en memoria (misma semántica de filtros y totales vía LINQ cuando hay filtro de grupo/producto/plan o zonificación).
/// El SQL crudo de totales sin filtros dinámicos requiere motor relacional; no se ejecuta en InMemory.
/// </summary>
public class DetallePagosRepositorioPruebasUnitarias
{
    private readonly Mock<IFabricDbContextFactory<ReportesDbContext>> _mockDbContextFactory;
    private readonly Mock<ILoggerPort> _mockLoggerPort;
    private readonly DetallePagosRepositorio _repositorio;

    public DetallePagosRepositorioPruebasUnitarias()
    {
        _mockDbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _mockLoggerPort = new Mock<ILoggerPort>();
        _repositorio = new DetallePagosRepositorio(
            _mockDbContextFactory.Object,
            _mockLoggerPort.Object);
    }

    [Fact]
    public void Constructor_ConDbContextFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DetallePagosRepositorio(null!, _mockLoggerPort.Object));

        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerEventGridNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DetallePagosRepositorio(_mockDbContextFactory.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ConsultarDetallePagosAsync_ConExcepcionDelContexto_DeberiaRegistrarErrorYLanzarErrorOperacionException()
    {
        var request = new ReporteDetallePagosConsultaRequest(FechaHasta: "09/02/2026", FechaDesde: "01/02/2026");
        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarDetallePagosAsync(
                request,
                new DateTime(2026, 2, 1),
                new DateTime(2026, 2, 9),
                1,
                25,
                CancellationToken.None));

        Assert.Equal("Error al consultar detalle de pagos", ex.Message);
        Assert.Same(excepcion, ex.InnerException);
        _mockLoggerPort.Verify(
            l => l.Error("Error al consultar detalle de pagos", excepcion),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarDetallePagosParaExportarAsync_ConExcepcionDelContexto_DeberiaRegistrarErrorYLanzarErrorOperacionException()
    {
        var request = new ReporteDetallePagosExportarRequest(FechaHasta: "09/02/2026", FechaDesde: "01/02/2026");
        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarDetallePagosParaExportarAsync(
                request,
                new DateTime(2026, 2, 1),
                new DateTime(2026, 2, 9),
                CancellationToken.None));

        Assert.Equal("Error al exportar detalle de pagos", ex.Message);
        Assert.Same(excepcion, ex.InnerException);
        _mockLoggerPort.Verify(
            l => l.Error("Error al exportar detalle de pagos", excepcion),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerTotalesDetallePagosAsync_ConExcepcionDelContexto_DeberiaRegistrarErrorYLanzarErrorOperacionException()
    {
        var request = new ReporteDetallePagosConsultaRequest(FechaHasta: "09/02/2026", FechaDesde: "01/02/2026");
        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ObtenerTotalesDetallePagosAsync(
                request,
                new DateTime(2026, 2, 1),
                new DateTime(2026, 2, 9),
                CancellationToken.None));

        Assert.Equal("Error al obtener totales de detalle de pagos", ex.Message);
        Assert.Same(excepcion, ex.InnerException);
        _mockLoggerPort.Verify(
            l => l.Error("Error al obtener totales de detalle de pagos", excepcion),
            Times.Once);
    }

    private const int EstadoPagoCobradoPrueba = 6;
    private const int EstadoPagoDevolucionPrueba = 64;

    /// <summary>
    /// Crea opciones de EF InMemory y factoría que devuelve un <see cref="ReportesDbContext"/> por llamada (misma base nominal).
    /// </summary>
    private static (DbContextOptions<ReportesDbContext> Opciones, Mock<IFabricDbContextFactory<ReportesDbContext>> Fabrica)
        CrearOpcionesYFabricaEnMemoria()
    {
        var nombreBase = $"DetallePagos_{Guid.NewGuid()}";
        var opciones = new DbContextOptionsBuilder<ReportesDbContext>()
            .UseInMemoryDatabase(nombreBase)
            .Options;
        var fabrica = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        fabrica.Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new ReportesDbContext(opciones));
        return (opciones, fabrica);
    }

    private static async Task SembrarLiquidacionDetallePagoAsync(
        DbContextOptions<ReportesDbContext> opciones,
        params LiquidacionDetallePagoProducto[] filas)
    {
        await using var contexto = new ReportesDbContext(opciones);
        foreach (var fila in filas)
            contexto.LiquidacionDetallePagoProducto.Add(fila);
        await contexto.SaveChangesAsync();
    }

    [Fact]
    public async Task ConsultarDetallePagosAsync_ConDatosEnMemoria_DeberiaPaginarYOrdenarPorFechaPagadaDesc()
    {
        var (opciones, fabrica) = CrearOpcionesYFabricaEnMemoria();
        await SembrarLiquidacionDetallePagoAsync(
            opciones,
            new LiquidacionDetallePagoProducto
            {
                CmpFechaPagada = new DateTime(2026, 2, 5),
                NumeroPoliza = "POL-02",
                IdGrupoProducto = 1,
                IdEstadoDePago = EstadoPagoCobradoPrueba,
                IdPagoCuota = 1
            },
            new LiquidacionDetallePagoProducto
            {
                CmpFechaPagada = new DateTime(2026, 2, 8),
                NumeroPoliza = "POL-01",
                IdGrupoProducto = 1,
                IdEstadoDePago = EstadoPagoCobradoPrueba,
                IdPagoCuota = 2
            });

        var repositorio = new DetallePagosRepositorio(fabrica.Object, _mockLoggerPort.Object);
        var solicitud = new ReporteDetallePagosConsultaRequest(
            FechaHasta: "09/02/2026",
            FechaDesde: "01/02/2026",
            GruposProducto: new List<string> { "1" });

        var (datos, total) = await repositorio.ConsultarDetallePagosAsync(
            solicitud,
            new DateTime(2026, 2, 1),
            new DateTime(2026, 2, 9),
            pagina: 1,
            tamanoPagina: 1,
            CancellationToken.None);

        Assert.Equal(2, total);
        Assert.Single(datos);
        Assert.Equal("POL-01", datos[0].NumeroPoliza);
    }

    [Fact]
    public async Task ConsultarDetallePagosParaExportarAsync_ConDatosEnMemoria_DeberiaRetornarTodasLasFilasOrdenadas()
    {
        var (opciones, fabrica) = CrearOpcionesYFabricaEnMemoria();
        await SembrarLiquidacionDetallePagoAsync(
            opciones,
            new LiquidacionDetallePagoProducto
            {
                CmpFechaPagada = new DateTime(2026, 2, 5),
                NumeroPoliza = "B",
                IdGrupoProducto = 2,
                IdEstadoDePago = EstadoPagoCobradoPrueba,
                IdPagoCuota = 1
            },
            new LiquidacionDetallePagoProducto
            {
                CmpFechaPagada = new DateTime(2026, 2, 7),
                NumeroPoliza = "A",
                IdGrupoProducto = 2,
                IdEstadoDePago = EstadoPagoCobradoPrueba,
                IdPagoCuota = 2
            });

        var repositorio = new DetallePagosRepositorio(fabrica.Object, _mockLoggerPort.Object);
        var solicitud = new ReporteDetallePagosExportarRequest(
            FechaHasta: "28/02/2026",
            FechaDesde: "01/02/2026",
            GruposProducto: new List<string> { "2" });

        var lista = await repositorio.ConsultarDetallePagosParaExportarAsync(
            solicitud,
            new DateTime(2026, 2, 1),
            new DateTime(2026, 2, 28),
            CancellationToken.None);

        Assert.Equal(2, lista.Count);
        Assert.Equal("A", lista[0].NumeroPoliza);
        Assert.Equal("B", lista[1].NumeroPoliza);
    }

    [Fact]
    public async Task ObtenerTotalesDetallePagosAsync_ConFiltroGrupoProducto_DeberiaAgregarPorLinqYCompletarImpuestosTarjeta()
    {
        var (opciones, fabrica) = CrearOpcionesYFabricaEnMemoria();
        await SembrarLiquidacionDetallePagoAsync(
            opciones,
            new LiquidacionDetallePagoProducto
            {
                CmpFechaPagada = new DateTime(2026, 3, 10),
                IdGrupoProducto = 10,
                IdEstadoDePago = EstadoPagoCobradoPrueba,
                IdPagoCuota = 1,
                MedioDePago = "C",
                CmpMonto = 100m
            },
            new LiquidacionDetallePagoProducto
            {
                CmpFechaPagada = new DateTime(2026, 3, 11),
                IdGrupoProducto = 10,
                IdEstadoDePago = EstadoPagoCobradoPrueba,
                IdPagoCuota = 2,
                MedioDePago = "T",
                CmpMonto = 50m,
                CmpValorRetencion = 5m
            },
            new LiquidacionDetallePagoProducto
            {
                CmpFechaPagada = new DateTime(2026, 3, 12),
                IdGrupoProducto = 10,
                IdEstadoDePago = EstadoPagoDevolucionPrueba,
                IdPagoCuota = 3,
                MedioDePago = "C",
                CmpMonto = 20m
            });

        var repositorio = new DetallePagosRepositorio(fabrica.Object, _mockLoggerPort.Object);
        var solicitud = new ReporteDetallePagosConsultaRequest(
            FechaHasta: "31/03/2026",
            FechaDesde: "01/03/2026",
            GruposProducto: new List<string> { "10" });

        var totales = await repositorio.ObtenerTotalesDetallePagosAsync(
            solicitud,
            new DateTime(2026, 3, 1),
            new DateTime(2026, 3, 31),
            CancellationToken.None);

        Assert.Equal(3, totales.TotalRegistros);
        Assert.Equal(2, totales.TotalCobrosPeriodoCantidad);
        Assert.Equal(150m, totales.TotalCobrosPeriodoValor);
        Assert.Equal(1, totales.TotalCobrosCuentasCantidad);
        Assert.Equal(100m, totales.TotalCobrosCuentasValor);
        Assert.Equal(1, totales.TotalCobrosTarjetasCantidad);
        Assert.Equal(50m, totales.TotalCobrosTarjetasValor);
        Assert.Equal(1, totales.TotalImpuestosCantidad);
        Assert.Equal(5m, totales.TotalImpuestosValor);
        Assert.Equal(45m, totales.PrimaTotalTarjetasValor);
        Assert.Equal(1, totales.TotalDevolucionesCantidad);
        Assert.Equal(-20m, totales.TotalDevolucionesValor);
    }

    [Fact]
    public async Task ConsultarDetallePagosAsync_ConFiltroSponsorYGrupoProducto_DeberiaRetornarInterseccion()
    {
        var (opciones, fabrica) = CrearOpcionesYFabricaEnMemoria();
        await SembrarLiquidacionDetallePagoAsync(
            opciones,
            new LiquidacionDetallePagoProducto
            {
                CmpFechaPagada = new DateTime(2026, 4, 1),
                IdSponsor = 7,
                IdGrupoProducto = 1,
                IdEstadoDePago = EstadoPagoCobradoPrueba,
                IdPagoCuota = 1
            },
            new LiquidacionDetallePagoProducto
            {
                CmpFechaPagada = new DateTime(2026, 4, 2),
                IdSponsor = 8,
                IdGrupoProducto = 1,
                IdEstadoDePago = EstadoPagoCobradoPrueba,
                IdPagoCuota = 2
            });

        var repositorio = new DetallePagosRepositorio(fabrica.Object, _mockLoggerPort.Object);
        var solicitud = new ReporteDetallePagosConsultaRequest(
            FechaHasta: "30/04/2026",
            FechaDesde: "01/04/2026",
            Sponsors: new List<string> { "8" },
            GruposProducto: new List<string> { "1" });

        var (datos, total) = await repositorio.ConsultarDetallePagosAsync(
            solicitud,
            new DateTime(2026, 4, 1),
            new DateTime(2026, 4, 30),
            pagina: 1,
            tamanoPagina: 10,
            CancellationToken.None);

        Assert.Equal(1, total);
        Assert.Single(datos);
        Assert.NotNull(datos[0].IdSponsor);
        Assert.Equal((short)8, datos[0].IdSponsor!.Value);
    }
}
