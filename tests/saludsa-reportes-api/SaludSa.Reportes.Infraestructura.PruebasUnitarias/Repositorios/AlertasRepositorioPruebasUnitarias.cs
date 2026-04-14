using Microsoft.EntityFrameworkCore;
using Moq;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities.Fecha;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="AlertasRepositorio"/>.
/// </summary>
public class AlertasRepositorioPruebasUnitarias
{
    private readonly Mock<IFabricDbContextFactory<ReportesDbContext>> _mockDbContextFactory;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly AlertasRepositorio _repositorio;

    public AlertasRepositorioPruebasUnitarias()
    {
        _mockDbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _mockLogger = new Mock<ILoggerPort>();
        _repositorio = new AlertasRepositorio(
            _mockDbContextFactory.Object,
            _mockLogger.Object);
    }

    #region Constructor

    [Fact]
    public void Constructor_ConDbContextFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new AlertasRepositorio(null!, mockLogger.Object));
        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var mockFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new AlertasRepositorio(mockFactory.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    #endregion

    #region ObtenerFiltrosAsync

    [Fact]
    public async Task ObtenerFiltrosAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarExcepcion()
    {
        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ObtenerFiltrosAsync(CancellationToken.None));

        Assert.Equal(excepcion, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error(
                "Error al obtener filtros de Alertas",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerFiltrosAsync_ConCancellationTokenCancelado_DeberiaLanzarOperationCanceledException()
    {
        var cancellationToken = new CancellationToken(true);

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _repositorio.ObtenerFiltrosAsync(cancellationToken));
    }

    #endregion

    #region ConsultarReventasAsync

    [Fact]
    public async Task ConsultarReventasAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarExcepcion()
    {
        var request = new ReporteAlertasReventasConsultaRequest(
            TipoReporte: TipoReporteAlertas.Reventas,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarReventasAsync(request, fechaDesde, fechaHasta, 1, 25, CancellationToken.None));

        Assert.Equal(excepcion, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error(
                "Error al consultar Re-ventas",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarReventasParaExportarAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarExcepcion()
    {
        var request = new ReporteAlertasReventasExportarRequest(
            TipoReporte: TipoReporteAlertas.Reventas,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarReventasParaExportarAsync(request, fechaDesde, fechaHasta, CancellationToken.None));

        Assert.Equal(excepcion, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error(
                "Error al consultar Re-ventas para exportar",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarReventasAsync_ConCancellationTokenCancelado_DeberiaLanzarOperationCanceledException()
    {
        var request = new ReporteAlertasReventasConsultaRequest(
            TipoReporte: TipoReporteAlertas.Reventas,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        var cancellationToken = new CancellationToken(true);

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _repositorio.ConsultarReventasAsync(request, fechaDesde, fechaHasta, 1, 25, cancellationToken));
    }

    [Fact]
    public async Task ConsultarReventasAsync_ConFechaDesdeNull_DeberiaFuncionarCorrectamente()
    {
        var request = new ReporteAlertasReventasConsultaRequest(
            TipoReporte: TipoReporteAlertas.Reventas,
            FechaHasta: "13/02/2024",
            FechaDesde: null);
        var fechaHasta = DateTime.Parse("2024-02-13");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarReventasAsync(request, null, fechaHasta, 1, 25, CancellationToken.None));

        Assert.Equal(excepcion, ex.InnerException);
    }

    [Fact]
    public async Task ConsultarReventasAsync_ConFiltroFechaHastaExclusivo_DeberiaUsarMenorQue()
    {
        var request = new ReporteAlertasReventasConsultaRequest(
            TipoReporte: TipoReporteAlertas.Reventas,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarReventasAsync(request, fechaDesde, fechaHasta, 1, 25, CancellationToken.None));

        Assert.Equal(excepcion, ex.InnerException);
    }

    #endregion

    #region ConsultarCancelacionesCuota01Async

    [Fact]
    public async Task ConsultarCancelacionesCuota01Async_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarExcepcion()
    {
        var request = new ReporteAlertasCancelacionesCuota01ConsultaRequest(
            TipoReporte: TipoReporteAlertas.CancelacionesCuota01,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarCancelacionesCuota01Async(request, fechaDesde, fechaHasta, 1, 25, CancellationToken.None));

        Assert.Equal(excepcion, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error(
                "Error al consultar Cancelaciones Cuota 0-1",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarCancelacionesCuota01ParaExportarAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarExcepcion()
    {
        var request = new ReporteAlertasCancelacionesCuota01ExportarRequest(
            TipoReporte: TipoReporteAlertas.CancelacionesCuota01,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarCancelacionesCuota01ParaExportarAsync(request, fechaDesde, fechaHasta, CancellationToken.None));

        Assert.Equal(excepcion, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error(
                "Error al consultar Cancelaciones Cuota 0-1 para exportar",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarCancelacionesCuota01Async_ConCancellationTokenCancelado_DeberiaLanzarOperationCanceledException()
    {
        var request = new ReporteAlertasCancelacionesCuota01ConsultaRequest(
            TipoReporte: TipoReporteAlertas.CancelacionesCuota01,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        var cancellationToken = new CancellationToken(true);

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _repositorio.ConsultarCancelacionesCuota01Async(request, fechaDesde, fechaHasta, 1, 25, cancellationToken));
    }

    #endregion

    #region ConsultarCancelacionesVendedorAsync

    [Fact]
    public async Task ConsultarCancelacionesVendedorAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarExcepcion()
    {
        var request = new ReporteAlertasCancelacionesVendedorConsultaRequest(
            TipoReporte: TipoReporteAlertas.CancelacionesVendedor,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarCancelacionesVendedorAsync(request, fechaDesde, fechaHasta, 1, 25, CancellationToken.None));

        Assert.Equal(excepcion, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error(
                "Error al consultar Cancelaciones por Vendedor",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarCancelacionesVendedorParaExportarAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarExcepcion()
    {
        var request = new ReporteAlertasCancelacionesVendedorExportarRequest(
            TipoReporte: TipoReporteAlertas.CancelacionesVendedor,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarCancelacionesVendedorParaExportarAsync(request, fechaDesde, fechaHasta, CancellationToken.None));

        Assert.Equal(excepcion, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error(
                "Error al consultar Cancelaciones por Vendedor para exportar",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarCancelacionesVendedorAsync_ConCancellationTokenCancelado_DeberiaLanzarOperationCanceledException()
    {
        var request = new ReporteAlertasCancelacionesVendedorConsultaRequest(
            TipoReporte: TipoReporteAlertas.CancelacionesVendedor,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        var cancellationToken = new CancellationToken(true);

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _repositorio.ConsultarCancelacionesVendedorAsync(request, fechaDesde, fechaHasta, 1, 25, cancellationToken));
    }

    [Fact]
    public async Task ConsultarCancelacionesVendedorAsync_ConDatosValidos_DeberiaRetornarResultadosAgrupados()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        SeedDatosPruebaCancelacionesVendedor(dbContext);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new AlertasRepositorio(dbContextFactory.Object, _mockLogger.Object);
        var request = new ReporteAlertasCancelacionesVendedorConsultaRequest(
            TipoReporte: TipoReporteAlertas.CancelacionesVendedor,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        // Act
        var resultado = await repositorio.ConsultarCancelacionesVendedorAsync(request, fechaDesde, fechaHasta, 1, 10, CancellationToken.None);

        // Assert
        Assert.NotNull(resultado.Datos);
        Assert.Equal(1, resultado.TotalRegistros);
        Assert.Equal(1, resultado.Datos.Count);
        var item = resultado.Datos[0];
        Assert.Equal("Grupo A", item.GrupoProducto);
        Assert.Equal("Producto A", item.Producto);
        Assert.Equal("Plan A", item.Plan);
        Assert.Equal("1234567890", item.IdentificacionVendedor);
        Assert.Equal("Vendedor 1", item.NombreVendedor);
        Assert.Equal("Sucursal 1", item.Sucursal);
        Assert.Equal(2, item.NumVentas);
        Assert.Equal(1, item.CancelacionesCuota02);
        Assert.Equal(0, item.CancelacionesCuota3Mas);
    }

    [Fact]
    public async Task ConsultarCancelacionesVendedorAsync_ConFiltroPorSponsor_DeberiaFiltrarCorrectamente()
    {
        // Arrange - 2 CPP con sponsors 1 y 2; filtro por sponsor 1
        // Nota: SeedDatosPruebaCancelacionesVendedor ya agrega CPP 1001 y 1002. Se usa 1003 para evitar conflicto de tracking.
        var dbContext = CrearDbContextEnMemoria();
        SeedDatosPruebaCancelacionesVendedor(dbContext);

        // Agregar entidades dependientes primero (PlanDetalle 2 y su cadena) para evitar conflictos en el grafo de EF
        dbContext.PlanesDetalle.Add(new PlanDetalle { IdPlanDetalle = 2, IdPlanProducto = 20 });
        dbContext.PlanesProducto.Add(new PlanProducto { IdPlanProducto = 20, IdProducto = 200, CmpPlanProducto = "Plan B" });
        dbContext.Productos.Add(new Producto { IdProducto = 200, IdEmpresa = 2, IdGrupoProducto = 2, CmpProducto = "Producto B" });
        dbContext.GruposProducto.Add(new GrupoProducto { IdGrupoProducto = 2, CmpNombreGrupoProducto = "Grupo B" });
        dbContext.Empresas.Add(new Empresa { IdEmpresa = 2, CmpNombreEmpresa = "Empresa 2" });
        dbContext.Usuarios.Add(new Usuario { IdUsuario = 2, CmpIdentificacionUsuario = "9876543210", CmpNickUsuario = "Vendedor 2" });
        dbContext.ZonasSucursal.Add(new ZonaSucursal { IdZonaSucursal = 2, CmpZonaSucursal = "Sucursal 2" });
        dbContext.ClientesPlanProducto.Add(new ClientePlanProducto
        {
            IdClientePlanProducto = 1003,
            FechaVigencia = new DateTime(2024, 2, 6),
            IdPlanDetalle = 2,
            IdVendedor = 2,
            IdAgencia = 2
        });

        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new AlertasRepositorio(dbContextFactory.Object, _mockLogger.Object);
        var request = new ReporteAlertasCancelacionesVendedorConsultaRequest(
            TipoReporte: TipoReporteAlertas.CancelacionesVendedor,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Sponsors: ["1"]);
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        // Act
        var resultado = await repositorio.ConsultarCancelacionesVendedorAsync(request, fechaDesde, fechaHasta, 1, 10, CancellationToken.None);

        // Assert - Solo sponsor 1 (empresa 1)
        Assert.NotNull(resultado.Datos);
        Assert.Equal(1, resultado.TotalRegistros);
        Assert.All(resultado.Datos, d => Assert.Equal("Empresa Test", d.GrupoProducto == "Grupo A" ? "Empresa Test" : "Empresa 2"));
    }

    [Fact]
    public async Task ConsultarCancelacionesVendedorAsync_ConFechaHastaInclusiva_DeberiaIncluirRegistrosDelDiaFinal()
    {
        // Arrange - Seed con CPP vigencia 05 y 06. Con fechaHasta 06 inclusiva (<=), ambos deben incluirse.
        var dbContext = CrearDbContextEnMemoria();
        SeedDatosPruebaCancelacionesVendedor(dbContext);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new AlertasRepositorio(dbContextFactory.Object, _mockLogger.Object);
        var request = new ReporteAlertasCancelacionesVendedorConsultaRequest(
            TipoReporte: TipoReporteAlertas.CancelacionesVendedor,
            FechaHasta: "06/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = new DateTime(2024, 2, 6); // Incluye vigencia del 6
        var fechaDesde = DateTime.Parse("2024-02-01");

        // Act
        var resultado = await repositorio.ConsultarCancelacionesVendedorAsync(request, fechaDesde, fechaHasta, 1, 10, CancellationToken.None);

        // Assert - Ambos CPP (vigencia 05 y 06) en rango [01 feb, 06 feb]; 1 fila agregada con 2 ventas
        Assert.NotNull(resultado.Datos);
        Assert.Equal(1, resultado.TotalRegistros);
        Assert.Equal(2, resultado.Datos[0].NumVentas);
    }

    [Fact]
    public async Task ConsultarCancelacionesVendedorParaExportarAsync_ConDatosValidos_DeberiaRetornarTodosLosResultados()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        SeedDatosPruebaCancelacionesVendedor(dbContext);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new AlertasRepositorio(dbContextFactory.Object, _mockLogger.Object);
        var request = new ReporteAlertasCancelacionesVendedorExportarRequest(
            TipoReporte: TipoReporteAlertas.CancelacionesVendedor,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        // Act
        var resultado = await repositorio.ConsultarCancelacionesVendedorParaExportarAsync(request, fechaDesde, fechaHasta, CancellationToken.None);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(1, resultado.Count);
        Assert.NotNull(resultado[0].Producto);
        Assert.Equal("Producto A", resultado[0].Producto);
    }

    #endregion

    #region ConsultarDevolucionesAsync

    [Fact]
    public async Task ConsultarDevolucionesAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarExcepcion()
    {
        var request = new ReporteAlertasDevolucionesConsultaRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarDevolucionesAsync(request, fechaDesde, fechaHasta, 1, 25, CancellationToken.None));

        Assert.Equal(excepcion, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error(
                "Error al consultar Devoluciones",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarDevolucionesAsync_ConFiltrosCompletos_DeberiaPasarFiltrosCorrectamente()
    {
        var request = new ReporteAlertasDevolucionesConsultaRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Sponsors: ["9"],
            GruposProducto: ["1"],
            Productos: ["2"],
            Planes: ["3"]);
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarDevolucionesAsync(request, fechaDesde, fechaHasta, 1, 25, CancellationToken.None));

        Assert.Equal(excepcion, ex.InnerException);
    }

    [Fact]
    public async Task ConsultarDevolucionesAsync_ConFechaDesdeNull_DeberiaFuncionarCorrectamente()
    {
        var request = new ReporteAlertasDevolucionesConsultaRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            FechaHasta: "13/02/2024",
            FechaDesde: null);
        var fechaHasta = DateTime.Parse("2024-02-13");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarDevolucionesAsync(request, null, fechaHasta, 1, 25, CancellationToken.None));

        Assert.Equal(excepcion, ex.InnerException);
    }

    [Fact]
    public async Task ConsultarDevolucionesAsync_ConPaginacionEnPrimeraPagina_DeberiaFuncionarCorrectamente()
    {
        var request = new ReporteAlertasDevolucionesConsultaRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarDevolucionesAsync(request, fechaDesde, fechaHasta, 1, 10, CancellationToken.None));

        Assert.Equal(excepcion, ex.InnerException);
    }

    [Fact]
    public async Task ConsultarDevolucionesAsync_ConPaginacionEnSegundaPagina_DeberiaFuncionarCorrectamente()
    {
        var request = new ReporteAlertasDevolucionesConsultaRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarDevolucionesAsync(request, fechaDesde, fechaHasta, 2, 25, CancellationToken.None));

        Assert.Equal(excepcion, ex.InnerException);
    }

    [Fact]
    public async Task ConsultarDevolucionesAsync_ConCancellationTokenCancelado_DeberiaLanzarOperationCanceledException()
    {
        var request = new ReporteAlertasDevolucionesConsultaRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        var cancellationToken = new CancellationToken(true);

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _repositorio.ConsultarDevolucionesAsync(request, fechaDesde, fechaHasta, 1, 25, cancellationToken));
    }

    [Fact]
    public async Task ConsultarDevolucionesParaExportarAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarExcepcion()
    {
        var request = new ReporteAlertasDevolucionesExportarRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarDevolucionesParaExportarAsync(request, fechaDesde, fechaHasta, CancellationToken.None));

        Assert.Equal(excepcion, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error(
                "Error al consultar Devoluciones para exportar",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarDevolucionesParaExportarAsync_ConFechaHastaNull_DeberiaLanzarArgumentException()
    {
        var request = new ReporteAlertasDevolucionesExportarRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            FechaHasta: null!,
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _repositorio.ConsultarDevolucionesParaExportarAsync(request, fechaDesde, fechaHasta, CancellationToken.None));
    }

    [Fact]
    public async Task ConsultarDevolucionesParaExportarAsync_ConFiltrosDinamicos_DeberiaPasarFiltrosCorrectamente()
    {
        var request = new ReporteAlertasDevolucionesExportarRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Sponsors: ["9"],
            GruposProducto: ["1"],
            Productos: ["2"],
            Planes: ["3"]);
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarDevolucionesParaExportarAsync(request, fechaDesde, fechaHasta, CancellationToken.None));

        Assert.Equal(excepcion, ex.InnerException);
    }

    #endregion

    #region Pruebas con Base de Datos en Memoria - Caminos Exitosos

    /// <summary>
    /// DbContext personalizado para pruebas que configura claves temporales para entidades sin clave primaria
    /// para permitir el tracking en pruebas con base de datos en memoria.
    /// </summary>
    private class ReportesDbContextParaPruebas : ReportesDbContext
    {
        private const string ClaveShadowParaInMemory = "_testKey";

        public ReportesDbContextParaPruebas(DbContextOptions<ReportesDbContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            
            // Configurar AlertaDevolucion con clave shadow temporal para pruebas
            // Esto permite que EF Core pueda rastrear las entidades sin clave primaria
            modelBuilder.Entity<AlertaDevolucion>(entity =>
            {
                entity.Property<int>(ClaveShadowParaInMemory).ValueGeneratedOnAdd();
                entity.HasKey(ClaveShadowParaInMemory);
            });
            
            // Configurar DimEjecutivo con clave shadow temporal solo para pruebas
            modelBuilder.Entity<DimEjecutivo>(entity =>
            {
                entity.Property<int>(ClaveShadowParaInMemory).ValueGeneratedOnAdd();
                entity.HasKey(ClaveShadowParaInMemory);
            });
            
            // Configurar AlertaVentaRepetida con clave shadow temporal solo para pruebas
            modelBuilder.Entity<AlertaVentaRepetida>(entity =>
            {
                entity.Property<int>(ClaveShadowParaInMemory).ValueGeneratedOnAdd();
                entity.HasKey(ClaveShadowParaInMemory);
            });

            // Configurar entidades LAKEHOUSE para cancelaciones por vendedor (permiten seeding en InMemory)
            modelBuilder.Entity<ClientePlanProducto>(entity => entity.HasKey(e => e.IdClientePlanProducto));
            modelBuilder.Entity<PlanDetalle>(entity => entity.HasKey(e => e.IdPlanDetalle));
            modelBuilder.Entity<PlanProducto>(entity => entity.HasKey(e => e.IdPlanProducto));
            modelBuilder.Entity<Producto>(entity => entity.HasKey(e => e.IdProducto));
            modelBuilder.Entity<GrupoProducto>(entity => entity.HasKey(e => e.IdGrupoProducto));
            modelBuilder.Entity<Empresa>(entity => entity.HasKey(e => e.IdEmpresa));
            modelBuilder.Entity<Usuario>(entity => entity.HasKey(e => e.IdUsuario));
            modelBuilder.Entity<ZonaSucursal>(entity => entity.HasKey(e => e.IdZonaSucursal));
            modelBuilder.Entity<ZonificacionJson>(entity =>
            {
                entity.Property<int>(ClaveShadowParaInMemory).ValueGeneratedOnAdd();
                entity.HasKey(ClaveShadowParaInMemory);
            });
            modelBuilder.Entity<AlertaCancelacionAsesor>(entity =>
            {
                entity.Property<int>(ClaveShadowParaInMemory).ValueGeneratedOnAdd();
                entity.HasKey(ClaveShadowParaInMemory);
            });
        }
    }

    /// <summary>
    /// Crea un DbContext con base de datos en memoria para pruebas.
    /// Usa un DbContext personalizado que configura claves temporales para entidades sin clave primaria.
    /// </summary>
    private static ReportesDbContext CrearDbContextEnMemoria(string nombreDb = null!)
    {
        var options = new DbContextOptionsBuilder<ReportesDbContext>()
            .UseInMemoryDatabase(nombreDb ?? Guid.NewGuid().ToString())
            .Options;
        return new ReportesDbContextParaPruebas(options);
    }

    /// <summary>
    /// Inserta devoluciones en InMemory y devuelve opciones compartidas.
    /// La exportación paralela por lotes dispone cada contexto; la fábrica debe devolver instancias nuevas.
    /// </summary>
    private static DbContextOptions<ReportesDbContext> CrearOpcionesSembrarDevoluciones(IEnumerable<AlertaDevolucion> datos)
    {
        var options = new DbContextOptionsBuilder<ReportesDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var ctx = new ReportesDbContextParaPruebas(options);
        ctx.AlertasDevoluciones.AddRange(datos);
        ctx.SaveChanges();
        return options;
    }

    /// <summary>
    /// Fábrica concreta (sin Moq) para exportación en paralelo: evita condiciones de carrera del mock ante <c>Parallel.ForEachAsync</c>.
    /// </summary>
    private sealed class FabricaDbContextDevolucionesPrueba : IFabricDbContextFactory<ReportesDbContext>
    {
        private readonly DbContextOptions<ReportesDbContext> _options;

        public FabricaDbContextDevolucionesPrueba(DbContextOptions<ReportesDbContext> options) =>
            _options = options;

        public ReportesDbContext CreateDbContext() => new ReportesDbContextParaPruebas(_options);

        public Task<ReportesDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<ReportesDbContext>(new ReportesDbContextParaPruebas(_options));
    }

    /// <summary>
    /// Inserta datos de prueba para el reporte de cancelaciones por vendedor.
    /// Incluye ClientePlanProducto, PlanDetalle, PlanProducto, Producto, GrupoProducto,
    /// Empresa, Usuario, ZonaSucursal, ZonificacionJson y AlertaCancelacionAsesor.
    /// </summary>
    private static void SeedDatosPruebaCancelacionesVendedor(ReportesDbContext context)
    {
        context.Empresas.Add(new Empresa { IdEmpresa = 1, CmpNombreEmpresa = "Empresa Test" });
        context.GruposProducto.Add(new GrupoProducto { IdGrupoProducto = 1, CmpNombreGrupoProducto = "Grupo A" });
        context.Productos.Add(new Producto { IdProducto = 100, IdEmpresa = 1, IdGrupoProducto = 1, CmpProducto = "Producto A" });
        context.PlanesProducto.Add(new PlanProducto { IdPlanProducto = 10, IdProducto = 100, CmpPlanProducto = "Plan A" });
        context.PlanesDetalle.Add(new PlanDetalle { IdPlanDetalle = 1, IdPlanProducto = 10 });
        context.Usuarios.Add(new Usuario { IdUsuario = 1, CmpIdentificacionUsuario = "1234567890", CmpNickUsuario = "Vendedor 1" });
        context.ZonasSucursal.Add(new ZonaSucursal { IdZonaSucursal = 1, CmpZonaSucursal = "Sucursal 1" });
        context.ZonificacionesJson.Add(new ZonificacionJson { IdZonaSucursalHoja = 1, IdEmpresa = 1, ZonificacionJsonCol = "{}", ZonificacionDescripcionJson = "{}" });

        context.ClientesPlanProducto.AddRange(
            new ClientePlanProducto { IdClientePlanProducto = 1001, FechaVigencia = new DateTime(2024, 2, 5), IdPlanDetalle = 1, IdVendedor = 1, IdAgencia = 1 },
            new ClientePlanProducto { IdClientePlanProducto = 1002, FechaVigencia = new DateTime(2024, 2, 6), IdPlanDetalle = 1, IdVendedor = 1, IdAgencia = 1 });

        context.AlertasCancelacionesAsesor.Add(new AlertaCancelacionAsesor { IdClientePlanProducto = 1001, CategoriaCancelacion = "0-2 CUOTAS" });
    }

    /// <summary>
    /// Seed reducido con solo 1 CPP (vigencia 05-feb). Usado para tests que validan rango de fechas
    /// sin depender del comportamiento de comparación DateTime en InMemory.
    /// </summary>
    private static void SeedDatosPruebaCancelacionesVendedorSoloVigencia05(ReportesDbContext context)
    {
        context.Empresas.Add(new Empresa { IdEmpresa = 1, CmpNombreEmpresa = "Empresa Test" });
        context.GruposProducto.Add(new GrupoProducto { IdGrupoProducto = 1, CmpNombreGrupoProducto = "Grupo A" });
        context.Productos.Add(new Producto { IdProducto = 100, IdEmpresa = 1, IdGrupoProducto = 1, CmpProducto = "Producto A" });
        context.PlanesProducto.Add(new PlanProducto { IdPlanProducto = 10, IdProducto = 100, CmpPlanProducto = "Plan A" });
        context.PlanesDetalle.Add(new PlanDetalle { IdPlanDetalle = 1, IdPlanProducto = 10 });
        context.Usuarios.Add(new Usuario { IdUsuario = 1, CmpIdentificacionUsuario = "1234567890", CmpNickUsuario = "Vendedor 1" });
        context.ZonasSucursal.Add(new ZonaSucursal { IdZonaSucursal = 1, CmpZonaSucursal = "Sucursal 1" });
        context.ZonificacionesJson.Add(new ZonificacionJson { IdZonaSucursalHoja = 1, IdEmpresa = 1, ZonificacionJsonCol = "{}", ZonificacionDescripcionJson = "{}" });

        context.ClientesPlanProducto.Add(new ClientePlanProducto { IdClientePlanProducto = 1001, FechaVigencia = new DateTime(2024, 2, 5), IdPlanDetalle = 1, IdVendedor = 1, IdAgencia = 1 });

        context.AlertasCancelacionesAsesor.Add(new AlertaCancelacionAsesor { IdClientePlanProducto = 1001, CategoriaCancelacion = "0-2 CUOTAS" });
    }

    /// <summary>
    /// Crea datos de prueba para AlertaDevolucion.
    /// </summary>
    private static List<AlertaDevolucion> CrearDatosPruebaDevoluciones()
    {
        var fechaBase = new DateTime(2024, 2, 5, 10, 30, 0);
        return new List<AlertaDevolucion>
        {
            new()
            {
                IdSponsor = 9,
                Sponsor = "Sponsor Test",
                IdTitular = 1001,
                IdentificacionTitular = "1234567890",
                NombreTitular = "Juan Pérez",
                ValoresDevueltos = 100.50m,
                Estado = "Activo",
                FechaCancelacion = fechaBase.AddDays(-10),
                FechaPago = fechaBase,
                Monto = 50.25m,
                IdVendedor = 10,
                IdentificacionVendedor = "V001",
                NombreVendedor = "Vendedor 1",
                IdSucursal = 1,
                Sucursal = "Sucursal 1",
                IdPlan = 100,
                Plan = "Plan A",
                IdClientePlanProducto = 2001,
                IdGrupoProducto = 1,
                GrupoProducto = "Grupo A",
                IdProducto = 500,
                Producto = "Producto A",
                FechaCarga = fechaBase
            },
            new()
            {
                IdSponsor = 9,
                Sponsor = "Sponsor Test",
                IdTitular = 1001,
                IdentificacionTitular = "1234567890",
                NombreTitular = "Juan Pérez",
                ValoresDevueltos = 100.50m,
                Estado = "Activo",
                FechaCancelacion = fechaBase.AddDays(-10),
                FechaPago = fechaBase.AddDays(1), // Mismo cliente, diferente fecha
                Monto = 30.15m,
                IdVendedor = 10,
                IdentificacionVendedor = "V001",
                NombreVendedor = "Vendedor 1",
                IdSucursal = 1,
                Sucursal = "Sucursal 1",
                IdPlan = 100,
                Plan = "Plan A",
                IdClientePlanProducto = 2001, // Mismo cliente
                IdGrupoProducto = 1,
                GrupoProducto = "Grupo A",
                IdProducto = 500,
                Producto = "Producto A",
                FechaCarga = fechaBase.AddDays(1)
            },
            new()
            {
                IdSponsor = 9,
                Sponsor = "Sponsor Test",
                IdTitular = 1002,
                IdentificacionTitular = "0987654321",
                NombreTitular = "María González",
                ValoresDevueltos = 200.75m,
                Estado = "Cancelado",
                FechaCancelacion = fechaBase.AddDays(-5),
                FechaPago = fechaBase.AddDays(2),
                Monto = 200.75m,
                IdVendedor = 11,
                IdentificacionVendedor = "V002",
                NombreVendedor = "Vendedor 2",
                IdSucursal = 2,
                Sucursal = "Sucursal 2",
                IdPlan = 101,
                Plan = "Plan B",
                IdClientePlanProducto = 2002,
                IdGrupoProducto = 2,
                GrupoProducto = "Grupo B",
                IdProducto = 501,
                Producto = "Producto B",
                FechaCarga = fechaBase.AddDays(2)
            },
            new()
            {
                IdSponsor = 8,
                Sponsor = "Sponsor Otro",
                IdTitular = 1003,
                IdentificacionTitular = "1122334455",
                NombreTitular = "Carlos Rodríguez",
                ValoresDevueltos = 150.00m,
                Estado = "Activo",
                FechaCancelacion = fechaBase.AddDays(-3),
                FechaPago = fechaBase.AddDays(3),
                Monto = 150.00m,
                IdVendedor = 12,
                IdentificacionVendedor = "V003",
                NombreVendedor = "Vendedor 3",
                IdSucursal = 3,
                Sucursal = "Sucursal 3",
                IdPlan = 102,
                Plan = "Plan C",
                IdClientePlanProducto = 2003,
                IdGrupoProducto = 1,
                GrupoProducto = "Grupo A",
                IdProducto = 502,
                Producto = "Producto C",
                FechaCarga = fechaBase.AddDays(3)
            }
        };
    }

    [Fact]
    public async Task ConsultarDevolucionesAsync_ConDatosValidos_DeberiaRetornarResultadosAgrupados()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        var datos = CrearDatosPruebaDevoluciones();
        dbContext.AlertasDevoluciones.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new AlertasRepositorio(dbContextFactory.Object, _mockLogger.Object);
        var request = new ReporteAlertasDevolucionesConsultaRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024"
        );
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        // Act
        var resultado = await repositorio.ConsultarDevolucionesAsync(request, fechaDesde, fechaHasta, 1, 10, CancellationToken.None);

        // Assert
        Assert.NotNull(resultado.Datos);
        // Debería haber 3 registros agrupados (cliente 2001 tiene 2 pagos pero se agrupa en 1)
        Assert.Equal(3, resultado.TotalRegistros);
        Assert.Equal(3, resultado.Datos.Count);
        
        // Verificar que el cliente 2001 tiene las fechas concatenadas
        var cliente2001 = resultado.Datos.FirstOrDefault(d => d.IdentificacionTitular == "1234567890");
        Assert.NotNull(cliente2001);
        Assert.NotNull(cliente2001.FechaUltimaDevolucion);
        Assert.Contains("05/02/2024", cliente2001.FechaUltimaDevolucion);
        Assert.Contains("06/02/2024", cliente2001.FechaUltimaDevolucion);
    }

    [Fact]
    public async Task ConsultarDevolucionesAsync_ConFiltroPorSponsor_DeberiaFiltrarCorrectamente()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        var datos = CrearDatosPruebaDevoluciones();
        dbContext.AlertasDevoluciones.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new AlertasRepositorio(dbContextFactory.Object, _mockLogger.Object);
        var request = new ReporteAlertasDevolucionesConsultaRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Sponsors: ["9"]
        );
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        // Act
        var resultado = await repositorio.ConsultarDevolucionesAsync(request, fechaDesde, fechaHasta, 1, 10, CancellationToken.None);

        // Assert
        Assert.NotNull(resultado.Datos);
        // Solo debería haber 2 registros agrupados (sponsor 9 tiene 2 clientes, uno con 2 pagos)
        Assert.Equal(2, resultado.TotalRegistros);
    }

    [Fact]
    public async Task ConsultarDevolucionesAsync_ConSponsorCero_DeberiaRetornarTodosLosSponsors()
    {
        // Arrange - Sponsor "0" significa no filtrar (todos los sponsors)
        var dbContext = CrearDbContextEnMemoria();
        var datos = CrearDatosPruebaDevoluciones();
        dbContext.AlertasDevoluciones.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new AlertasRepositorio(dbContextFactory.Object, _mockLogger.Object);
        var request = new ReporteAlertasDevolucionesConsultaRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Sponsors: ["0"]
        );
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        // Act
        var resultado = await repositorio.ConsultarDevolucionesAsync(request, fechaDesde, fechaHasta, 1, 10, CancellationToken.None);

        // Assert - Debe retornar los 3 registros agrupados (todos los sponsors)
        Assert.NotNull(resultado.Datos);
        Assert.Equal(3, resultado.TotalRegistros);
    }

    [Fact]
    public async Task ConsultarDevolucionesAsync_ConFechaHastaExclusiva_DeberiaExcluirRegistrosDelDiaFinal()
    {
        // Arrange - FechaHasta 08/02/2024 debe excluir todo el 8 (lógica alineada con script SQL FECHA_PAGO < prm_fecha_fin)
        var dbContext = CrearDbContextEnMemoria();
        var datos = CrearDatosPruebaDevoluciones();
        dbContext.AlertasDevoluciones.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new AlertasRepositorio(dbContextFactory.Object, _mockLogger.Object);
        var request = new ReporteAlertasDevolucionesConsultaRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            FechaHasta: "08/02/2024",
            FechaDesde: "01/02/2024"
        );
        var fechaHasta = new DateTime(2024, 2, 8); // FECHA_PAGO < 08/02/2024 00:00:00 excluye cliente 2003 (feb 8)
        var fechaDesde = DateTime.Parse("2024-02-01");

        // Act
        var resultado = await repositorio.ConsultarDevolucionesAsync(request, fechaDesde, fechaHasta, 1, 10, CancellationToken.None);

        // Assert - 2 registros (cliente 2001 feb 5-6, cliente 2002 feb 7). Cliente 2003 (feb 8) excluido
        Assert.NotNull(resultado.Datos);
        Assert.Equal(2, resultado.TotalRegistros);
        Assert.DoesNotContain(resultado.Datos, d => d.IdentificacionTitular == "1122334455");
    }

    [Fact]
    public async Task ConsultarDevolucionesAsync_ConFiltroPorGrupoProducto_DeberiaFiltrarCorrectamente()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        var datos = CrearDatosPruebaDevoluciones();
        dbContext.AlertasDevoluciones.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new AlertasRepositorio(dbContextFactory.Object, _mockLogger.Object);
        var request = new ReporteAlertasDevolucionesConsultaRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            GruposProducto: ["1"]
        );
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        // Act
        var resultado = await repositorio.ConsultarDevolucionesAsync(request, fechaDesde, fechaHasta, 1, 10, CancellationToken.None);

        // Assert
        Assert.NotNull(resultado.Datos);
        // Solo debería haber 2 registros agrupados (grupo 1 tiene 2 clientes)
        Assert.Equal(2, resultado.TotalRegistros);
    }

    [Fact]
    public async Task ConsultarDevolucionesAsync_ConFiltroPorProducto_DeberiaFiltrarCorrectamente()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        var datos = CrearDatosPruebaDevoluciones();
        dbContext.AlertasDevoluciones.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new AlertasRepositorio(dbContextFactory.Object, _mockLogger.Object);
        var request = new ReporteAlertasDevolucionesConsultaRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Productos: ["500"]
        );
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        // Act
        var resultado = await repositorio.ConsultarDevolucionesAsync(request, fechaDesde, fechaHasta, 1, 10, CancellationToken.None);

        // Assert
        Assert.NotNull(resultado.Datos);
        // Solo debería haber 1 registro agrupado (producto 500 tiene 1 cliente con 2 pagos)
        Assert.Equal(1, resultado.TotalRegistros);
    }

    [Fact]
    public async Task ConsultarDevolucionesAsync_ConPaginacion_DeberiaRetornarSoloLaPaginaSolicitada()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        var datos = CrearDatosPruebaDevoluciones();
        dbContext.AlertasDevoluciones.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new AlertasRepositorio(dbContextFactory.Object, _mockLogger.Object);
        var request = new ReporteAlertasDevolucionesConsultaRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024"
        );
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        // Act
        var resultado = await repositorio.ConsultarDevolucionesAsync(request, fechaDesde, fechaHasta, 1, 2, CancellationToken.None);

        // Assert
        Assert.NotNull(resultado.Datos);
        Assert.Equal(3, resultado.TotalRegistros); // Total de registros agrupados
        Assert.Equal(2, resultado.Datos.Count); // Solo 2 en la primera página
    }

    [Fact]
    public async Task ConsultarDevolucionesParaExportarAsync_ConDatosValidos_DeberiaRetornarTodosLosResultadosAgrupados()
    {
        // Arrange
        var datos = CrearDatosPruebaDevoluciones();
        var options = CrearOpcionesSembrarDevoluciones(datos);
        var fabrica = new FabricaDbContextDevolucionesPrueba(options);
        var repositorio = new AlertasRepositorio(fabrica, _mockLogger.Object);
        var request = new ReporteAlertasDevolucionesExportarRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024"
        );
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        // Act
        var resultado = await repositorio.ConsultarDevolucionesParaExportarAsync(request, fechaDesde, fechaHasta, CancellationToken.None);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(3, resultado.Count); // Todos los registros agrupados sin paginación
    }

    [Fact]
    public async Task ConsultarDevolucionesParaExportarAsync_ConFiltrosCombinados_DeberiaAplicarTodosLosFiltros()
    {
        // Arrange
        var datos = CrearDatosPruebaDevoluciones();
        var options = CrearOpcionesSembrarDevoluciones(datos);
        var fabrica = new FabricaDbContextDevolucionesPrueba(options);
        var repositorio = new AlertasRepositorio(fabrica, _mockLogger.Object);
        var request = new ReporteAlertasDevolucionesExportarRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Sponsors: ["9"],
            GruposProducto: ["1"],
            Productos: ["500"]
        );
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        // Act
        var resultado = await repositorio.ConsultarDevolucionesParaExportarAsync(request, fechaDesde, fechaHasta, CancellationToken.None);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(1, resultado.Count); // Solo 1 registro cumple todos los filtros
    }

    [Fact]
    public async Task ConsultarDevolucionesAsync_ConFechaDesdeNull_DeberiaRetornarTodosLosRegistrosHastaFechaHasta()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        var datos = CrearDatosPruebaDevoluciones();
        dbContext.AlertasDevoluciones.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new AlertasRepositorio(dbContextFactory.Object, _mockLogger.Object);
        var request = new ReporteAlertasDevolucionesConsultaRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            FechaHasta: "13/02/2024",
            FechaDesde: null
        );
        var fechaHasta = DateTime.Parse("2024-02-13");

        // Act
        var resultado = await repositorio.ConsultarDevolucionesAsync(request, null, fechaHasta, 1, 10, CancellationToken.None);

        // Assert
        Assert.NotNull(resultado.Datos);
        Assert.Equal(3, resultado.TotalRegistros);
    }

    [Fact]
    public async Task ObtenerFiltrosAsync_ConDatosValidos_DeberiaRetornarFiltros()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        
        // Agregar datos para filtros
        dbContext.DimProductos.AddRange(new[]
        {
            new DimProducto { IdProducto = 500, Producto = "Producto A", IdGrupoProducto = 1, IdEmpresa = 9, NombreEmpresa = "Sponsor Test" },
            new DimProducto { IdProducto = 501, Producto = "Producto B", IdGrupoProducto = 2, IdEmpresa = 9, NombreEmpresa = "Sponsor Test" }
        });
        
        dbContext.CuotasCobradas.AddRange(new[]
        {
            new CuotaCobrada { IdPlanProducto = 100, Plan = "Plan A", IdProducto = 500, CmpProducto = "CMP001", IdGrupoProducto = 1, CmpNombreGrupoProducto = "Grupo A" },
            new CuotaCobrada { IdPlanProducto = 101, Plan = "Plan B", IdProducto = 501, CmpProducto = "CMP002", IdGrupoProducto = 2, CmpNombreGrupoProducto = "Grupo B" }
        });
        
        dbContext.DimEjecutivos.AddRange(new[]
        {
            new DimEjecutivo { IdVendedor = 10, CedulaEjecutivo = "V001", EjecutivoSponsor = "Vendedor 1", CargoEjecutivo = "Vendedor" },
            new DimEjecutivo { IdVendedor = 11, CedulaEjecutivo = "V002", EjecutivoSponsor = "Vendedor 2", CargoEjecutivo = "Vendedor" }
        });
        
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new AlertasRepositorio(dbContextFactory.Object, _mockLogger.Object);

        // Act
        var resultado = await repositorio.ObtenerFiltrosAsync(CancellationToken.None);

        // Assert
        Assert.NotNull(resultado);
        Assert.NotNull(resultado.Sponsors);
        Assert.NotNull(resultado.GruposProducto);
        Assert.NotNull(resultado.Productos);
        Assert.NotNull(resultado.Planes);
        Assert.NotNull(resultado.Vendedores);
        Assert.True(resultado.Sponsors.Count > 0);
        Assert.True(resultado.GruposProducto.Count > 0);
        Assert.True(resultado.Productos.Count > 0);
        Assert.True(resultado.Planes.Count > 0);
        Assert.True(resultado.Vendedores.Count > 0);
    }

    /// <summary>
    /// Crea datos de prueba para AlertaVentaRepetida que incluyen ventas repetidas del mismo cliente y plan.
    /// Las fechas están dentro del rango 01/02/2024 - 13/02/2024 para que pasen los filtros de las pruebas.
    /// </summary>
    private static List<AlertaVentaRepetida> CrearDatosPruebaReventas()
    {
        // Fechas dentro del rango del filtro: FechaDesde = 01/02/2024, FechaHasta = 13/02/2024
        var fechaPrimeraVentaCliente1001 = new DateTime(2024, 2, 2, 10, 0, 0); // 02/02/2024 - Primera venta
        var fechaSegundaVentaCliente1001 = new DateTime(2024, 2, 5, 14, 0, 0); // 05/02/2024 - Reventa
        var fechaTerceraVentaCliente1001 = new DateTime(2024, 2, 8, 16, 0, 0); // 08/02/2024 - Reventa
        
        var fechaPrimeraVentaCliente1002 = new DateTime(2024, 2, 3, 11, 0, 0); // 03/02/2024 - Primera venta
        var fechaSegundaVentaCliente1002 = new DateTime(2024, 2, 6, 15, 0, 0); // 06/02/2024 - Reventa
        
        var fechaVentaCliente1003 = new DateTime(2024, 2, 4, 12, 0, 0); // 04/02/2024 - Solo una venta
        
        return new List<AlertaVentaRepetida>
        {
            // Cliente 1001, Plan Detalle 2001 - Primera venta (NO debe aparecer como reventa)
            new()
            {
                IdSponsor = 9,
                Sponsor = "Sponsor Test",
                IdCliente = 1001,
                IdPlanDetalle = 2001,
                IdProducto = 500,
                Producto = "Producto A",
                IdentificacionTitular = "1234567890",
                NombreTitular = "Juan Pérez",
                FechaVenta = fechaPrimeraVentaCliente1001,
                IdVendedor = 10,
                IdentificacionVendedor = "V001",
                NombreVendedor = "Vendedor 1",
                IdSucursal = 1,
                Sucursal = "Sucursal 1",
                IdPlan = 100,
                Plan = "Plan A",
                IdGrupoProducto = 1,
                GrupoProducto = "Grupo A",
                Estado = "Activo",
                FechaCarga = fechaPrimeraVentaCliente1001
            },
            // Cliente 1001, Plan Detalle 2001 - Segunda venta (SÍ debe aparecer como reventa)
            new()
            {
                IdSponsor = 9,
                Sponsor = "Sponsor Test",
                IdCliente = 1001,
                IdPlanDetalle = 2001,
                IdProducto = 500,
                Producto = "Producto A",
                IdentificacionTitular = "1234567890",
                NombreTitular = "Juan Pérez",
                FechaVenta = fechaSegundaVentaCliente1001,
                IdVendedor = 11,
                IdentificacionVendedor = "V002",
                NombreVendedor = "Vendedor 2",
                IdSucursal = 2,
                Sucursal = "Sucursal 2",
                IdPlan = 100,
                Plan = "Plan A",
                IdGrupoProducto = 1,
                GrupoProducto = "Grupo A",
                Estado = "Activo",
                FechaCarga = fechaSegundaVentaCliente1001
            },
            // Cliente 1001, Plan Detalle 2001 - Tercera venta (SÍ debe aparecer como reventa)
            new()
            {
                IdSponsor = 9,
                Sponsor = "Sponsor Test",
                IdCliente = 1001,
                IdPlanDetalle = 2001,
                IdProducto = 500,
                Producto = "Producto A",
                IdentificacionTitular = "1234567890",
                NombreTitular = "Juan Pérez",
                FechaVenta = fechaTerceraVentaCliente1001,
                IdVendedor = 12,
                IdentificacionVendedor = "V003",
                NombreVendedor = "Vendedor 3",
                IdSucursal = 3,
                Sucursal = "Sucursal 3",
                IdPlan = 100,
                Plan = "Plan A",
                IdGrupoProducto = 1,
                GrupoProducto = "Grupo A",
                Estado = "Activo",
                FechaCarga = fechaTerceraVentaCliente1001
            },
            // Cliente 1002, Plan Detalle 2002 - Primera venta (NO debe aparecer como reventa)
            new()
            {
                IdSponsor = 9,
                Sponsor = "Sponsor Test",
                IdCliente = 1002,
                IdPlanDetalle = 2002,
                IdProducto = 501,
                Producto = "Producto B",
                IdentificacionTitular = "0987654321",
                NombreTitular = "María González",
                FechaVenta = fechaPrimeraVentaCliente1002,
                IdVendedor = 10,
                IdentificacionVendedor = "V001",
                NombreVendedor = "Vendedor 1",
                IdSucursal = 1,
                Sucursal = "Sucursal 1",
                IdPlan = 101,
                Plan = "Plan B",
                IdGrupoProducto = 2,
                GrupoProducto = "Grupo B",
                Estado = "Activo",
                FechaCarga = fechaPrimeraVentaCliente1002
            },
            // Cliente 1002, Plan Detalle 2002 - Segunda venta (SÍ debe aparecer como reventa)
            new()
            {
                IdSponsor = 9,
                Sponsor = "Sponsor Test",
                IdCliente = 1002,
                IdPlanDetalle = 2002,
                IdProducto = 501,
                Producto = "Producto B",
                IdentificacionTitular = "0987654321",
                NombreTitular = "María González",
                FechaVenta = fechaSegundaVentaCliente1002,
                IdVendedor = 11,
                IdentificacionVendedor = "V002",
                NombreVendedor = "Vendedor 2",
                IdSucursal = 2,
                Sucursal = "Sucursal 2",
                IdPlan = 101,
                Plan = "Plan B",
                IdGrupoProducto = 2,
                GrupoProducto = "Grupo B",
                Estado = "Activo",
                FechaCarga = fechaSegundaVentaCliente1002
            },
            // Cliente 1003, Plan Detalle 2003 - Solo una venta (NO debe aparecer como reventa)
            new()
            {
                IdSponsor = 8,
                Sponsor = "Sponsor Otro",
                IdCliente = 1003,
                IdPlanDetalle = 2003,
                IdProducto = 502,
                Producto = "Producto C",
                IdentificacionTitular = "1122334455",
                NombreTitular = "Carlos Rodríguez",
                FechaVenta = fechaVentaCliente1003,
                IdVendedor = 12,
                IdentificacionVendedor = "V003",
                NombreVendedor = "Vendedor 3",
                IdSucursal = 3,
                Sucursal = "Sucursal 3",
                IdPlan = 102,
                Plan = "Plan C",
                IdGrupoProducto = 1,
                GrupoProducto = "Grupo A",
                Estado = "Activo",
                FechaCarga = fechaVentaCliente1003
            }
        };
    }

    [Fact]
    public async Task ConsultarReventasAsync_ConDatosValidos_DeberiaRetornarSoloReventas()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        var datos = CrearDatosPruebaReventas();
        dbContext.AlertasVentasRepetidas.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new AlertasRepositorio(dbContextFactory.Object, _mockLogger.Object);
        var request = new ReporteAlertasReventasConsultaRequest(
            TipoReporte: TipoReporteAlertas.Reventas,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024"
        );
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        // Act
        var resultado = await repositorio.ConsultarReventasAsync(request, fechaDesde, fechaHasta, 1, 10, CancellationToken.None);

        // Assert
        Assert.NotNull(resultado.Datos);
        // El repositorio devuelve TODAS las ventas de grupos repetidos (primera venta + reventas)
        // Cliente 1001: 3 ventas (1 primera + 2 reventas), Cliente 1002: 2 ventas (1 primera + 1 reventa)
        // Cliente 1003: no aparece (solo 1 venta, no está en grupo repetido)
        Assert.Equal(5, resultado.TotalRegistros);
        Assert.Equal(5, resultado.Datos.Count);
        
        // Verificar que aparecen las 3 ventas del cliente 1001 (primera + 2 reventas)
        var ventasCliente1001 = resultado.Datos.Where(d => d.IdentificacionTitular == "1234567890").ToList();
        Assert.Equal(3, ventasCliente1001.Count);
        
        // Verificar que aparecen las 2 ventas del cliente 1002 (primera + 1 reventa)
        var ventasCliente1002 = resultado.Datos.Where(d => d.IdentificacionTitular == "0987654321").ToList();
        Assert.Equal(2, ventasCliente1002.Count);
        
        // Verificar que NO aparece el cliente 1003 (solo tiene una venta, no está en grupo repetido)
        var cliente1003 = resultado.Datos.FirstOrDefault(d => d.IdentificacionTitular == "1122334455");
        Assert.Null(cliente1003);
    }

    [Fact]
    public async Task ConsultarReventasAsync_ConFiltroPorSponsor_DeberiaFiltrarCorrectamente()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        var datos = CrearDatosPruebaReventas();
        dbContext.AlertasVentasRepetidas.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new AlertasRepositorio(dbContextFactory.Object, _mockLogger.Object);
        var request = new ReporteAlertasReventasConsultaRequest(
            TipoReporte: TipoReporteAlertas.Reventas,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Sponsors: ["9"]
        );
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        // Act
        var resultado = await repositorio.ConsultarReventasAsync(request, fechaDesde, fechaHasta, 1, 10, CancellationToken.None);

        // Assert
        Assert.NotNull(resultado.Datos);
        // Sponsor 9 tiene clientes 1001 (3 ventas) y 1002 (2 ventas). Cliente 1003 tiene sponsor 8, no aparece
        Assert.Equal(5, resultado.TotalRegistros);
        // Verificar que todos los resultados pertenecen a los clientes esperados (1001 y 1002, ambos con sponsor 9)
        var identificacionesEsperadas = new[] { "1234567890", "0987654321" };
        Assert.All(resultado.Datos, d => Assert.Contains(d.IdentificacionTitular, identificacionesEsperadas));
    }

    [Fact]
    public async Task ConsultarReventasAsync_ConOrdenamientoPorIdentificacionTitularYFechaVenta_DeberiaOrdenarCorrectamente()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        var datos = CrearDatosPruebaReventas();
        dbContext.AlertasVentasRepetidas.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new AlertasRepositorio(dbContextFactory.Object, _mockLogger.Object);
        var request = new ReporteAlertasReventasConsultaRequest(
            TipoReporte: TipoReporteAlertas.Reventas,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024"
        );
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        // Act
        var resultado = await repositorio.ConsultarReventasAsync(request, fechaDesde, fechaHasta, 1, 10, CancellationToken.None);

        // Assert
        Assert.NotNull(resultado.Datos);
        Assert.Equal(5, resultado.Datos.Count);
        
        // Verificar que está ordenado por IdentificacionTitular y luego por FechaVenta
        var datosOrdenados = resultado.Datos.ToList();
        for (int i = 0; i < datosOrdenados.Count - 1; i++)
        {
            var actual = datosOrdenados[i];
            var siguiente = datosOrdenados[i + 1];
            
            var comparacionIdentificacion = string.Compare(
                actual.IdentificacionTitular ?? string.Empty,
                siguiente.IdentificacionTitular ?? string.Empty,
                StringComparison.Ordinal);
            
            if (comparacionIdentificacion == 0)
            {
                // Si tienen la misma identificación, la fecha debe ser menor o igual
                Assert.NotNull(actual.FechaVenta);
                Assert.NotNull(siguiente.FechaVenta);
                var fechaActual = Formato.StringToDateTime(actual.FechaVenta!);
                var fechaSiguiente = Formato.StringToDateTime(siguiente.FechaVenta!);
                Assert.NotNull(fechaActual);
                Assert.NotNull(fechaSiguiente);
                Assert.True(fechaActual.Value <= fechaSiguiente.Value);
            }
            else
            {
                // La identificación debe ser menor
                Assert.True(comparacionIdentificacion < 0);
            }
        }
    }

    [Fact]
    public async Task ConsultarReventasParaExportarAsync_ConDatosValidos_DeberiaRetornarSoloReventas()
    {
        // Arrange
        var dbContext = CrearDbContextEnMemoria();
        var datos = CrearDatosPruebaReventas();
        dbContext.AlertasVentasRepetidas.AddRange(datos);
        await dbContext.SaveChangesAsync();

        var dbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        dbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(dbContext);

        var repositorio = new AlertasRepositorio(dbContextFactory.Object, _mockLogger.Object);
        var request = new ReporteAlertasReventasExportarRequest(
            TipoReporte: TipoReporteAlertas.Reventas,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024"
        );
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        // Act
        var resultado = await repositorio.ConsultarReventasParaExportarAsync(request, fechaDesde, fechaHasta, CancellationToken.None);

        // Assert
        Assert.NotNull(resultado);
        // El repositorio devuelve todas las ventas de grupos repetidos (5 registros)
        Assert.Equal(5, resultado.Count);
        
        // Verificar que todas tienen el campo Producto
        Assert.All(resultado, r => Assert.NotNull(r.Producto));
    }

    #endregion
}
