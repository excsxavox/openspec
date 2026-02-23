using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerZonaPorIdCasoDeUso"/>.
/// </summary>
public class ObtenerZonaPorIdCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IJerarquiaZonaRepositorio> _mockJerarquiaZonaRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ObtenerZonaPorIdCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias.
    /// </summary>
    public ObtenerZonaPorIdCasoDeUsoPruebasUnitarias()
    {
        _mockJerarquiaZonaRepositorio = new Mock<IJerarquiaZonaRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ObtenerZonaPorIdCasoDeUso(
            _mockJerarquiaZonaRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConJerarquiaZonaRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerZonaPorIdCasoDeUso(null!, _mockLogger.Object));

        Assert.Equal("jerarquiaZonaRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerZonaPorIdCasoDeUso(_mockJerarquiaZonaRepositorio.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdZonaVacio_DeberiaLanzarArgumentException()
    {
        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(Guid.Empty));

        Assert.Equal("idZona", ex.ParamName);
        Assert.Contains("requerido", ex.Message);
        _mockJerarquiaZonaRepositorio.Verify(
            r => r.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoZonaNoExiste_DeberiaLanzarEntidadNoEncontradaException()
    {
        var idZona = Guid.NewGuid();
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idZona, It.IsAny<CancellationToken>()))
            .ReturnsAsync((JerarquiaZona?)null);

        var ex = await Assert.ThrowsAsync<EntidadNoEncontradaException>(() =>
            _casoDeUso.EjecutarAsync(idZona));

        Assert.Contains("Zona", ex.Message);
        Assert.Contains(idZona.ToString(), ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarZonaDetalleDto()
    {
        var zona = CrearZona();
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerPorIdAsync(zona.IdZona, It.IsAny<CancellationToken>()))
            .ReturnsAsync(zona);

        var resultado = await _casoDeUso.EjecutarAsync(zona.IdZona);

        Assert.NotNull(resultado);
        Assert.Equal(zona.IdZona, resultado.IdZona);
        Assert.Equal(zona.IdCompania, resultado.IdCompania);
        Assert.Equal(zona.IdZonaPadre, resultado.IdZonaPadre);
        Assert.Equal(zona.TipoZona, resultado.TipoZona);
        Assert.Equal(zona.NombreZona, resultado.NombreZona);
        Assert.Equal(zona.RutaZona, resultado.RutaZona);
        Assert.Equal(zona.Nivel, resultado.Nivel);
        Assert.Equal(zona.Activo, resultado.Activo);
        _mockJerarquiaZonaRepositorio.Verify(
            r => r.ObtenerPorIdAsync(zona.IdZona, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaLoguearYLanzarErrorOperacionException()
    {
        var idZona = Guid.NewGuid();
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idZona, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de BD"));

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _casoDeUso.EjecutarAsync(idZona));

        Assert.Contains("zona", ex.Message, StringComparison.OrdinalIgnoreCase);
        _mockLogger.Verify(
            l => l.Error(It.Is<string>(s => s.Contains("obtener zona", StringComparison.OrdinalIgnoreCase)), It.IsAny<Exception>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConEntidadNoEncontradaException_DeberiaPropagarlaSinEnvolver()
    {
        var idZona = Guid.NewGuid();
        var exOriginal = new EntidadNoEncontradaException("Zona", $"No se encontró la zona con ID: {idZona}");
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idZona, It.IsAny<CancellationToken>()))
            .ThrowsAsync(exOriginal);

        var ex = await Assert.ThrowsAsync<EntidadNoEncontradaException>(() =>
            _casoDeUso.EjecutarAsync(idZona));

        Assert.Same(exOriginal, ex);
    }

    [Fact]
    public async Task EjecutarAsync_RespetandoCancellationToken_DeberiaPasarTokenAlRepositorio()
    {
        var cts = new CancellationTokenSource();
        var token = cts.Token;
        var zona = CrearZona();
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerPorIdAsync(zona.IdZona, token))
            .ReturnsAsync(zona);

        await _casoDeUso.EjecutarAsync(zona.IdZona, token);

        _mockJerarquiaZonaRepositorio.Verify(
            r => r.ObtenerPorIdAsync(zona.IdZona, token),
            Times.Once);
    }

    private static JerarquiaZona CrearZona()
    {
        var idCompania = Guid.NewGuid();
        return new JerarquiaZona(
            idCompania,
            null,
            "REGION",
            "Zona Test",
            "/REGION/1",
            0,
            "sistema");
    }
}
