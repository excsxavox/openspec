using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerPlantillaUsuarioCasoDeUso"/>.
/// </summary>
public class ObtenerPlantillaUsuarioCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IProveedorDatosPlantillaUsuario> _mockProveedor;
    private readonly Mock<IGeneradorPlantillaUsuario> _mockGenerador;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ObtenerPlantillaUsuarioCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias.
    /// </summary>
    public ObtenerPlantillaUsuarioCasoDeUsoPruebasUnitarias()
    {
        _mockProveedor = new Mock<IProveedorDatosPlantillaUsuario>();
        _mockGenerador = new Mock<IGeneradorPlantillaUsuario>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ObtenerPlantillaUsuarioCasoDeUso(
            _mockProveedor.Object,
            _mockGenerador.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConProveedorNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerPlantillaUsuarioCasoDeUso(null!, _mockGenerador.Object, _mockLogger.Object));

        Assert.Equal("proveedorDatosPlantillaUsuario", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConGeneradorNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerPlantillaUsuarioCasoDeUso(_mockProveedor.Object, null!, _mockLogger.Object));

        Assert.Equal("generadorPlantillaUsuario", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerPlantillaUsuarioCasoDeUso(_mockProveedor.Object, _mockGenerador.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarBytesDePlantilla()
    {
        var idCompania = Guid.NewGuid();
        var datos = new DatosPlantillaUsuarioExcel();
        var bytesEsperados = new byte[] { 0x01, 0x02, 0x03 };
        _mockProveedor
            .Setup(p => p.ObtenerDatosAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(datos);
        _mockGenerador
            .Setup(g => g.Generar(datos))
            .Returns(bytesEsperados);

        var resultado = await _casoDeUso.EjecutarAsync(idCompania);

        Assert.NotNull(resultado);
        Assert.Equal(bytesEsperados, resultado);
        _mockProveedor.Verify(p => p.ObtenerDatosAsync(idCompania, It.IsAny<CancellationToken>()), Times.Once);
        _mockGenerador.Verify(g => g.Generar(datos), Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionEnProveedor_DeberiaLoguearYLanzarInvalidOperationException()
    {
        var idCompania = Guid.NewGuid();
        _mockProveedor
            .Setup(p => p.ObtenerDatosAsync(idCompania, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error proveedor"));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(idCompania));

        Assert.Contains("plantilla", ex.Message, StringComparison.OrdinalIgnoreCase);
        _mockLogger.Verify(
            l => l.Error(It.IsAny<string>(), It.IsAny<Exception>(), It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }
}
