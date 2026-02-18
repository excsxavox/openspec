using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerLugarPorIdAffinityCasoDeUso"/>.
/// </summary>
public class ObtenerLugarPorIdAffinityCasoDeUsoPruebasUnitarias
{
    private readonly Mock<ILugarRepositorio> _mockLugarRepositorio;
    private readonly Mock<ILogger<ObtenerLugarPorIdAffinityCasoDeUso>> _mockLogger;
    private readonly ObtenerLugarPorIdAffinityCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias.
    /// </summary>
    public ObtenerLugarPorIdAffinityCasoDeUsoPruebasUnitarias()
    {
        _mockLugarRepositorio = new Mock<ILugarRepositorio>();
        _mockLogger = new Mock<ILogger<ObtenerLugarPorIdAffinityCasoDeUso>>();
        _casoDeUso = new ObtenerLugarPorIdAffinityCasoDeUso(
            _mockLugarRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConLugarRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerLugarPorIdAffinityCasoDeUso(null!, _mockLogger.Object));

        Assert.Equal("lugarRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerLugarPorIdAffinityCasoDeUso(_mockLugarRepositorio.Object, null!));

        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdAffinityCero_DeberiaRetornarNull()
    {
        var resultado = await _casoDeUso.EjecutarAsync(0);

        Assert.Null(resultado);
        _mockLugarRepositorio.Verify(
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
        _mockLugarRepositorio.Verify(
            r => r.ObtenerPorIdAffinityAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoLugarNoExiste_DeberiaRetornarNull()
    {
        const int idAffinity = 123;
        _mockLugarRepositorio
            .Setup(r => r.ObtenerPorIdAffinityAsync(idAffinity, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Lugar?)null);

        var resultado = await _casoDeUso.EjecutarAsync(idAffinity);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoLugarExiste_DeberiaRetornarLugarDetalleDto()
    {
        const int idAffinity = 456;
        var lugar = CrearLugarConIdAffinity(idAffinity);
        _mockLugarRepositorio
            .Setup(r => r.ObtenerPorIdAffinityAsync(idAffinity, It.IsAny<CancellationToken>()))
            .ReturnsAsync(lugar);

        var resultado = await _casoDeUso.EjecutarAsync(idAffinity);

        Assert.NotNull(resultado);
        Assert.Equal(lugar.IdLugar, resultado.IdLugar);
        Assert.Equal(lugar.IdCompania, resultado.IdCompania);
        Assert.Equal(lugar.IdZona, resultado.IdZona);
        Assert.Equal(lugar.IdLugarPadre, resultado.IdLugarPadre);
        Assert.Equal(lugar.CodigoLugar, resultado.CodigoLugar);
        Assert.Equal(lugar.NombreLugar, resultado.NombreLugar);
        Assert.Equal(lugar.Activo, resultado.Activo);
        Assert.Equal(lugar.IdAffinity, resultado.IdAffinity);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRetornarNull()
    {
        const int idAffinity = 789;
        _mockLugarRepositorio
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
        _mockLugarRepositorio
            .Setup(r => r.ObtenerPorIdAffinityAsync(idAffinity, token))
            .ReturnsAsync((Lugar?)null);

        await _casoDeUso.EjecutarAsync(idAffinity, token);

        _mockLugarRepositorio.Verify(
            r => r.ObtenerPorIdAffinityAsync(idAffinity, token),
            Times.Once);
    }

    private static Lugar CrearLugarConIdAffinity(int idAffinity)
    {
        var idCompania = Guid.NewGuid();
        var idZona = Guid.NewGuid();
        var lugar = new Lugar(
            idCompania,
            idZona,
            null,
            "COD001",
            "Lugar de Prueba",
            "usuario-test");
        lugar.EstablecerIdAffinity(idAffinity, "usuario-test");
        return lugar;
    }
}
