using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerLugarPorIdCasoDeUso"/>.
/// </summary>
public class ObtenerLugarPorIdCasoDeUsoPruebasUnitarias
{
    private readonly Mock<ILugarRepositorio> _mockLugarRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ObtenerLugarPorIdCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias.
    /// </summary>
    public ObtenerLugarPorIdCasoDeUsoPruebasUnitarias()
    {
        _mockLugarRepositorio = new Mock<ILugarRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ObtenerLugarPorIdCasoDeUso(
            _mockLugarRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConLugarRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerLugarPorIdCasoDeUso(null!, _mockLogger.Object));

        Assert.Equal("lugarRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerLugarPorIdCasoDeUso(_mockLugarRepositorio.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdLugarVacio_DeberiaLanzarArgumentException()
    {
        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(Guid.Empty));

        Assert.Equal("idLugar", ex.ParamName);
        Assert.Contains("requerido", ex.Message);
        _mockLugarRepositorio.Verify(
            r => r.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoLugarNoExiste_DeberiaLanzarEntidadNoEncontradaException()
    {
        var idLugar = Guid.NewGuid();
        _mockLugarRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idLugar, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Lugar?)null);

        var ex = await Assert.ThrowsAsync<EntidadNoEncontradaException>(() =>
            _casoDeUso.EjecutarAsync(idLugar));

        Assert.Contains("Lugar", ex.Message);
        Assert.Contains(idLugar.ToString(), ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarLugarDetalleDto()
    {
        var lugar = CrearLugar();
        _mockLugarRepositorio
            .Setup(r => r.ObtenerPorIdAsync(lugar.IdLugar, It.IsAny<CancellationToken>()))
            .ReturnsAsync(lugar);

        var resultado = await _casoDeUso.EjecutarAsync(lugar.IdLugar);

        Assert.NotNull(resultado);
        Assert.Equal(lugar.IdLugar, resultado.IdLugar);
        Assert.Equal(lugar.IdCompania, resultado.IdCompania);
        Assert.Equal(lugar.IdZona, resultado.IdZona);
        Assert.Equal(lugar.IdLugarPadre, resultado.IdLugarPadre);
        Assert.Equal(lugar.CodigoLugar, resultado.CodigoLugar);
        Assert.Equal(lugar.NombreLugar, resultado.NombreLugar);
        Assert.Equal(lugar.Activo, resultado.Activo);
        Assert.Equal(lugar.IdAffinity, resultado.IdAffinity);
        _mockLugarRepositorio.Verify(
            r => r.ObtenerPorIdAsync(lugar.IdLugar, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaLoguearYLanzarErrorOperacionException()
    {
        var idLugar = Guid.NewGuid();
        _mockLugarRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idLugar, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de BD"));

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _casoDeUso.EjecutarAsync(idLugar));

        Assert.Contains("lugar", ex.Message, StringComparison.OrdinalIgnoreCase);
        _mockLogger.Verify(
            l => l.Error(It.Is<string>(s => s.Contains("obtener lugar", StringComparison.OrdinalIgnoreCase)), It.IsAny<Exception>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConEntidadNoEncontradaException_DeberiaPropagarlaSinEnvolver()
    {
        var idLugar = Guid.NewGuid();
        var exOriginal = new EntidadNoEncontradaException("Lugar", $"No se encontró el lugar con ID: {idLugar}");
        _mockLugarRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idLugar, It.IsAny<CancellationToken>()))
            .ThrowsAsync(exOriginal);

        var ex = await Assert.ThrowsAsync<EntidadNoEncontradaException>(() =>
            _casoDeUso.EjecutarAsync(idLugar));

        Assert.Same(exOriginal, ex);
    }

    [Fact]
    public async Task EjecutarAsync_RespetandoCancellationToken_DeberiaPasarTokenAlRepositorio()
    {
        var cts = new CancellationTokenSource();
        var token = cts.Token;
        var lugar = CrearLugar();
        _mockLugarRepositorio
            .Setup(r => r.ObtenerPorIdAsync(lugar.IdLugar, token))
            .ReturnsAsync(lugar);

        await _casoDeUso.EjecutarAsync(lugar.IdLugar, token);

        _mockLugarRepositorio.Verify(
            r => r.ObtenerPorIdAsync(lugar.IdLugar, token),
            Times.Once);
    }

    private static Lugar CrearLugar()
    {
        var idCompania = Guid.NewGuid();
        var idZona = Guid.NewGuid();
        var lugar = new Lugar(
            idCompania,
            idZona,
            null,
            "COD001",
            "Lugar Test",
            "sistema");
        lugar.EstablecerIdAffinity(50, "sistema");
        return lugar;
    }
}
