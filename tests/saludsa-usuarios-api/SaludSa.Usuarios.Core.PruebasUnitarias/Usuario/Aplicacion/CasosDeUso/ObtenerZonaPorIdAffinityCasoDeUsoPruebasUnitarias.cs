using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerZonaPorIdAffinityCasoDeUso"/>.
/// </summary>
public class ObtenerZonaPorIdAffinityCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IJerarquiaZonaRepositorio> _mockJerarquiaZonaRepositorio;
    private readonly Mock<ILogger<ObtenerZonaPorIdAffinityCasoDeUso>> _mockLogger;
    private readonly ObtenerZonaPorIdAffinityCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias.
    /// </summary>
    public ObtenerZonaPorIdAffinityCasoDeUsoPruebasUnitarias()
    {
        _mockJerarquiaZonaRepositorio = new Mock<IJerarquiaZonaRepositorio>();
        _mockLogger = new Mock<ILogger<ObtenerZonaPorIdAffinityCasoDeUso>>();
        _casoDeUso = new ObtenerZonaPorIdAffinityCasoDeUso(
            _mockJerarquiaZonaRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConJerarquiaZonaRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerZonaPorIdAffinityCasoDeUso(null!, _mockLogger.Object));

        Assert.Equal("jerarquiaZonaRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerZonaPorIdAffinityCasoDeUso(_mockJerarquiaZonaRepositorio.Object, null!));

        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdAffinityCero_DeberiaRetornarNull()
    {
        var resultado = await _casoDeUso.EjecutarAsync(0);

        Assert.Null(resultado);
        _mockJerarquiaZonaRepositorio.Verify(
            r => r.ObtenerPorIdAffinityAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-100)]
    public async Task EjecutarAsync_ConIdAffinityNegativo_DeberiaRetornarNull(int idAffinity)
    {
        var resultado = await _casoDeUso.EjecutarAsync(idAffinity);

        Assert.Null(resultado);
        _mockJerarquiaZonaRepositorio.Verify(
            r => r.ObtenerPorIdAffinityAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoZonaNoExiste_DeberiaRetornarNull()
    {
        const int idAffinity = 123;
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerPorIdAffinityAsync(idAffinity, It.IsAny<CancellationToken>()))
            .ReturnsAsync((JerarquiaZona?)null);

        var resultado = await _casoDeUso.EjecutarAsync(idAffinity);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoZonaExiste_DeberiaRetornarZonaDetalleDto()
    {
        const int idAffinity = 456;
        var zona = CrearZona();
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerPorIdAffinityAsync(idAffinity, It.IsAny<CancellationToken>()))
            .ReturnsAsync(zona);

        var resultado = await _casoDeUso.EjecutarAsync(idAffinity);

        Assert.NotNull(resultado);
        Assert.Equal(zona.IdZona, resultado.IdZona);
        Assert.Equal(zona.IdCompania, resultado.IdCompania);
        Assert.Equal(zona.IdZonaPadre, resultado.IdZonaPadre);
        Assert.Equal(zona.TipoZona, resultado.TipoZona);
        Assert.Equal(zona.NombreZona, resultado.NombreZona);
        Assert.Equal(zona.RutaZona, resultado.RutaZona);
        Assert.Equal(zona.Nivel, resultado.Nivel);
        Assert.Equal(zona.Activo, resultado.Activo);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRetornarNull()
    {
        const int idAffinity = 789;
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerPorIdAffinityAsync(idAffinity, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de base de datos"));

        var resultado = await _casoDeUso.EjecutarAsync(idAffinity);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_RespetandoCancellationToken_DeberiaPasarTokenAlRepositorio()
    {
        var cts = new CancellationTokenSource();
        var token = cts.Token;
        const int idAffinity = 100;
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerPorIdAffinityAsync(idAffinity, token))
            .ReturnsAsync((JerarquiaZona?)null);

        await _casoDeUso.EjecutarAsync(idAffinity, token);

        _mockJerarquiaZonaRepositorio.Verify(
            r => r.ObtenerPorIdAffinityAsync(idAffinity, token),
            Times.Once);
    }

    private static JerarquiaZona CrearZona()
    {
        var idCompania = Guid.NewGuid();
        var zona = new JerarquiaZona(
            idCompania,
            null,
            "REGION",
            "Zona de Prueba",
            "/raiz/123",
            1,
            "usuario-test");
        zona.EstablecerIdAffinity(456, "usuario-test");
        return zona;
    }
}
