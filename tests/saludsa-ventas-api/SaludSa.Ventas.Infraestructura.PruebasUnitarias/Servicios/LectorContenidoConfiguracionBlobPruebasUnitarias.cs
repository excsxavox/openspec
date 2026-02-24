using Microsoft.Extensions.Options;
using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Ventas.Infraestructura.Servicios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="LectorContenidoConfiguracionBlob"/>.
/// </summary>
public class LectorContenidoConfiguracionBlobPruebasUnitarias
{
    private static ConfiguracionNuevaVentaBlobOpciones CrearOpciones(
        string contenedor = "configuraciones-venta",
        string secreto = "AzureStorage--ConnectionString")
    {
        return new ConfiguracionNuevaVentaBlobOpciones
        {
            NombreContenedor = contenedor,
            NombreSecretoConnectionString = secreto
        };
    }

    #region Constructor

    [Fact]
    public void Constructor_ConServicioKeyVaultNull_DeberiaLanzarArgumentNullException()
    {
        var opciones = Options.Create(CrearOpciones());
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new LectorContenidoConfiguracionBlob(null!, opciones));
        Assert.Equal("servicioKeyVault", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConOpcionesNull_DeberiaLanzarArgumentNullException()
    {
        var mockKeyVault = new Mock<IServicioKeyVault>();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new LectorContenidoConfiguracionBlob(mockKeyVault.Object, null!));
        Assert.Equal("opciones", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConOpcionesValueNull_DeberiaLanzarArgumentNullException()
    {
        var mockKeyVault = new Mock<IServicioKeyVault>();
        var optionsMock = new Mock<IOptions<ConfiguracionNuevaVentaBlobOpciones>>();
        optionsMock.Setup(o => o.Value).Returns((ConfiguracionNuevaVentaBlobOpciones?)null!);
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new LectorContenidoConfiguracionBlob(mockKeyVault.Object, optionsMock.Object));
        Assert.Equal("opciones", ex.ParamName);
    }

    #endregion

    #region ObtenerContenidoAsync - Validación de argumentos

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ObtenerContenidoAsync_ConRutaNulaOVacia_DeberiaLanzarArgumentException(string? ruta)
    {
        var mockKeyVault = new Mock<IServicioKeyVault>();
        mockKeyVault.Setup(k => k.ObtenerSecretoAsync(It.IsAny<string>()))
            .ReturnsAsync("DefaultEndpointsProtocol=https;AccountName=test;AccountKey=abc==;EndpointSuffix=core.windows.net");
        var opciones = Options.Create(CrearOpciones());
        var sut = new LectorContenidoConfiguracionBlob(mockKeyVault.Object, opciones);

        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            sut.ObtenerContenidoAsync(ruta!));

        Assert.Equal("rutaRelativa", ex.ParamName);
        Assert.Contains("no puede ser nula o vacía", ex.Message);
    }

    #endregion

    #region ObtenerContenidoAsync - Key Vault retorna connection string vacía

    [Fact]
    public async Task ObtenerContenidoAsync_CuandoKeyVaultRetornaNull_DeberiaLanzarErrorOperacionException()
    {
        var mockKeyVault = new Mock<IServicioKeyVault>();
        mockKeyVault.Setup(k => k.ObtenerSecretoAsync(It.IsAny<string>()))
            .ReturnsAsync((string?)null!);
        var opciones = Options.Create(CrearOpciones("contenedor-test", "secreto-test"));
        var sut = new LectorContenidoConfiguracionBlob(mockKeyVault.Object, opciones);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            sut.ObtenerContenidoAsync("NuevaVenta/consultar-cliente-config.json"));

        Assert.NotNull(ex.InnerException);
        Assert.Contains("No se pudo obtener la connection string", ex.InnerException.Message);
        mockKeyVault.Verify(k => k.ObtenerSecretoAsync("secreto-test"), Times.Once);
    }

    [Fact]
    public async Task ObtenerContenidoAsync_CuandoKeyVaultRetornaCadenaVacia_DeberiaLanzarErrorOperacionException()
    {
        var mockKeyVault = new Mock<IServicioKeyVault>();
        mockKeyVault.Setup(k => k.ObtenerSecretoAsync(It.IsAny<string>()))
            .ReturnsAsync(string.Empty);
        var opciones = Options.Create(CrearOpciones("contenedor-test", "secreto-test"));
        var sut = new LectorContenidoConfiguracionBlob(mockKeyVault.Object, opciones);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            sut.ObtenerContenidoAsync("NuevaVenta/consultar-cliente-config.json"));

        Assert.NotNull(ex.InnerException);
        Assert.Contains("No se pudo obtener la connection string", ex.InnerException.Message);
    }

    #endregion

    #region ObtenerContenidoAsync - Key Vault lanza excepción

    [Fact]
    public async Task ObtenerContenidoAsync_CuandoKeyVaultLanzaExcepcion_DeberiaLanzarErrorOperacionException()
    {
        var mockKeyVault = new Mock<IServicioKeyVault>();
        var excepcionOriginal = new InvalidOperationException("Key Vault no disponible");
        mockKeyVault.Setup(k => k.ObtenerSecretoAsync(It.IsAny<string>()))
            .ThrowsAsync(excepcionOriginal);
        var opciones = Options.Create(CrearOpciones("contenedor-test", "secreto-test"));
        var sut = new LectorContenidoConfiguracionBlob(mockKeyVault.Object, opciones);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            sut.ObtenerContenidoAsync("NuevaVenta/consultar-cliente-config.json"));

        Assert.Same(excepcionOriginal, ex.InnerException);
        Assert.Contains("Error al obtener el cliente de Blob Storage", ex.Message);
        Assert.Contains("contenedor-test", ex.Message);
        Assert.Contains("secreto-test", ex.Message);
    }

    [Fact]
    public async Task ObtenerContenidoAsync_CuandoKeyVaultLanzaKeyNotFoundException_DeberiaLanzarErrorOperacionException()
    {
        var mockKeyVault = new Mock<IServicioKeyVault>();
        mockKeyVault.Setup(k => k.ObtenerSecretoAsync(It.IsAny<string>()))
            .ThrowsAsync(new KeyNotFoundException("Secreto no encontrado"));
        var opciones = Options.Create(CrearOpciones());
        var sut = new LectorContenidoConfiguracionBlob(mockKeyVault.Object, opciones);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            sut.ObtenerContenidoAsync("NuevaVenta/consultar-cliente-config.json"));

        Assert.IsType<KeyNotFoundException>(ex.InnerException);
    }

    #endregion
}
