using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerJerarquiaZonasCasoDeUso"/>.
/// </summary>
public class ObtenerJerarquiaZonasCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IServicioJerarquiaZona> _mockServicioJerarquiaZona;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ObtenerJerarquiaZonasCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias.
    /// </summary>
    public ObtenerJerarquiaZonasCasoDeUsoPruebasUnitarias()
    {
        _mockServicioJerarquiaZona = new Mock<IServicioJerarquiaZona>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ObtenerJerarquiaZonasCasoDeUso(
            _mockServicioJerarquiaZona.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConServicioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerJerarquiaZonasCasoDeUso(null!, _mockLogger.Object));

        Assert.Equal("servicioJerarquiaZona", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerJerarquiaZonasCasoDeUso(_mockServicioJerarquiaZona.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdCompaniaVacio_DeberiaLanzarArgumentException()
    {
        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(Guid.Empty));

        Assert.Equal("idCompania", ex.ParamName);
        Assert.Contains("tenant", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarJerarquiaZonasRespuesta()
    {
        var idCompania = Guid.NewGuid();
        var zonaHoja = new ZonaHoja(new DatosZonaHoja(
            Guid.NewGuid(),
            idCompania,
            null,
            "REGION",
            "Zona Test",
            "/R/1",
            0,
            true,
            null));
        var componentes = new List<IZonaComponente> { zonaHoja };
        _mockServicioJerarquiaZona
            .Setup(s => s.ConstruirJerarquiaPorCompaniaAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(componentes);

        var resultado = await _casoDeUso.EjecutarAsync(idCompania);

        Assert.NotNull(resultado);
        Assert.Equal(idCompania, resultado.IdCompania);
        Assert.Single(resultado.Zonas);
        Assert.Equal(zonaHoja.IdZona, resultado.Zonas[0].IdZona);
        Assert.Equal(zonaHoja.NombreZona, resultado.Zonas[0].NombreZona);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelServicio_DeberiaLoguearYLanzarErrorOperacionException()
    {
        var idCompania = Guid.NewGuid();
        _mockServicioJerarquiaZona
            .Setup(s => s.ConstruirJerarquiaPorCompaniaAsync(idCompania, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error servicio"));

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _casoDeUso.EjecutarAsync(idCompania));

        Assert.Contains("jerarquía de zonas", ex.Message, StringComparison.OrdinalIgnoreCase);
        _mockLogger.Verify(
            l => l.Error(It.Is<string>(s => s.Contains("jerarquía de zonas", StringComparison.OrdinalIgnoreCase)), It.IsAny<Exception>()),
            Times.Once);
    }
}
