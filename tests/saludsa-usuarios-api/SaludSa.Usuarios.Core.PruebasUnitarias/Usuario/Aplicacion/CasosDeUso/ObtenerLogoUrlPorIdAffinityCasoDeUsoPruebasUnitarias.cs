using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerLogoUrlPorIdAffinityCasoDeUso"/>.
/// </summary>
public class ObtenerLogoUrlPorIdAffinityCasoDeUsoPruebasUnitarias
{
    private readonly Mock<ICompaniaNegocioRepositorio> _mockCompaniaNegocioRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ObtenerLogoUrlPorIdAffinityCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias.
    /// </summary>
    public ObtenerLogoUrlPorIdAffinityCasoDeUsoPruebasUnitarias()
    {
        _mockCompaniaNegocioRepositorio = new Mock<ICompaniaNegocioRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ObtenerLogoUrlPorIdAffinityCasoDeUso(
            _mockCompaniaNegocioRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConCompaniaNegocioRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerLogoUrlPorIdAffinityCasoDeUso(null!, _mockLogger.Object));

        Assert.Equal("companiaNegocioRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerLogoUrlPorIdAffinityCasoDeUso(_mockCompaniaNegocioRepositorio.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_SinNegocios_DeberiaRetornarEncontradoFalse()
    {
        const int idAffinity = 100;
        _mockCompaniaNegocioRepositorio
            .Setup(r => r.ObtenerConFiltrosOpcionalesAsync(null, idAffinity, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<(CompaniaNegocio Negocio, Compania Compania)>());

        var (encontrado, nombreCompania, logoUrl) = await _casoDeUso.EjecutarAsync(idAffinity);

        Assert.False(encontrado);
        Assert.Null(nombreCompania);
        Assert.Null(logoUrl);
    }

    [Fact]
    public async Task EjecutarAsync_SinSponsorActivo_DeberiaRetornarEncontradoFalse()
    {
        const int idAffinity = 100;
        var (negocio, compania) = CrearNegocioYCompania(codigoRol: "TPA");
        _mockCompaniaNegocioRepositorio
            .Setup(r => r.ObtenerConFiltrosOpcionalesAsync(null, idAffinity, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<(CompaniaNegocio Negocio, Compania Compania)> { (negocio, compania) });

        var (encontrado, _, _) = await _casoDeUso.EjecutarAsync(idAffinity);

        Assert.False(encontrado);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarNombreYLogoUrl()
    {
        const int idAffinity = 200;
        var (negocio, compania) = CrearNegocioYCompania(codigoRol: "SPONSOR");
        negocio.EstablecerIdAffinity(idAffinity, "sistema");
        _mockCompaniaNegocioRepositorio
            .Setup(r => r.ObtenerConFiltrosOpcionalesAsync(null, idAffinity, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<(CompaniaNegocio Negocio, Compania Compania)> { (negocio, compania) });

        var (encontrado, nombreCompania, logoUrl) = await _casoDeUso.EjecutarAsync(idAffinity);

        Assert.True(encontrado);
        Assert.Equal(compania.RazonSocial, nombreCompania);
        Assert.Equal(compania.LogoUrl, logoUrl);
    }

    [Fact]
    public async Task EjecutarAsync_RespetandoCancellationToken_DeberiaPasarTokenAlRepositorio()
    {
        var cts = new CancellationTokenSource();
        var token = cts.Token;
        const int idAffinity = 1;
        _mockCompaniaNegocioRepositorio
            .Setup(r => r.ObtenerConFiltrosOpcionalesAsync(null, idAffinity, token))
            .ReturnsAsync(new List<(CompaniaNegocio Negocio, Compania Compania)>());

        await _casoDeUso.EjecutarAsync(idAffinity, token);

        _mockCompaniaNegocioRepositorio.Verify(
            r => r.ObtenerConFiltrosOpcionalesAsync(null, idAffinity, token),
            Times.Once);
    }

    private static (CompaniaNegocio Negocio, Compania Compania) CrearNegocioYCompania(string codigoRol = "SPONSOR")
    {
        var idCompania = Guid.NewGuid();
        var idCodigoRol = Guid.NewGuid();
        var negocio = new CompaniaNegocio(
            idCompania,
            null,
            idCodigoRol,
            codigoRol,
            "Nombre Rol",
            "sistema");
        var compania = new Compania("COD", "Razón Social", TipoUsuario.Interno, "sistema")
        {
            LogoUrl = "https://example.com/logo.png"
        };
        return (negocio, compania);
    }
}
