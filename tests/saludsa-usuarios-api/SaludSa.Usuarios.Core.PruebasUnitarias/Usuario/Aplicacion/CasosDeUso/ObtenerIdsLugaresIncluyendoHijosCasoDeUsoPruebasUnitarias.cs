using Moq;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerIdsLugaresIncluyendoHijosCasoDeUso"/>.
/// </summary>
public class ObtenerIdsLugaresIncluyendoHijosCasoDeUsoPruebasUnitarias
{
    private readonly Mock<ILugarRepositorio> _mockLugarRepositorio;
    private readonly ObtenerIdsLugaresIncluyendoHijosCasoDeUso _casoDeUso;

    public ObtenerIdsLugaresIncluyendoHijosCasoDeUsoPruebasUnitarias()
    {
        _mockLugarRepositorio = new Mock<ILugarRepositorio>();
        _casoDeUso = new ObtenerIdsLugaresIncluyendoHijosCasoDeUso(_mockLugarRepositorio.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerIdsLugaresIncluyendoHijosCasoDeUso(null!));

        Assert.Equal("lugarRepositorio", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdLugarVacio_DeberiaRetornarVacio()
    {
        var resultado = await _casoDeUso.EjecutarAsync(Guid.Empty, Guid.NewGuid());

        Assert.Empty(resultado);
        _mockLugarRepositorio.Verify(
            r => r.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoLugarNoExiste_DeberiaRetornarVacio()
    {
        var idLugar = Guid.NewGuid();
        _mockLugarRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idLugar, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Lugar?)null);

        var resultado = await _casoDeUso.EjecutarAsync(idLugar, null);

        Assert.Empty(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoLugarInactivo_DeberiaRetornarVacio()
    {
        var lugar = CrearLugarActivo();
        lugar.Desactivar("test");
        _mockLugarRepositorio
            .Setup(r => r.ObtenerPorIdAsync(lugar.IdLugar, It.IsAny<CancellationToken>()))
            .ReturnsAsync(lugar);

        var resultado = await _casoDeUso.EjecutarAsync(lugar.IdLugar, lugar.IdCompania);

        Assert.Empty(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoIdCompaniaNoCoincide_DeberiaRetornarVacio()
    {
        var lugar = CrearLugarActivo();
        var otroTenant = Guid.NewGuid();
        _mockLugarRepositorio
            .Setup(r => r.ObtenerPorIdAsync(lugar.IdLugar, It.IsAny<CancellationToken>()))
            .ReturnsAsync(lugar);

        var resultado = await _casoDeUso.EjecutarAsync(lugar.IdLugar, otroTenant);

        Assert.Empty(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_SinFiltroCompania_DeberiaIncluirRaizYDescendientes()
    {
        var raiz = CrearLugarActivo();
        var hijo = CrearLugarHijo(raiz.IdCompania, raiz.IdZona, raiz.IdLugar);
        var nieto = CrearLugarHijo(raiz.IdCompania, raiz.IdZona, hijo.IdLugar);

        _mockLugarRepositorio
            .Setup(r => r.ObtenerPorIdAsync(raiz.IdLugar, It.IsAny<CancellationToken>()))
            .ReturnsAsync(raiz);
        _mockLugarRepositorio
            .Setup(r => r.ObtenerHijosAsync(raiz.IdLugar, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Lugar> { hijo });
        _mockLugarRepositorio
            .Setup(r => r.ObtenerHijosAsync(hijo.IdLugar, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Lugar> { nieto });
        _mockLugarRepositorio
            .Setup(r => r.ObtenerHijosAsync(nieto.IdLugar, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Lugar>());

        var resultado = await _casoDeUso.EjecutarAsync(raiz.IdLugar, null);

        Assert.Equal(3, resultado.Count);
        Assert.Equal(raiz.IdLugar, resultado[0]);
        Assert.Contains(hijo.IdLugar, resultado);
        Assert.Contains(nieto.IdLugar, resultado);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdCompaniaCoincidente_DeberiaRetornarJerarquia()
    {
        var raiz = CrearLugarActivo();
        _mockLugarRepositorio
            .Setup(r => r.ObtenerPorIdAsync(raiz.IdLugar, It.IsAny<CancellationToken>()))
            .ReturnsAsync(raiz);
        _mockLugarRepositorio
            .Setup(r => r.ObtenerHijosAsync(raiz.IdLugar, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Lugar>());

        var resultado = await _casoDeUso.EjecutarAsync(raiz.IdLugar, raiz.IdCompania);

        Assert.Single(resultado);
        Assert.Equal(raiz.IdLugar, resultado[0]);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdCompaniaVacioEnFiltro_DeberiaIgnorarFiltro()
    {
        var raiz = CrearLugarActivo();
        _mockLugarRepositorio
            .Setup(r => r.ObtenerPorIdAsync(raiz.IdLugar, It.IsAny<CancellationToken>()))
            .ReturnsAsync(raiz);
        _mockLugarRepositorio
            .Setup(r => r.ObtenerHijosAsync(raiz.IdLugar, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Lugar>());

        var resultado = await _casoDeUso.EjecutarAsync(raiz.IdLugar, Guid.Empty);

        Assert.Single(resultado);
        Assert.Equal(raiz.IdLugar, resultado[0]);
    }

    private static Lugar CrearLugarActivo()
    {
        var idCompania = Guid.NewGuid();
        var idZona = Guid.NewGuid();
        return new Lugar(
            idCompania,
            idZona,
            null,
            "COD-R",
            "Raíz",
            "sistema");
    }

    private static Lugar CrearLugarHijo(Guid idCompania, Guid idZona, Guid idPadre)
    {
        return new Lugar(
            idCompania,
            idZona,
            idPadre,
            $"COD-{Guid.NewGuid():N}"[..8],
            "Hijo",
            "sistema");
    }
}
