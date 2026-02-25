using Moq;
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
            new ConfiguracionNuevaVentaServicio(null!, _lector));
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
        _mockLector.Setup(l => l.ObtenerContenidoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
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
        _mockLector.Setup(l => l.ObtenerContenidoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);
        var sut = CrearSut();

        var ex = await Assert.ThrowsAsync<FileNotFoundException>(() =>
            sut.ObtenerConfigConsultarClienteAsync());

        Assert.Same(excepcion, ex);
        _mockLogger.Verify(
            l => l.Error("Error al cargar configuración de consultar cliente", excepcion, It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    #endregion

    #region ObtenerConfigAgenciaCardAsync

    [Fact]
    public async Task ObtenerConfigAgenciaCardAsync_ConJsonValido_DeberiaRetornarConfiguracion()
    {
        const string json = "{\"visible\": true, \"icon\": \"building\", \"color\": \"primary\", \"showButton\": true, \"buttonText\": \"Ver\", \"buttonVariant\": \"outline\"}";
        _mockLector.Setup(l => l.ObtenerContenidoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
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
        _mockLector.Setup(l => l.ObtenerContenidoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);
        var sut = CrearSut();

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sut.ObtenerConfigAgenciaCardAsync());

        _mockLogger.Verify(
            l => l.Error("Error al cargar configuración del card de agencia", excepcion, It.IsAny<Dictionary<string, string>>()),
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
        _mockLector.Setup(l => l.ObtenerContenidoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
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
        _mockLector.Setup(l => l.ObtenerContenidoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);
        var sut = CrearSut();

        await Assert.ThrowsAsync<Exception>(() =>
            sut.ObtenerGruposProductosAsync("individual"));

        _mockLogger.Verify(
            l => l.Error(
                "Error al cargar grupos de productos para tipo cliente",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("TipoCliente") && d["TipoCliente"] == "individual")),
            Times.Once);
    }

    #endregion

    #region ObtenerConfigFormularioAsync

    [Fact]
    public async Task ObtenerConfigFormularioAsync_ConTipoInvalido_DeberiaLanzarArgumentException()
    {
        var sut = CrearSut();

        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            sut.ObtenerConfigFormularioAsync("tipoInvalido"));

        Assert.Equal("tipo", ex.ParamName);
        _mockLector.Verify(l => l.ObtenerContenidoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ObtenerConfigFormularioAsync_ConTipoDatosBien_DeberiaLlamarLectorYRetornarRespuesta()
    {
        const string json = "{\"secciones\": []}";
        _mockLector.Setup(l => l.ObtenerContenidoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(json);
        var sut = CrearSut();

        var resultado = await sut.ObtenerConfigFormularioAsync("datosbien", "NATURAL", "BIENES");

        Assert.NotNull(resultado);
        Assert.Equal("datosbien", resultado.Tipo);
        Assert.Equal("Datos del Bien", resultado.Titulo);
    }

    [Fact]
    public async Task ObtenerConfigFormularioAsync_CuandoLectorLanzaExcepcionNoArgumentException_DeberiaLoguearYRetornarRespuestaVacia()
    {
        var excepcion = new FileNotFoundException("No encontrado");
        _mockLector.Setup(l => l.ObtenerContenidoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);
        var sut = CrearSut();

        var resultado = await sut.ObtenerConfigFormularioAsync("datosbien", "NATURAL", null);

        Assert.NotNull(resultado);
        Assert.Equal("datosbien", resultado.Tipo);
        Assert.Equal(string.Empty, resultado.Titulo);
        Assert.NotNull(resultado.Campos);
        Assert.Empty(resultado.Campos);
        _mockLogger.Verify(
            l => l.Error(
                "Error al cargar configuración de formulario",
                excepcion,
                It.Is<Dictionary<string, string>>(d =>
                    d.ContainsKey("Tipo") && d["Tipo"] == "datosbien" &&
                    d.ContainsKey("TipoCliente") && d.ContainsKey("TipoProducto"))),
            Times.Once);
    }

    #endregion

    #region ObtenerPlanesDisponiblesAsync

    [Fact]
    public async Task ObtenerPlanesDisponiblesAsync_ConJsonValido_DeberiaRetornarListaPlanes()
    {
        const string json = "{\"individual\": [{\"id\": \"11111111-1111-1111-1111-111111111111\", \"nombre\": \"Plan Básico\", \"formaPago\": \"mensual\", \"valor\": 25.50}]}";
        _mockLector.Setup(l => l.ObtenerContenidoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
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
        _mockLector.Setup(l => l.ObtenerContenidoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);
        var sut = CrearSut();

        await Assert.ThrowsAsync<Exception>(() =>
            sut.ObtenerPlanesDisponiblesAsync("individual"));

        _mockLogger.Verify(
            l => l.Error(
                "Error al cargar planes disponibles para tipo cliente",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d["TipoCliente"] == "individual")),
            Times.Once);
    }

    #endregion

    #region ObtenerPlanesHogarAsync

    [Fact]
    public async Task ObtenerPlanesHogarAsync_ConJsonValido_DeberiaRetornarListaPlanes()
    {
        const string json = "{\"individual\": [{\"id\": \"22222222-2222-2222-2222-222222222222\", \"nombre\": \"Hogar Plus\", \"contenidoEstructura\": 50.00}]}";
        _mockLector.Setup(l => l.ObtenerContenidoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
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
        _mockLector.Setup(l => l.ObtenerContenidoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);
        var sut = CrearSut();

        await Assert.ThrowsAsync<Exception>(() =>
            sut.ObtenerPlanesHogarAsync("empresas"));

        _mockLogger.Verify(
            l => l.Error(
                "Error al cargar planes de hogar para tipo cliente",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d["TipoCliente"] == "empresas")),
            Times.Once);
    }

    #endregion
}
