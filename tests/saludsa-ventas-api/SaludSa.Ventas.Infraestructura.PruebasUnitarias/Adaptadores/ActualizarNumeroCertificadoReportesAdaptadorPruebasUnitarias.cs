using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Infraestructura.Adaptadores;
using SaludSa.Ventas.Infraestructura.DbContext;
using Xunit;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Adaptadores;

/// <summary>
/// Pruebas unitarias para <see cref="ActualizarNumeroCertificadoReportesAdaptador"/>.
/// </summary>
public class ActualizarNumeroCertificadoReportesAdaptadorPruebasUnitarias
{
    private static (VentasDbContext Context, Guid IdInterviniente) CrearContextoEnMemoriaConInterviniente(string numeroIdentificacion)
    {
        var options = new DbContextOptionsBuilder<VentasDbContext>()
            .UseInMemoryDatabase(databaseName: $"ActualizarNumeroCertificado_{Guid.NewGuid()}")
            .Options;

        var context = new VentasDbContext(options);
        var datos = new DatosInterviniente(
            IdCompania: Guid.NewGuid(),
            IdCatTipoIdentificacion: "CED",
            NumeroIdentificacion: numeroIdentificacion,
            Nombres: "Nombre",
            Apellidos: "Apellido",
            IdCatProvincia: null,
            IdCatCiudad: null,
            Direccion: "Calle 123");
        var interviniente = new Interviniente(datos, "test");
        context.Intervinientes.Add(interviniente);
        context.SaveChanges();
        var id = context.Intervinientes.AsNoTracking().First().IdIntervinientes;
        return (context, id);
    }

    private static Venta CrearVenta(Guid idVentas, Guid idClienteTipoTitular, int idProducto = 1, int idPlan = 2)
    {
        var venta = new Venta
        {
            IdVentas = idVentas,
            IdCompania = Guid.NewGuid(),
            IdClienteTipoContratante = Guid.NewGuid(),
            IdClienteTipoTitular = idClienteTipoTitular,
            IdIntervinienteTipoFacturacion = Guid.NewGuid(),
            IdGrupoProducto = 1,
            IdProducto = idProducto,
            IdPlan = idPlan,
            IdCatEtapa = "PREVENTA",
            IdCatEstado = "ACT",
            IdCatTipoVenta = "NUEVA",
            IdVendedor = Guid.NewGuid(),
            IdJerarquiaZona = Guid.NewGuid(),
            IdLugar = Guid.NewGuid(),
            Monto = 100,
            IdCatPeriodicidadPago = "MENSUAL",
            IdCatPeriodo = "2025"
        };
        venta.MarcarCreacion("test");
        return venta;
    }

    #region Constructor

    [Fact]
    public void Constructor_ConContextNull_DeberiaLanzarArgumentNullException()
    {
        var mockVenta = new Mock<IVentaRepositorio>();
        var mockConfig = new Mock<IConfiguration>();
        var mockKeyVault = new Mock<IServicioKeyVault>();
        var mockLogger = new Mock<ILoggerPort>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarNumeroCertificadoReportesAdaptador(
                null!,
                mockVenta.Object,
                mockConfig.Object,
                mockKeyVault.Object,
                mockLogger.Object));

        Assert.Equal("context", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConVentaRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var options = new DbContextOptionsBuilder<VentasDbContext>()
            .UseInMemoryDatabase(databaseName: "Constructor_RepoNull")
            .Options;
        var context = new VentasDbContext(options);
        var mockConfig = new Mock<IConfiguration>();
        var mockKeyVault = new Mock<IServicioKeyVault>();
        var mockLogger = new Mock<ILoggerPort>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarNumeroCertificadoReportesAdaptador(
                context,
                null!,
                mockConfig.Object,
                mockKeyVault.Object,
                mockLogger.Object));

        Assert.Equal("ventaRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConfigurationNull_DeberiaLanzarArgumentNullException()
    {
        var options = new DbContextOptionsBuilder<VentasDbContext>()
            .UseInMemoryDatabase(databaseName: "Constructor_ConfigNull")
            .Options;
        var context = new VentasDbContext(options);
        var mockVenta = new Mock<IVentaRepositorio>();
        var mockKeyVault = new Mock<IServicioKeyVault>();
        var mockLogger = new Mock<ILoggerPort>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarNumeroCertificadoReportesAdaptador(
                context,
                mockVenta.Object,
                null!,
                mockKeyVault.Object,
                mockLogger.Object));

        Assert.Equal("configuration", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioKeyVaultNull_DeberiaLanzarArgumentNullException()
    {
        var options = new DbContextOptionsBuilder<VentasDbContext>()
            .UseInMemoryDatabase(databaseName: "Constructor_KeyVaultNull")
            .Options;
        var context = new VentasDbContext(options);
        var mockVenta = new Mock<IVentaRepositorio>();
        var mockConfig = new Mock<IConfiguration>();
        var mockLogger = new Mock<ILoggerPort>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarNumeroCertificadoReportesAdaptador(
                context,
                mockVenta.Object,
                mockConfig.Object,
                null!,
                mockLogger.Object));

        Assert.Equal("servicioKeyVault", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var options = new DbContextOptionsBuilder<VentasDbContext>()
            .UseInMemoryDatabase(databaseName: "Constructor_LoggerNull")
            .Options;
        var context = new VentasDbContext(options);
        var mockVenta = new Mock<IVentaRepositorio>();
        var mockConfig = new Mock<IConfiguration>();
        var mockKeyVault = new Mock<IServicioKeyVault>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarNumeroCertificadoReportesAdaptador(
                context,
                mockVenta.Object,
                mockConfig.Object,
                mockKeyVault.Object,
                null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    #endregion

    #region ActualizarNumeroCertificadoAsync

    [Fact]
    public async Task ActualizarNumeroCertificadoAsync_CuandoVentaNoExiste_DeberiaRetornarFalse()
    {
        var options = new DbContextOptionsBuilder<VentasDbContext>()
            .UseInMemoryDatabase(databaseName: "VentaNoExiste")
            .Options;
        var context = new VentasDbContext(options);
        var mockVenta = new Mock<IVentaRepositorio>();
        mockVenta
            .Setup(r => r.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Venta?)null);

        var mockConfig = new Mock<IConfiguration>();
        var mockKeyVault = new Mock<IServicioKeyVault>();
        var mockLogger = new Mock<ILoggerPort>();

        var adaptador = new ActualizarNumeroCertificadoReportesAdaptador(
            context,
            mockVenta.Object,
            mockConfig.Object,
            mockKeyVault.Object,
            mockLogger.Object);

        var resultado = await adaptador.ActualizarNumeroCertificadoAsync(
            Guid.NewGuid(),
            "CERT-001",
            CancellationToken.None);

        Assert.False(resultado);
    }

    [Fact]
    public async Task ActualizarNumeroCertificadoAsync_CuandoNumeroCertificadoEsNull_DeberiaRetornarFalse()
    {
        var idVentas = Guid.NewGuid();
        var venta = CrearVenta(idVentas, Guid.NewGuid());
        var mockVenta = new Mock<IVentaRepositorio>();
        mockVenta
            .Setup(r => r.ObtenerPorIdAsync(idVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync(venta);

        var options = new DbContextOptionsBuilder<VentasDbContext>()
            .UseInMemoryDatabase(databaseName: "NumeroCertificadoNull")
            .Options;
        var context = new VentasDbContext(options);
        var mockConfig = new Mock<IConfiguration>();
        var mockKeyVault = new Mock<IServicioKeyVault>();
        var mockLogger = new Mock<ILoggerPort>();

        var adaptador = new ActualizarNumeroCertificadoReportesAdaptador(
            context,
            mockVenta.Object,
            mockConfig.Object,
            mockKeyVault.Object,
            mockLogger.Object);

        var resultado = await adaptador.ActualizarNumeroCertificadoAsync(idVentas, null, CancellationToken.None);

        Assert.False(resultado);
    }

    [Fact]
    public async Task ActualizarNumeroCertificadoAsync_CuandoNumeroCertificadoEsVacio_DeberiaRetornarFalse()
    {
        var idVentas = Guid.NewGuid();
        var venta = CrearVenta(idVentas, Guid.NewGuid());
        var mockVenta = new Mock<IVentaRepositorio>();
        mockVenta
            .Setup(r => r.ObtenerPorIdAsync(idVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync(venta);

        var options = new DbContextOptionsBuilder<VentasDbContext>()
            .UseInMemoryDatabase(databaseName: "NumeroCertificadoVacio")
            .Options;
        var context = new VentasDbContext(options);
        var mockConfig = new Mock<IConfiguration>();
        var mockKeyVault = new Mock<IServicioKeyVault>();
        var mockLogger = new Mock<ILoggerPort>();

        var adaptador = new ActualizarNumeroCertificadoReportesAdaptador(
            context,
            mockVenta.Object,
            mockConfig.Object,
            mockKeyVault.Object,
            mockLogger.Object);

        var resultado = await adaptador.ActualizarNumeroCertificadoAsync(idVentas, "   ", CancellationToken.None);

        Assert.False(resultado);
    }

    [Fact]
    public async Task ActualizarNumeroCertificadoAsync_CuandoIntervinienteNoExiste_DeberiaRetornarFalse()
    {
        var idVentas = Guid.NewGuid();
        var idClienteTitular = Guid.NewGuid();
        var venta = CrearVenta(idVentas, idClienteTitular);
        var mockVenta = new Mock<IVentaRepositorio>();
        mockVenta
            .Setup(r => r.ObtenerPorIdAsync(idVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync(venta);

        var options = new DbContextOptionsBuilder<VentasDbContext>()
            .UseInMemoryDatabase(databaseName: "IntervinienteNoExiste")
            .Options;
        var context = new VentasDbContext(options);

        var mockConfig = new Mock<IConfiguration>();
        var mockKeyVault = new Mock<IServicioKeyVault>();
        var mockLogger = new Mock<ILoggerPort>();

        var adaptador = new ActualizarNumeroCertificadoReportesAdaptador(
            context,
            mockVenta.Object,
            mockConfig.Object,
            mockKeyVault.Object,
            mockLogger.Object);

        var resultado = await adaptador.ActualizarNumeroCertificadoAsync(idVentas, "CERT-001", CancellationToken.None);

        Assert.False(resultado);
    }

    [Fact]
    public async Task ActualizarNumeroCertificadoAsync_CuandoIntervinienteSinNumeroIdentificacion_DeberiaRetornarFalse()
    {
        var idVentas = Guid.NewGuid();
        var datos = new DatosInterviniente(
            IdCompania: Guid.NewGuid(),
            IdCatTipoIdentificacion: "CED",
            NumeroIdentificacion: null,
            Nombres: "Nombre",
            Apellidos: "Apellido",
            IdCatProvincia: null,
            IdCatCiudad: null,
            Direccion: "Calle 123");
        var interviniente = new Interviniente(datos, "test");

        var options = new DbContextOptionsBuilder<VentasDbContext>()
            .UseInMemoryDatabase(databaseName: "IntervinienteSinNumero")
            .Options;
        var context = new VentasDbContext(options);
        context.Intervinientes.Add(interviniente);
        context.SaveChanges();

        var venta = CrearVenta(idVentas, interviniente.IdIntervinientes);
        var mockVenta = new Mock<IVentaRepositorio>();
        mockVenta
            .Setup(r => r.ObtenerPorIdAsync(idVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync(venta);

        var mockConfig = new Mock<IConfiguration>();
        var mockKeyVault = new Mock<IServicioKeyVault>();
        var mockLogger = new Mock<ILoggerPort>();

        var adaptador = new ActualizarNumeroCertificadoReportesAdaptador(
            context,
            mockVenta.Object,
            mockConfig.Object,
            mockKeyVault.Object,
            mockLogger.Object);

        var resultado = await adaptador.ActualizarNumeroCertificadoAsync(idVentas, "CERT-001", CancellationToken.None);

        Assert.False(resultado);
    }

    [Fact]
    public async Task ActualizarNumeroCertificadoAsync_CuandoConfigKeyVaultNoExiste_DeberiaRetornarFalse()
    {
        var (context, idInterviniente) = CrearContextoEnMemoriaConInterviniente("1234567890");
        await using (context)
        {
            var idVentas = Guid.NewGuid();
            var venta = CrearVenta(idVentas, idInterviniente);
            var mockVenta = new Mock<IVentaRepositorio>();
            mockVenta
                .Setup(r => r.ObtenerPorIdAsync(idVentas, It.IsAny<CancellationToken>()))
                .ReturnsAsync(venta);

            var mockConfig = new Mock<IConfiguration>();
            mockConfig.Setup(c => c["KeyVault:VentasConnectionSecret"]).Returns((string?)null);

            var mockKeyVault = new Mock<IServicioKeyVault>();
            var mockLogger = new Mock<ILoggerPort>();

            var adaptador = new ActualizarNumeroCertificadoReportesAdaptador(
                context,
                mockVenta.Object,
                mockConfig.Object,
                mockKeyVault.Object,
                mockLogger.Object);

            var resultado = await adaptador.ActualizarNumeroCertificadoAsync(idVentas, "CERT-001", CancellationToken.None);

            Assert.False(resultado);
        }
    }

    [Fact]
    public async Task ActualizarNumeroCertificadoAsync_CuandoKeyVaultRetornaConnectionStringVacia_DeberiaRetornarFalse()
    {
        var (context, idInterviniente) = CrearContextoEnMemoriaConInterviniente("1234567890");
        await using (context)
        {
            var idVentas = Guid.NewGuid();
            var venta = CrearVenta(idVentas, idInterviniente);
            var mockVenta = new Mock<IVentaRepositorio>();
            mockVenta
                .Setup(r => r.ObtenerPorIdAsync(idVentas, It.IsAny<CancellationToken>()))
                .ReturnsAsync(venta);

            var mockConfig = new Mock<IConfiguration>();
            mockConfig.Setup(c => c["KeyVault:VentasConnectionSecret"]).Returns("NombreSecreto");

            var mockKeyVault = new Mock<IServicioKeyVault>();
            mockKeyVault
                .Setup(k => k.ObtenerSecretoAsync(It.IsAny<string>()))
                .ReturnsAsync(string.Empty);

            var mockLogger = new Mock<ILoggerPort>();

            var adaptador = new ActualizarNumeroCertificadoReportesAdaptador(
                context,
                mockVenta.Object,
                mockConfig.Object,
                mockKeyVault.Object,
                mockLogger.Object);

            var resultado = await adaptador.ActualizarNumeroCertificadoAsync(idVentas, "CERT-001", CancellationToken.None);

            Assert.False(resultado);
        }
    }

    [Fact]
    public async Task ActualizarNumeroCertificadoAsync_CuandoConexionSqlFalla_DeberiaRetornarFalse()
    {
        var (context, idInterviniente) = CrearContextoEnMemoriaConInterviniente("1234567890");
        await using (context)
        {
            var idVentas = Guid.NewGuid();
            var venta = CrearVenta(idVentas, idInterviniente);
            var mockVenta = new Mock<IVentaRepositorio>();
            mockVenta
                .Setup(r => r.ObtenerPorIdAsync(idVentas, It.IsAny<CancellationToken>()))
                .ReturnsAsync(venta);

            var mockConfig = new Mock<IConfiguration>();
            mockConfig.Setup(c => c["KeyVault:VentasConnectionSecret"]).Returns("NombreSecreto");

            var mockKeyVault = new Mock<IServicioKeyVault>();
            mockKeyVault
                .Setup(k => k.ObtenerSecretoAsync(It.IsAny<string>()))
                .ReturnsAsync("Server=invalido;Database=test;"); // Connection string inválida para que falle OpenAsync

            var mockLogger = new Mock<ILoggerPort>();

            var adaptador = new ActualizarNumeroCertificadoReportesAdaptador(
                context,
                mockVenta.Object,
                mockConfig.Object,
                mockKeyVault.Object,
                mockLogger.Object);

            var resultado = await adaptador.ActualizarNumeroCertificadoAsync(idVentas, "CERT-001", CancellationToken.None);

            Assert.False(resultado);
        }
    }

    [Fact]
    public async Task ActualizarNumeroCertificadoAsync_CuandoRepositorioLanzaExcepcion_DeberiaRetornarFalse()
    {
        var idVentas = Guid.NewGuid();
        var mockVenta = new Mock<IVentaRepositorio>();
        mockVenta
            .Setup(r => r.ObtenerPorIdAsync(idVentas, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de BD"));

        var options = new DbContextOptionsBuilder<VentasDbContext>()
            .UseInMemoryDatabase(databaseName: "RepoLanzaExcepcion")
            .Options;
        var context = new VentasDbContext(options);
        var mockConfig = new Mock<IConfiguration>();
        var mockKeyVault = new Mock<IServicioKeyVault>();
        var mockLogger = new Mock<ILoggerPort>();

        var adaptador = new ActualizarNumeroCertificadoReportesAdaptador(
            context,
            mockVenta.Object,
            mockConfig.Object,
            mockKeyVault.Object,
            mockLogger.Object);

        var resultado = await adaptador.ActualizarNumeroCertificadoAsync(idVentas, "CERT-001", CancellationToken.None);

        Assert.False(resultado);
    }

    #endregion
}
