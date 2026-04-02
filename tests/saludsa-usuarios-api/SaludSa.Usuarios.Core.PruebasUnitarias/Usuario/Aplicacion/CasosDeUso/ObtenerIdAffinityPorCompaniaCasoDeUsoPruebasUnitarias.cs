using Moq;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerIdAffinityPorCompaniaCasoDeUso"/>.
/// </summary>
public class ObtenerIdAffinityPorCompaniaCasoDeUsoPruebasUnitarias
{
    private readonly Mock<ICompaniaNegocioRepositorio> _mockCompaniaNegocioRepositorio;
    private readonly ObtenerIdAffinityPorCompaniaCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias.
    /// </summary>
    public ObtenerIdAffinityPorCompaniaCasoDeUsoPruebasUnitarias()
    {
        _mockCompaniaNegocioRepositorio = new Mock<ICompaniaNegocioRepositorio>();
        _casoDeUso = new ObtenerIdAffinityPorCompaniaCasoDeUso(_mockCompaniaNegocioRepositorio.Object);
    }

    [Fact]
    public void Constructor_ConCompaniaNegocioRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerIdAffinityPorCompaniaCasoDeUso(null!));

        Assert.Equal("companiaNegocioRepositorio", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoNoExisteResultado_DeberiaRetornarEncontradoFalseYTodosNull()
    {
        var idTenant = Guid.NewGuid();
        _mockCompaniaNegocioRepositorio
            .Setup(r => r.ObtenerPorIdConCompaniaAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ValueTuple<CompaniaNegocio, Compania>?)null);
        _mockCompaniaNegocioRepositorio
            .Setup(r => r.ObtenerPrimeroActivoPorIdCompaniaTablaCompaniasAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ValueTuple<CompaniaNegocio, Compania>?)null);

        var (idAffinity, encontrado, idCodigoRol, codigoRol, nombreCompania, logoUrl, nombreCarpetaBlob, idTenantNegocio) =
            await _casoDeUso.EjecutarAsync(idTenant);

        Assert.Null(idAffinity);
        Assert.False(encontrado);
        Assert.Null(idCodigoRol);
        Assert.Null(codigoRol);
        Assert.Null(nombreCompania);
        Assert.Null(logoUrl);
        Assert.Null(nombreCarpetaBlob);
        Assert.Null(idTenantNegocio);
        _mockCompaniaNegocioRepositorio.Verify(
            r => r.ObtenerPorIdConCompaniaAsync(idTenant, It.IsAny<CancellationToken>()),
            Times.Once);
        _mockCompaniaNegocioRepositorio.Verify(
            r => r.ObtenerPrimeroActivoPorIdCompaniaTablaCompaniasAsync(idTenant, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoNegocioInactivo_DeberiaRetornarEncontradoFalse()
    {
        var idTenant = Guid.NewGuid();
        var (negocio, compania) = CrearNegocioYCompania(activo: false);
        _mockCompaniaNegocioRepositorio
            .Setup(r => r.ObtenerPorIdConCompaniaAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync((negocio, compania));

        var (idAffinity, encontrado, _, _, _, _, _, _) = await _casoDeUso.EjecutarAsync(idTenant);

        Assert.Null(idAffinity);
        Assert.False(encontrado);
        _mockCompaniaNegocioRepositorio.Verify(
            r => r.ObtenerPrimeroActivoPorIdCompaniaTablaCompaniasAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarDatosCorrectos()
    {
        var idTenant = Guid.NewGuid();
        const int idAffinityEsperado = 100;
        var (negocio, compania) = CrearNegocioYCompania(activo: true, idAffinity: idAffinityEsperado);
        _mockCompaniaNegocioRepositorio
            .Setup(r => r.ObtenerPorIdConCompaniaAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync((negocio, compania));

        var (idAffinity, encontrado, idCodigoRol, codigoRol, nombreCompania, logoUrl, nombreCarpetaBlob, idTenantNegocio) =
            await _casoDeUso.EjecutarAsync(idTenant);

        Assert.Equal(idAffinityEsperado, idAffinity);
        Assert.True(encontrado);
        Assert.Equal(negocio.IdCodigoRol, idCodigoRol);
        Assert.Equal(negocio.CodigoRol, codigoRol);
        Assert.Equal(compania.RazonSocial, nombreCompania);
        Assert.Equal(compania.LogoUrl, logoUrl);
        Assert.Null(nombreCarpetaBlob);
        Assert.Equal(negocio.IdTenant, idTenantNegocio);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoNombreCarpetaBlobInformado_DeberiaRetornarlo()
    {
        var idTenant = Guid.NewGuid();
        var (negocio, compania) = CrearNegocioYCompania(activo: true);
        negocio.EstablecerNombreCarpetaBlob("mi-carpeta", "sistema");
        _mockCompaniaNegocioRepositorio
            .Setup(r => r.ObtenerPorIdConCompaniaAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync((negocio, compania));

        var (_, _, _, _, _, _, nombreCarpetaBlob, _) = await _casoDeUso.EjecutarAsync(idTenant);

        Assert.Equal("mi-carpeta", nombreCarpetaBlob);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoNoHayPorIdTenantPeroSiPorIdCompaniaTablaCompanias_DeberiaRetornarAffinity()
    {
        var idCompaniaTablaCompanias = Guid.NewGuid();
        const int idAffinityEsperado = 200;
        var (negocio, compania) = CrearNegocioYCompania(activo: true, idAffinity: idAffinityEsperado);
        _mockCompaniaNegocioRepositorio
            .Setup(r => r.ObtenerPorIdConCompaniaAsync(idCompaniaTablaCompanias, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ValueTuple<CompaniaNegocio, Compania>?)null);
        _mockCompaniaNegocioRepositorio
            .Setup(r => r.ObtenerPrimeroActivoPorIdCompaniaTablaCompaniasAsync(idCompaniaTablaCompanias, It.IsAny<CancellationToken>()))
            .ReturnsAsync((negocio, compania));

        var (idAffinity, encontrado, _, _, nombreCompania, _, _, idTenantNegocio) =
            await _casoDeUso.EjecutarAsync(idCompaniaTablaCompanias);

        Assert.Equal(idAffinityEsperado, idAffinity);
        Assert.True(encontrado);
        Assert.Equal(compania.RazonSocial, nombreCompania);
        Assert.Equal(negocio.IdTenant, idTenantNegocio);
        _mockCompaniaNegocioRepositorio.Verify(
            r => r.ObtenerPrimeroActivoPorIdCompaniaTablaCompaniasAsync(idCompaniaTablaCompanias, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaPropagarla()
    {
        var idTenant = Guid.NewGuid();
        _mockCompaniaNegocioRepositorio
            .Setup(r => r.ObtenerPorIdConCompaniaAsync(idTenant, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de BD"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(idTenant));
    }

    [Fact]
    public async Task EjecutarAsync_RespetandoCancellationToken_DeberiaPasarTokenAlRepositorio()
    {
        var cts = new CancellationTokenSource();
        var token = cts.Token;
        var idTenant = Guid.NewGuid();
        _mockCompaniaNegocioRepositorio
            .Setup(r => r.ObtenerPorIdConCompaniaAsync(idTenant, token))
            .ReturnsAsync((ValueTuple<CompaniaNegocio, Compania>?)null);
        _mockCompaniaNegocioRepositorio
            .Setup(r => r.ObtenerPrimeroActivoPorIdCompaniaTablaCompaniasAsync(idTenant, token))
            .ReturnsAsync((ValueTuple<CompaniaNegocio, Compania>?)null);

        await _casoDeUso.EjecutarAsync(idTenant, token);

        _mockCompaniaNegocioRepositorio.Verify(
            r => r.ObtenerPorIdConCompaniaAsync(idTenant, token),
            Times.Once);
        _mockCompaniaNegocioRepositorio.Verify(
            r => r.ObtenerPrimeroActivoPorIdCompaniaTablaCompaniasAsync(idTenant, token),
            Times.Once);
    }

    private static (CompaniaNegocio Negocio, Compania Compania) CrearNegocioYCompania(
        bool activo,
        int? idAffinity = 100)
    {
        var idCompania = Guid.NewGuid();
        var idCodigoRol = Guid.NewGuid();
        var negocio = new CompaniaNegocio(
            idCompania,
            null,
            idCodigoRol,
            "SPONSOR",
            "Sponsor",
            "sistema");
        if (idAffinity.HasValue)
            negocio.EstablecerIdAffinity(idAffinity.Value, "sistema");
        if (!activo)
            negocio.Desactivar("sistema");

        var compania = new Compania("COD", "Razón Social Test", TipoUsuario.Interno, "sistema")
        {
            LogoUrl = "https://example.com/logo.png"
        };

        return (negocio, compania);
    }
}
