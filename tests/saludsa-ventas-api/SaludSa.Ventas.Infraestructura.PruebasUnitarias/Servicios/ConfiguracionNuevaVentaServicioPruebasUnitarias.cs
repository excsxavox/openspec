using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Servicios;
using SaludSa.Ventas.Infraestructura.Servicios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ConfiguracionNuevaVentaServicio"/>.
/// </summary>
public class ConfiguracionNuevaVentaServicioPruebasUnitarias
{
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<ILectorContenidoConfiguracion> _mockLector;

    public ConfiguracionNuevaVentaServicioPruebasUnitarias()
    {
        _mockLogger = new Mock<ILoggerPort>();
        _mockLector = new Mock<ILectorContenidoConfiguracion>();
    }

    private ConfiguracionNuevaVentaServicio CrearSut()
    {
        return new ConfiguracionNuevaVentaServicio(_mockLogger.Object, _mockLector.Object);
    }

    #region Constructor

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var lector = new Mock<ILectorContenidoConfiguracion>().Object;

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConfiguracionNuevaVentaServicio(null!, lector));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLectorNull_DeberiaLanzarArgumentNullException()
    {
        var mockLogger = new Mock<ILoggerPort>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConfiguracionNuevaVentaServicio(mockLogger.Object, null!));

        Assert.Equal("lector", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerConfigConsultarClienteAsync_ConJsonValido_DeberiaRetornarConfiguracion()
    {
        const string json = "{\"identificacion\": {\"show\": true, \"tipo\": \"text\", \"label\": \"Cédula\", \"required\": true}, \"validacionesPorTipo\": {}}";
        _mockLector.Setup(l => l.ObtenerContenidoAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(json);
        var sut = CrearSut();

        var resultado = await sut.ObtenerConfigConsultarClienteAsync();

        Assert.NotNull(resultado);
        Assert.Single(resultado.Campos);
        Assert.Equal("identificacion", resultado.Campos[0].Nombre);
        Assert.Equal("Cédula", resultado.Campos[0].Etiqueta);
    }

    [Fact]
    public async Task ObtenerConfigConsultarClienteAsync_CuandoLectorLanzaExcepcion_DeberiaLoguearYRelanzar()
    {
        var excepcion = new FileNotFoundException("Archivo no encontrado");
        _mockLector.Setup(l => l.ObtenerContenidoAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);
        var sut = CrearSut();

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            sut.ObtenerConfigConsultarClienteAsync());

        Assert.Same(excepcion, ex.InnerException);
        _mockLogger.Verify(
            l => l.Error("Error al cargar configuración de consultar cliente", It.IsAny<Exception>()),
            Times.Once);
    }

    #endregion

    #region ObtenerConfigAgenciaCardAsync

    [Fact]
    public async Task ObtenerConfigAgenciaCardAsync_ConJsonValido_DeberiaRetornarConfiguracion()
    {
        const string json = "{\"visible\": true, \"icon\": \"building\", \"color\": \"primary\", \"showButton\": true, \"buttonText\": \"Ver\", \"buttonVariant\": \"outline\"}";
        _mockLector.Setup(l => l.ObtenerContenidoAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(json);
        var sut = CrearSut();

        var resultado = await sut.ObtenerConfigAgenciaCardAsync();

        Assert.NotNull(resultado);
        Assert.True(resultado.Visible);
        Assert.Equal("building", resultado.Icon);
    }

    [Fact]
    public async Task ObtenerConfigAgenciaCardAsync_CuandoLectorLanzaExcepcion_DeberiaLoguearYRelanzar()
    {
        var excepcion = new InvalidOperationException("Error de configuración");
        _mockLector.Setup(l => l.ObtenerContenidoAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);
        var sut = CrearSut();

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            sut.ObtenerConfigAgenciaCardAsync());

        Assert.Same(excepcion, ex.InnerException);
        _mockLogger.Verify(
            l => l.Error("Error al cargar configuración del card de agencia", It.IsAny<Exception>()),
            Times.Once);
    }

    #endregion

    #region ObtenerGruposProductosAsync

    [Theory]
    [InlineData("individual")]
    [InlineData("INDIVIDUAL")]
    [InlineData("empresas")]
    [InlineData("vip")]
    public async Task ObtenerGruposProductosAsync_ConTipoClienteValido_DeberiaRetornarConfiguracion(string tipoCliente)
    {
        var json = $"{{\"individual\": {{\"accordionItemsByTipoProducto\": {{}}, \"descripcionesPorTipoProducto\": {{}}}}, \"empresas\": {{\"accordionItemsByTipoProducto\": {{}}, \"descripcionesPorTipoProducto\": {{}}}}, \"vip\": {{\"accordionItemsByTipoProducto\": {{}}, \"descripcionesPorTipoProducto\": {{}}}}}}";
        _mockLector.Setup(l => l.ObtenerContenidoAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(json);
        var sut = CrearSut();

        var resultado = await sut.ObtenerGruposProductosAsync(tipoCliente);

        Assert.NotNull(resultado);
        Assert.Equal(tipoCliente.ToLowerInvariant(), resultado.TipoCliente);
    }

    [Fact]
    public async Task ObtenerGruposProductosAsync_CuandoLectorLanzaExcepcion_DeberiaLoguearConTipoClienteYRelanzar()
    {
        var excepcion = new Exception("Error");
        _mockLector.Setup(l => l.ObtenerContenidoAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);
        var sut = CrearSut();

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            sut.ObtenerGruposProductosAsync("individual"));

        Assert.Same(excepcion, ex.InnerException);
        _mockLogger.Verify(
            l => l.Error("Error al cargar grupos de productos para tipo cliente", It.IsAny<Exception>()),
            Times.Once);
    }

    #endregion

    #region ObtenerConfigFormularioAsync

    [Fact]
    public async Task ObtenerConfigFormularioAsync_ConTipoInvalido_DeberiaLoguearYLanzarErrorOperacionConArgumentExceptionInterna()
    {
        var sut = CrearSut();

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            sut.ObtenerConfigFormularioAsync("tipoInvalido"));

        Assert.IsType<ArgumentException>(ex.InnerException);
        Assert.Equal("tipo", ((ArgumentException)ex.InnerException!).ParamName);
        _mockLector.Verify(l => l.ObtenerContenidoAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ObtenerConfigFormularioAsync_ConTipoDatosBien_DeberiaLlamarLectorYRetornarRespuesta()
    {
        const string json = "{\"secciones\": []}";
        _mockLector.Setup(l => l.ObtenerContenidoAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(json);
        var sut = CrearSut();

        var resultado = await sut.ObtenerConfigFormularioAsync("datosbien", "NATURAL", "BIENES");

        Assert.NotNull(resultado);
        Assert.Equal("datosbien", resultado.Tipo);
        Assert.Equal("Datos del Bien", resultado.Titulo);
    }

    [Fact]
    public async Task ObtenerConfigFormularioAsync_CuandoLectorLanzaExcepcionNoArgumentException_DeberiaLoguearYRelanzar()
    {
        var excepcion = new FileNotFoundException("No encontrado");
        _mockLector.Setup(l => l.ObtenerContenidoAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);
        var sut = CrearSut();

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            sut.ObtenerConfigFormularioAsync("datosbien", "NATURAL", null));

        Assert.Same(excepcion, ex.InnerException);
        _mockLogger.Verify(
            l => l.Error("Error al cargar configuración de formulario", It.IsAny<Exception>()),
            Times.Once);
    }

    #endregion

    #region ObtenerPlanesDisponiblesAsync

    [Fact]
    public async Task ObtenerPlanesDisponiblesAsync_ConJsonValido_DeberiaRetornarListaPlanes()
    {
        const string json = "{\"individual\": [{\"id\": \"11111111-1111-1111-1111-111111111111\", \"nombre\": \"Plan Básico\", \"formaPago\": \"mensual\", \"valor\": 25.50}]}";
        _mockLector.Setup(l => l.ObtenerContenidoAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(json);
        var sut = CrearSut();

        var resultado = await sut.ObtenerPlanesDisponiblesAsync("individual");

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal("Plan Básico", resultado[0].Nombre);
        Assert.Equal(25.50m, resultado[0].Precio);
    }

    [Fact]
    public async Task ObtenerPlanesDisponiblesAsync_CuandoLectorLanzaExcepcion_DeberiaLoguearYRelanzar()
    {
        var excepcion = new Exception("Error");
        _mockLector.Setup(l => l.ObtenerContenidoAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);
        var sut = CrearSut();

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            sut.ObtenerPlanesDisponiblesAsync("individual"));

        Assert.Same(excepcion, ex.InnerException);
        _mockLogger.Verify(
            l => l.Error("Error al cargar planes disponibles para tipo cliente", It.IsAny<Exception>()),
            Times.Once);
    }

    #endregion

    #region ObtenerPlanesHogarAsync

    [Fact]
    public async Task ObtenerPlanesHogarAsync_ConJsonValido_DeberiaRetornarListaPlanes()
    {
        const string json = "{\"individual\": [{\"id\": \"22222222-2222-2222-2222-222222222222\", \"nombre\": \"Hogar Plus\", \"contenidoEstructura\": 50.00}]}";
        _mockLector.Setup(l => l.ObtenerContenidoAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(json);
        var sut = CrearSut();

        var resultado = await sut.ObtenerPlanesHogarAsync("individual");

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal("Hogar Plus", resultado[0].Nombre);
        Assert.Equal(50.00m, resultado[0].Precio);
    }

    [Fact]
    public async Task ObtenerPlanesHogarAsync_CuandoLectorLanzaExcepcion_DeberiaLoguearYRelanzar()
    {
        var excepcion = new Exception("Error");
        _mockLector.Setup(l => l.ObtenerContenidoAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);
        var sut = CrearSut();

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            sut.ObtenerPlanesHogarAsync("empresas"));

        Assert.Same(excepcion, ex.InnerException);
        _mockLogger.Verify(
            l => l.Error("Error al cargar planes de hogar para tipo cliente", It.IsAny<Exception>()),
            Times.Once);
    }

    #endregion

    #region ObtenerConfigConsultarClienteAsync con codigo

    [Fact]
    public async Task ObtenerConfigConsultarClienteAsync_ConCodigo_DeberiaPasarCodigoAlLector()
    {
        const string json = "{\"identificacion\": {\"show\": true}, \"validacionesPorTipo\": {}}";
        const string codigo = "AGENCIA CARD";
        _mockLector
            .Setup(l => l.ObtenerContenidoAsync(It.IsAny<string>(), codigo, It.IsAny<CancellationToken>()))
            .ReturnsAsync(json);
        var sut = CrearSut();

        await sut.ObtenerConfigConsultarClienteAsync(codigo);

        _mockLector.Verify(
            l => l.ObtenerContenidoAsync(It.IsAny<string>(), codigo, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion

    #region ObtenerConfigFormularioAsync más ramas

    [Fact]
    public async Task ObtenerConfigFormularioAsync_ConTipoDatosContratanteJuridico_DeberiaUsarArchivoJuridico()
    {
        const string json = "{}";
        _mockLector
            .Setup(l => l.ObtenerContenidoAsync(
                It.Is<string>(r => r.Contains("datos-contratante-juridico")),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(json);
        var sut = CrearSut();

        var resultado = await sut.ObtenerConfigFormularioAsync("datoscontratante", "JURIDICO", "BIENES");

        Assert.NotNull(resultado);
        Assert.Equal("Datos del Contratante (Jurídico)", resultado.Titulo);
    }

    [Fact]
    public async Task ObtenerConfigFormularioAsync_ConTipoDatosFacturacion_DeberiaUsarArchivoCorrecto()
    {
        const string json = "{}";
        _mockLector
            .Setup(l => l.ObtenerContenidoAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(json);
        var sut = CrearSut();

        var resultado = await sut.ObtenerConfigFormularioAsync("datosfacturacion", "NATURAL");

        Assert.NotNull(resultado);
        Assert.Equal("Datos para facturación", resultado.Titulo);
    }

    [Fact]
    public async Task ObtenerConfigFormularioAsync_ConTipoDatosFacturacionJuridico_DeberiaRetornarTituloJuridica()
    {
        const string json = "{}";
        _mockLector
            .Setup(l => l.ObtenerContenidoAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(json);
        var sut = CrearSut();

        var resultado = await sut.ObtenerConfigFormularioAsync("datosfacturacion", "JURIDICO");

        Assert.Equal("Datos para facturación (Jurídica)", resultado.Titulo);
    }

    [Fact]
    public async Task ObtenerConfigFormularioAsync_ConArgumentExceptionDelLector_DeberiaLoguearYRelanzarErrorOperacion()
    {
        var excepcion = new ArgumentException("Ruta inválida", "ruta");
        _mockLector.Setup(l => l.ObtenerContenidoAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);
        var sut = CrearSut();

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            sut.ObtenerConfigFormularioAsync("datosbien", "NATURAL", null));

        Assert.Same(excepcion, ex.InnerException);
        _mockLogger.Verify(
            l => l.Error("Error al cargar configuración de formulario", It.IsAny<Exception>()),
            Times.Once);
    }

    #endregion

    #region ObtenerGruposProductosAsync tipo VIP fallback

    [Fact]
    public async Task ObtenerGruposProductosAsync_CuandoTipoVipYNoExisteKeyVip_DeberiaUsarIndividual()
    {
        var json = "{\"individual\": {\"accordionItemsByTipoProducto\": {}, \"descripcionesPorTipoProducto\": {}}, \"empresas\": {\"accordionItemsByTipoProducto\": {}, \"descripcionesPorTipoProducto\": {}}}";
        _mockLector.Setup(l => l.ObtenerContenidoAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(json);
        var sut = CrearSut();

        var resultado = await sut.ObtenerGruposProductosAsync("vip");

        Assert.NotNull(resultado);
        Assert.Equal("vip", resultado.TipoCliente);
    }

    #endregion
}
