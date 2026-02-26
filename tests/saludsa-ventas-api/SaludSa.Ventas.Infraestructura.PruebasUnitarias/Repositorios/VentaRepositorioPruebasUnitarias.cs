using Microsoft.EntityFrameworkCore;
using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Infraestructura.DbContext;
using SaludSa.Ventas.Infraestructura.Repositorios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="VentaRepositorio"/>.
/// Cubre filtros por listas (IdsGrupoProducto, IdsProducto, IdsPlan) y IdsCatEstado.
/// </summary>
public class VentaRepositorioPruebasUnitarias
{
    private static VentasDbContext CrearContextoEnMemoria()
    {
        var options = new DbContextOptionsBuilder<VentasDbContext>()
            .UseInMemoryDatabase(databaseName: $"VentaRepositorio_{Guid.NewGuid()}")
            .Options;

        return new VentasDbContext(options);
    }

    private static async Task<VentasDbContext> CrearContextoConDatosAsync()
    {
        var context = CrearContextoEnMemoria();
        var idCompania = Guid.NewGuid();
        var idCliente1 = Guid.NewGuid();
        var idCliente2 = Guid.NewGuid();
        var idVendedor = Guid.NewGuid();
        var idZona = Guid.NewGuid();
        var idLugar = Guid.NewGuid();

        var ventas = new[]
        {
            CrearVenta(idCompania, idCliente1, idVendedor, idZona, idLugar, 10, 100, 1000, "VIGENTE", EstadoAffinity: "Vigente"),
            CrearVenta(idCompania, idCliente1, idVendedor, idZona, idLugar, 20, 200, 2000, "CANCELADO", EstadoAffinity: "Cancelado"),
            CrearVenta(idCompania, idCliente2, idVendedor, idZona, idLugar, 10, 101, 1001, "VIGENTE", EstadoAffinity: "Vigente"),
            CrearVenta(idCompania, idCliente2, idVendedor, idZona, idLugar, 30, 300, 3000, "ANULADO", EstadoAffinity: "Anulado"),
        };

        await context.Ventas.AddRangeAsync(ventas);
        await context.SaveChangesAsync();
        return context;
    }

    private static Venta CrearVenta(
        Guid idCompania,
        Guid idCliente,
        Guid idVendedor,
        Guid idZona,
        Guid idLugar,
        int idGrupoProducto,
        int idProducto,
        int idPlan,
        string idCatEstado,
        string? EstadoAffinity = null)
    {
        var venta = new Venta
        {
            IdVentas = Guid.NewGuid(),
            IdCompania = idCompania,
            IdClienteTipoContratante = idCliente,
            IdClienteTipoTitular = idCliente,
            IdIntervinienteTipoFacturacion = Guid.NewGuid(),
            IdGrupoProducto = idGrupoProducto,
            IdProducto = idProducto,
            IdPlan = idPlan,
            IdCatEtapa = "PREVENTA",
            IdCatEstado = idCatEstado,
            EstadoAffinity = EstadoAffinity,
            IdCatTipoVenta = "NUEVA",
            IdVendedor = idVendedor,
            IdJerarquiaZona = idZona,
            IdLugar = idLugar,
            Monto = 100,
            IdCatPeriodicidadPago = "MENSUAL",
            IdCatPeriodo = "2025"
        };
        venta.MarcarCreacion("test");
        return venta;
    }

    private static Venta CrearVenta(Guid idVentas, string idCatEstado = "ACT")
    {
        var idCompania = Guid.NewGuid();
        var idCliente = Guid.NewGuid();
        var idVendedor = Guid.NewGuid();
        var idZona = Guid.NewGuid();
        var idLugar = Guid.NewGuid();
        var venta = CrearVenta(idCompania, idCliente, idVendedor, idZona, idLugar, 1, 1, 1, idCatEstado);
        venta.IdVentas = idVentas;
        return venta;
    }

    #region Constructor

    /// <summary>
    /// VentaRepositorio no valida context en el constructor; maneja null internamente retornando null/false.
    /// Solo se valida loggerEventGrid.
    /// </summary>
    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        using var context = CrearContextoEnMemoria();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new VentaRepositorio(context, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    #endregion

    #region ObtenerEstadoActualAsync

    [Fact]
    public async Task ObtenerEstadoActualAsync_ConContextoNull_DeberiaRetornarNull()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(null!, mockLogger.Object);

        var resultado = await sut.ObtenerEstadoActualAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerEstadoActualAsync_ConVentaEnContexto_DeberiaRetornarEstadoActual()
    {
        var idVenta = Guid.NewGuid();
        const string estadoEsperado = "ACTIVO";

        using var context = CrearContextoEnMemoria();
        var venta = CrearVenta(idVenta, estadoEsperado);
        context.Ventas.Add(venta);
        await context.SaveChangesAsync();

        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(context, mockLogger.Object);

        var resultado = await sut.ObtenerEstadoActualAsync(idVenta, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal(idVenta, resultado!.VentaId);
        Assert.Equal(estadoEsperado, resultado.EstadoActual);
        Assert.NotNull(resultado.FechaCambio);
    }

    [Fact]
    public async Task ObtenerEstadoActualAsync_ConVentaInexistente_DeberiaRetornarNull()
    {
        using var context = CrearContextoEnMemoria();
        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(context, mockLogger.Object);

        var resultado = await sut.ObtenerEstadoActualAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerEstadoActualAsync_ConExcepcion_DeberiaRegistrarErrorYLanzar()
    {
        var options = new DbContextOptionsBuilder<VentasDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        var context = new VentasDbContext(options);
        await context.DisposeAsync();

        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(context, mockLogger.Object);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            sut.ObtenerEstadoActualAsync(Guid.NewGuid(), CancellationToken.None));

        Assert.IsType<ObjectDisposedException>(ex.InnerException);

        mockLogger.Verify(
            l => l.Error(
                "Error al consultar estado de venta",
                It.IsAny<Exception>(),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("VentaId") && d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    #endregion

    #region ConsultarAsync - Filtros por listas

    [Fact]
    public async Task ConsultarAsync_ConIdsGrupoProducto_DeberiaFiltrarCorrectamente()
    {
        await using var context = await CrearContextoConDatosAsync();
        var mockLogger = new Mock<ILoggerPort>();
        var repositorio = new VentaRepositorio(context, mockLogger.Object);

        var filtros = new ConsultarVentasFiltros(
            IdCompania: context.Ventas.First().IdCompania,
            IdsGrupoProducto: new[] { 10, 30 });

        var (datos, total) = await repositorio.ConsultarAsync(filtros, 1, 10);

        Assert.Equal(3, total);
        Assert.All(datos, v => Assert.Contains(v.IdGrupoProducto, new[] { 10, 30 }));
    }

    [Fact]
    public async Task ConsultarAsync_ConIdsProducto_DeberiaFiltrarCorrectamente()
    {
        await using var context = await CrearContextoConDatosAsync();
        var mockLogger = new Mock<ILoggerPort>();
        var repositorio = new VentaRepositorio(context, mockLogger.Object);

        var filtros = new ConsultarVentasFiltros(
            IdCompania: context.Ventas.First().IdCompania,
            IdsProducto: new[] { 100, 300 });

        var (datos, total) = await repositorio.ConsultarAsync(filtros, 1, 10);

        Assert.Equal(2, total);
        Assert.All(datos, v => Assert.Contains(v.IdProducto, new[] { 100, 300 }));
    }

    [Fact]
    public async Task ConsultarAsync_ConIdsPlan_DeberiaFiltrarCorrectamente()
    {
        await using var context = await CrearContextoConDatosAsync();
        var mockLogger = new Mock<ILoggerPort>();
        var repositorio = new VentaRepositorio(context, mockLogger.Object);

        var filtros = new ConsultarVentasFiltros(
            IdCompania: context.Ventas.First().IdCompania,
            IdsPlan: new[] { 1000, 3000 });

        var (datos, total) = await repositorio.ConsultarAsync(filtros, 1, 10);

        Assert.Equal(2, total);
        Assert.All(datos, v => Assert.Contains(v.IdPlan, new[] { 1000, 3000 }));
    }

    [Fact]
    public async Task ConsultarAsync_ConIdsCatEstado_DeberiaFiltrarCorrectamente()
    {
        await using var context = await CrearContextoConDatosAsync();
        var mockLogger = new Mock<ILoggerPort>();
        var repositorio = new VentaRepositorio(context, mockLogger.Object);

        var filtros = new ConsultarVentasFiltros(
            IdCompania: context.Ventas.First().IdCompania,
            IdsCatEstado: new[] { "VIGENTE", "CANCELADO" });

        var (datos, total) = await repositorio.ConsultarAsync(filtros, 1, 10);

        Assert.Equal(3, total);
        Assert.All(datos, v => Assert.Contains(v.IdCatEstado, new[] { "VIGENTE", "CANCELADO" }));
    }

    [Fact]
    public async Task ConsultarAsync_ConIdsGrupoProductoVacios_NoDeberiaAplicarFiltro()
    {
        await using var context = await CrearContextoConDatosAsync();
        var mockLogger = new Mock<ILoggerPort>();
        var repositorio = new VentaRepositorio(context, mockLogger.Object);

        var filtros = new ConsultarVentasFiltros(
            IdCompania: context.Ventas.First().IdCompania,
            IdsGrupoProducto: Array.Empty<int>());

        var (_, total) = await repositorio.ConsultarAsync(filtros, 1, 10);

        Assert.Equal(4, total);
    }

    #endregion

    #region ActualizarEstadoAsync

    [Fact]
    public async Task ActualizarEstadoAsync_ConContextoNull_DeberiaRetornarFalse()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(null!, mockLogger.Object);

        var resultado = await sut.ActualizarEstadoAsync(
            Guid.NewGuid(),
            "NUEVO",
            1,
            null);

        Assert.False(resultado);
    }

    [Fact]
    public async Task ActualizarEstadoAsync_ConVentaEnContexto_DeberiaActualizarYRetornarTrue()
    {
        var idVenta = Guid.NewGuid();
        using var context = CrearContextoEnMemoria();
        var venta = CrearVenta(idVenta, "ANTIGUO");
        context.Ventas.Add(venta);
        await context.SaveChangesAsync();

        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(context, mockLogger.Object);

        var resultado = await sut.ActualizarEstadoAsync(
            idVenta,
            "NUEVO_ESTADO",
            99,
            "obs");

        Assert.True(resultado);
        Assert.Equal("NUEVO_ESTADO", venta.IdCatEstado);
    }

    [Fact]
    public async Task ActualizarEstadoAsync_ConVentaInexistente_DeberiaRetornarFalse()
    {
        using var context = CrearContextoEnMemoria();
        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(context, mockLogger.Object);

        var resultado = await sut.ActualizarEstadoAsync(
            Guid.NewGuid(),
            "NUEVO",
            1,
            null);

        Assert.False(resultado);
    }

    #endregion

    #region ConsultarTodosAsync - SoloVentasActivas

    /// <summary>
    /// Cuando SoloVentasActivas es false, ConsultarTodosAsync debe devolver ventas activas e inactivas.
    /// </summary>
    [Fact]
    public async Task ConsultarTodosAsync_ConSoloVentasActivasFalse_DeberiaIncluirVentasInactivas()
    {
        await using var context = CrearContextoEnMemoria();
        var idCliente = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var idVendedor = Guid.NewGuid();
        var idZona = Guid.NewGuid();
        var idLugar = Guid.NewGuid();

        var ventaActiva = CrearVenta(idCompania, idCliente, idVendedor, idZona, idLugar, 10, 100, 1000, "VIGENTE");
        ventaActiva.MarcarCreacion("test");

        var ventaInactiva = CrearVenta(idCompania, idCliente, idVendedor, idZona, idLugar, 20, 200, 2000, "CANCELADO");
        ventaInactiva.MarcarCreacion("test");
        ventaInactiva.MarcarEliminacion("test");

        await context.Ventas.AddRangeAsync(ventaActiva, ventaInactiva);
        await context.SaveChangesAsync();

        var mockLogger = new Mock<ILoggerPort>();
        var repositorio = new VentaRepositorio(context, mockLogger.Object);

        var filtros = new ConsultarVentasFiltros(IdCliente: idCliente, SoloVentasActivas: false);
        var datos = await repositorio.ConsultarTodosAsync(filtros);

        Assert.Equal(2, datos.Count);
    }

    /// <summary>
    /// Cuando SoloVentasActivas es true (default), ConsultarTodosAsync debe devolver solo ventas activas.
    /// </summary>
    [Fact]
    public async Task ConsultarTodosAsync_ConSoloVentasActivasTrue_DeberiaExcluirVentasInactivas()
    {
        await using var context = CrearContextoEnMemoria();
        var idCliente = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var idVendedor = Guid.NewGuid();
        var idZona = Guid.NewGuid();
        var idLugar = Guid.NewGuid();

        var ventaActiva = CrearVenta(idCompania, idCliente, idVendedor, idZona, idLugar, 10, 100, 1000, "VIGENTE");
        ventaActiva.MarcarCreacion("test");

        var ventaInactiva = CrearVenta(idCompania, idCliente, idVendedor, idZona, idLugar, 20, 200, 2000, "CANCELADO");
        ventaInactiva.MarcarCreacion("test");
        ventaInactiva.MarcarEliminacion("test");

        await context.Ventas.AddRangeAsync(ventaActiva, ventaInactiva);
        await context.SaveChangesAsync();

        var mockLogger = new Mock<ILoggerPort>();
        var repositorio = new VentaRepositorio(context, mockLogger.Object);

        var filtros = new ConsultarVentasFiltros(IdCliente: idCliente, SoloVentasActivas: true);
        var datos = await repositorio.ConsultarTodosAsync(filtros);

        Assert.Single(datos);
        Assert.True(datos[0].Activo);
    }

    #endregion

    #region ConsultarTodosAsync - Filtros por listas

    [Fact]
    public async Task ConsultarTodosAsync_ConIdsGrupoProducto_DeberiaFiltrarCorrectamente()
    {
        await using var context = await CrearContextoConDatosAsync();
        var mockLogger = new Mock<ILoggerPort>();
        var repositorio = new VentaRepositorio(context, mockLogger.Object);

        var filtros = new ConsultarVentasFiltros(
            IdCompania: context.Ventas.First().IdCompania,
            IdsGrupoProducto: new[] { 10 });

        var datos = await repositorio.ConsultarTodosAsync(filtros);

        Assert.Equal(2, datos.Count);
        Assert.All(datos, v => Assert.Equal(10, v.IdGrupoProducto));
    }

    [Fact]
    public async Task ConsultarTodosAsync_ConIdsCatEstado_DeberiaFiltrarCorrectamente()
    {
        await using var context = await CrearContextoConDatosAsync();
        var mockLogger = new Mock<ILoggerPort>();
        var repositorio = new VentaRepositorio(context, mockLogger.Object);

        var filtros = new ConsultarVentasFiltros(
            IdCompania: context.Ventas.First().IdCompania,
            IdsCatEstado: new[] { "VIGENTE" });

        var datos = await repositorio.ConsultarTodosAsync(filtros);

        Assert.Equal(2, datos.Count);
        Assert.All(datos, v => Assert.Equal("VIGENTE", v.IdCatEstado));
    }

    #endregion

    #region Filtros individuales (IdGrupoProducto, IdProducto, IdPlan)

    [Fact]
    public async Task ConsultarAsync_ConIdGrupoProductoIndividual_DeberiaFiltrarCorrectamente()
    {
        await using var context = await CrearContextoConDatosAsync();
        var mockLogger = new Mock<ILoggerPort>();
        var repositorio = new VentaRepositorio(context, mockLogger.Object);

        var filtros = new ConsultarVentasFiltros(
            IdCompania: context.Ventas.First().IdCompania,
            IdGrupoProducto: 20);

        var (datos, total) = await repositorio.ConsultarAsync(filtros, 1, 10);

        Assert.Equal(1, total);
        Assert.Equal(20, datos[0].IdGrupoProducto);
    }

    #endregion

    #region ConsultarAsync - EstadosAffinity

    /// <summary>
    /// Filtro por EstadosAffinity (digitalización): WHERE EstadoAffinity IN (valores).
    /// </summary>
    [Fact]
    public async Task ConsultarAsync_ConEstadosAffinity_DeberiaFiltrarCorrectamente()
    {
        await using var context = await CrearContextoConDatosAsync();
        var mockLogger = new Mock<ILoggerPort>();
        var repositorio = new VentaRepositorio(context, mockLogger.Object);

        var filtros = new ConsultarVentasFiltros(
            IdCompania: context.Ventas.First().IdCompania,
            EstadosAffinity: new[] { "Vigente", "Anulado" });

        var (datos, total) = await repositorio.ConsultarAsync(filtros, 1, 10);

        Assert.Equal(3, total);
        Assert.All(datos, v => Assert.Contains(v.EstadoAffinity, new[] { "Vigente", "Anulado" }));
    }

    [Fact]
    public async Task ConsultarAsync_ConEstadosAffinityVacio_NoDeberiaAplicarFiltroEstadoAffinity()
    {
        await using var context = await CrearContextoConDatosAsync();
        var mockLogger = new Mock<ILoggerPort>();
        var repositorio = new VentaRepositorio(context, mockLogger.Object);

        var filtros = new ConsultarVentasFiltros(
            IdCompania: context.Ventas.First().IdCompania,
            EstadosAffinity: Array.Empty<string>());

        var (_, total) = await repositorio.ConsultarAsync(filtros, 1, 10);

        Assert.Equal(4, total);
    }

    #endregion

    #region ConsultarAsync - SoloVentasConDocumentoConNumeroCertificado

    /// <summary>
    /// Filtro digitalización Documentos=DIGITALIZADOS: solo ventas con al menos un documento con NumeroCertificado.
    /// </summary>
    [Fact]
    public async Task ConsultarAsync_ConSoloVentasConDocumentoConNumeroCertificado_DeberiaFiltrarSoloVentasConDocumento()
    {
        await using var context = CrearContextoEnMemoria();
        var idCompania = Guid.NewGuid();
        var idCliente = Guid.NewGuid();
        var idVendedor = Guid.NewGuid();
        var idZona = Guid.NewGuid();
        var idLugar = Guid.NewGuid();

        var ventaConCertificado = CrearVenta(idCompania, idCliente, idVendedor, idZona, idLugar, 10, 100, 1000, "VIGENTE", "Vigente");
        var ventaSinCertificado = CrearVenta(idCompania, idCliente, idVendedor, idZona, idLugar, 20, 200, 2000, "VIGENTE", "Vigente");
        await context.Ventas.AddRangeAsync(ventaConCertificado, ventaSinCertificado);

        var docConCertificado = new Documento
        {
            IdDocumentos = Guid.NewGuid(),
            IdVentas = ventaConCertificado.IdVentas,
            IdCatTipoDocumento = "CERT",
            NumeroCertificado = "CERT-001",
            Repositorio = "r",
            NombreArchivo = "f",
            Extension = "pdf",
            Tamanio = 0,
            IdCatEstadoDocumento = "GEN",
            IdGeneradoPorUsuario = Guid.NewGuid()
        };
        docConCertificado.MarcarCreacion("test");
        await context.Documentos.AddAsync(docConCertificado);
        await context.SaveChangesAsync();

        var mockLogger = new Mock<ILoggerPort>();
        var repositorio = new VentaRepositorio(context, mockLogger.Object);

        var filtros = new ConsultarVentasFiltros(
            IdCompania: idCompania,
            SoloVentasConDocumentoConNumeroCertificado: true);

        var (datos, total) = await repositorio.ConsultarAsync(filtros, 1, 10);

        Assert.Equal(1, total);
        Assert.Equal(ventaConCertificado.IdVentas, datos[0].IdVentas);
    }

    #endregion
}
