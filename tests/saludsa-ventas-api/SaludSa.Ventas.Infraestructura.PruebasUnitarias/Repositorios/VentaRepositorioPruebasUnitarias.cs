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
/// Pruebas unitarias para <see cref="VentaRepositorio"/> con EF InMemory: constructor, estado,
/// consultas paginadas/totales, obtención por id e IdContratoAffinity, IDs de clientes, rol mínimo,
/// conteo de completadas y ventas con documento principal.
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

    [Fact]
    public async Task ActualizarEstadoAsync_CompletadoSinFechaVenta_DeberiaAsignarFechaVenta()
    {
        var idVenta = Guid.NewGuid();
        using var context = CrearContextoEnMemoria();
        var venta = CrearVenta(idVenta, "PENDIENTE");
        venta.FechaVenta = null;
        context.Ventas.Add(venta);
        await context.SaveChangesAsync();

        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(context, mockLogger.Object);

        var ok = await sut.ActualizarEstadoAsync(
            idVenta,
            "COMPLETADO",
            5,
            null);

        Assert.True(ok);
        var actualizada = await context.Ventas.AsNoTracking().FirstAsync(v => v.IdVentas == idVenta);
        Assert.True(actualizada.FechaVenta.HasValue);
        Assert.Equal("COMPLETADO", actualizada.IdCatEstado);
    }

    [Fact]
    public async Task ActualizarEstadoAsync_ConIdContratoAffinityEIdCatTipoVenta_DeberiaPersistir()
    {
        var idVenta = Guid.NewGuid();
        using var context = CrearContextoEnMemoria();
        var venta = CrearVenta(idVenta, "ACT");
        context.Ventas.Add(venta);
        await context.SaveChangesAsync();

        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(context, mockLogger.Object);
        const long idContrato = 987654321L;
        const string idTipoVenta = "11111111-1111-1111-1111-111111111111";

        var ok = await sut.ActualizarEstadoAsync(
            idVenta,
            "OTRO",
            3,
            null,
            idContratoAffinity: idContrato,
            idCatTipoVenta: idTipoVenta);

        Assert.True(ok);
        var actualizada = await context.Ventas.AsNoTracking().FirstAsync(v => v.IdVentas == idVenta);
        Assert.Equal(idContrato, actualizada.IdContratoAffinity);
        Assert.Equal(idTipoVenta, actualizada.IdCatTipoVenta);
    }

    [Fact]
    public async Task ActualizarEstadoAsync_ConContextoInvalido_DeberiaRegistrarErrorYLanzarErrorOperacion()
    {
        var options = new DbContextOptionsBuilder<VentasDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new VentasDbContext(options);
        await context.DisposeAsync();

        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(context, mockLogger.Object);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            sut.ActualizarEstadoAsync(Guid.NewGuid(), "X", 1, null));

        Assert.NotNull(ex.InnerException);
        mockLogger.Verify(
            l => l.Error(
                "Error al actualizar estado de venta",
                It.IsAny<Exception>(),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("VentaId") && d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    #endregion

    #region ConsultarAsync

    [Fact]
    public async Task ConsultarAsync_ConUnaVenta_DeberiaRetornarTotalYDatos()
    {
        var idCompania = Guid.NewGuid();
        using var context = CrearContextoEnMemoria();
        var venta = CrearVenta(idCompania, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, 1, 1, "ACT");
        context.Ventas.Add(venta);
        await context.SaveChangesAsync();

        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(context, mockLogger.Object);
        var filtros = new ConsultarVentasFiltros(IdCompania: idCompania);

        var (datos, total) = await sut.ConsultarAsync(filtros, pagina: 1, tamanoPagina: 10);

        Assert.Equal(1, total);
        Assert.Single(datos);
        Assert.Equal(venta.IdVentas, datos[0].IdVentas);
        mockLogger.Verify(
            l => l.Info("ConsultarAsync - Filtros aplicados", It.IsAny<Dictionary<string, string>>()),
            Times.AtLeastOnce);
    }

    #endregion

    #region ConsultarTodosAsync

    [Fact]
    public async Task ConsultarTodosAsync_ConIdCompania_DeberiaRetornarVentasFiltradas()
    {
        var idCompania = Guid.NewGuid();
        using var context = CrearContextoEnMemoria();
        var venta = CrearVenta(idCompania, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, 1, 1, "ACT");
        context.Ventas.Add(venta);
        await context.SaveChangesAsync();

        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(context, mockLogger.Object);
        var filtros = new ConsultarVentasFiltros(IdCompania: idCompania);

        var resultado = await sut.ConsultarTodosAsync(filtros);

        Assert.Single(resultado);
        mockLogger.Verify(
            l => l.Info("ConsultarTodosAsync - Filtros aplicados", It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    #endregion

    #region ObtenerPorIdAsync

    [Fact]
    public async Task ObtenerPorIdAsync_ConVentaActiva_DeberiaRetornarVenta()
    {
        var idVenta = Guid.NewGuid();
        using var context = CrearContextoEnMemoria();
        var venta = CrearVenta(idVenta, "ACT");
        context.Ventas.Add(venta);
        await context.SaveChangesAsync();

        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(context, mockLogger.Object);

        var resultado = await sut.ObtenerPorIdAsync(idVenta);

        Assert.NotNull(resultado);
        Assert.Equal(idVenta, resultado!.IdVentas);
    }

    [Fact]
    public async Task ObtenerPorIdAsync_ConVentaDesactivada_DeberiaRetornarNull()
    {
        var idVenta = Guid.NewGuid();
        using var context = CrearContextoEnMemoria();
        var venta = CrearVenta(idVenta, "ACT");
        venta.Desactivar("test");
        context.Ventas.Add(venta);
        await context.SaveChangesAsync();

        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(context, mockLogger.Object);

        var resultado = await sut.ObtenerPorIdAsync(idVenta);

        Assert.Null(resultado);
    }

    #endregion

    #region ObtenerPorIdContratoAffinityAsync

    [Fact]
    public async Task ObtenerPorIdContratoAffinityAsync_ConCoincidencia_DeberiaRetornarVenta()
    {
        const long idAffinity = 42424242L;
        var idVenta = Guid.NewGuid();
        using var context = CrearContextoEnMemoria();
        var venta = CrearVenta(idVenta, "ACT");
        venta.IdContratoAffinity = idAffinity;
        context.Ventas.Add(venta);
        await context.SaveChangesAsync();

        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(context, mockLogger.Object);

        var resultado = await sut.ObtenerPorIdContratoAffinityAsync(idAffinity);

        Assert.NotNull(resultado);
        Assert.Equal(idVenta, resultado!.IdVentas);
    }

    #endregion

    #region ObtenerIdsClientesUnicosVentasCompletadasAsync

    [Fact]
    public async Task ObtenerIdsClientesUnicosVentasCompletadasAsync_ConEstadosNull_DeberiaRetornarListaVacia()
    {
        using var context = CrearContextoEnMemoria();
        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(context, mockLogger.Object);

        var resultado = await sut.ObtenerIdsClientesUnicosVentasCompletadasAsync(
            Guid.NewGuid(),
            null!);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    #endregion

    #region ObtenerIdsClientesUnicosVentasCompletadasPaginadoAsync

    [Fact]
    public async Task ObtenerIdsClientesUnicosVentasCompletadasPaginadoAsync_ConTamanoPaginaInvalido_DeberiaRetornarVacio()
    {
        using var context = CrearContextoEnMemoria();
        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(context, mockLogger.Object);

        var (ids, total) = await sut.ObtenerIdsClientesUnicosVentasCompletadasPaginadoAsync(
            Guid.NewGuid(),
            new[] { "COMPLETADO" },
            pagina: 1,
            tamanoPagina: 0);

        Assert.Empty(ids);
        Assert.Equal(0, total);
    }

    #endregion

    #region ObtenerVentasRolMinimoParaClientesAsync

    [Fact]
    public async Task ObtenerVentasRolMinimoParaClientesAsync_ConListaClientesVacia_DeberiaRetornarVacio()
    {
        using var context = CrearContextoEnMemoria();
        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(context, mockLogger.Object);

        var resultado = await sut.ObtenerVentasRolMinimoParaClientesAsync(
            Array.Empty<Guid>(),
            Guid.NewGuid(),
            new[] { "COMPLETADO" });

        Assert.Empty(resultado);
    }

    #endregion

    #region ContarVentasCompletadasAsync

    [Fact]
    public async Task ContarVentasCompletadasAsync_ConVentaCompletadaEnRango_DeberiaContarUno()
    {
        var idVendedor = Guid.NewGuid();
        var ahora = DateTime.UtcNow;
        var desde = ahora.AddDays(-1);
        var hasta = ahora.AddDays(1);

        using var context = CrearContextoEnMemoria();
        var venta = CrearVenta(Guid.NewGuid(), "COMPLETADO");
        venta.IdVendedor = idVendedor;
        context.Ventas.Add(venta);
        await context.SaveChangesAsync();

        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(context, mockLogger.Object);

        var cantidad = await sut.ContarVentasCompletadasAsync(idVendedor, desde, hasta);

        Assert.Equal(1, cantidad);
    }

    #endregion

    #region ConsultarVentasConDocumentoPrincipalAsync

    [Fact]
    public async Task ConsultarVentasConDocumentoPrincipalAsync_ConDocumentoConCertificado_DeberiaRetornarTuplaConDocumento()
    {
        var idCompania = Guid.NewGuid();
        using var context = CrearContextoEnMemoria();
        var venta = CrearVenta(Guid.NewGuid(), "ACT");
        venta.IdCompania = idCompania;
        context.Ventas.Add(venta);

        var documento = new Documento
        {
            IdDocumentos = Guid.NewGuid(),
            IdVentas = venta.IdVentas,
            NumeroCertificado = "CERT-UNIT-001",
            IdCatTipoDocumento = "CERT",
            Repositorio = "r",
            NombreArchivo = "a.pdf",
            Extension = "pdf",
            Tamanio = 1,
            IdCatEstadoDocumento = "GEN",
            IdGeneradoPorUsuario = Guid.NewGuid()
        };
        documento.MarcarCreacion("test");
        context.Documentos.Add(documento);
        await context.SaveChangesAsync();

        var mockLogger = new Mock<ILoggerPort>();
        var sut = new VentaRepositorio(context, mockLogger.Object);
        var filtros = new ConsultarVentasFiltros(IdCompania: idCompania);

        var resultado = await sut.ConsultarVentasConDocumentoPrincipalAsync(filtros);

        Assert.Single(resultado);
        Assert.Equal(venta.IdVentas, resultado[0].Venta.IdVentas);
        Assert.NotNull(resultado[0].DocumentoPrincipal);
        Assert.Equal("CERT-UNIT-001", resultado[0].DocumentoPrincipal!.NumeroCertificado);
    }

    #endregion
}
