using Moq;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerJerarquiaLugaresCasoDeUso"/>.
/// </summary>
public class ObtenerJerarquiaLugaresCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IServicioJerarquiaLugar> _mockServicioJerarquiaLugar;
    private readonly Mock<ICompaniaNegocioRepositorio> _mockCompaniaNegocioRepositorio;
    private readonly Mock<IObtenerJerarquiaZonasCasoDeUso> _mockObtenerJerarquiaZonasCasoDeUso;
    private readonly Mock<IUsuarioLugarRepositorio> _mockUsuarioLugarRepositorio;
    private readonly Mock<IUsuarioZonaRepositorio> _mockUsuarioZonaRepositorio;
    private readonly Mock<IJerarquiaZonaRepositorio> _mockJerarquiaZonaRepositorio;
    private readonly Mock<ILugarRepositorio> _mockLugarRepositorio;
    private readonly ObtenerJerarquiaLugaresCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias.
    /// </summary>
    public ObtenerJerarquiaLugaresCasoDeUsoPruebasUnitarias()
    {
        _mockServicioJerarquiaLugar = new Mock<IServicioJerarquiaLugar>();
        _mockCompaniaNegocioRepositorio = new Mock<ICompaniaNegocioRepositorio>();
        _mockObtenerJerarquiaZonasCasoDeUso = new Mock<IObtenerJerarquiaZonasCasoDeUso>();
        _mockUsuarioLugarRepositorio = new Mock<IUsuarioLugarRepositorio>();
        _mockUsuarioZonaRepositorio = new Mock<IUsuarioZonaRepositorio>();
        _mockJerarquiaZonaRepositorio = new Mock<IJerarquiaZonaRepositorio>();
        _mockLugarRepositorio = new Mock<ILugarRepositorio>();
        _casoDeUso = new ObtenerJerarquiaLugaresCasoDeUso(
            _mockServicioJerarquiaLugar.Object,
            _mockCompaniaNegocioRepositorio.Object,
            _mockObtenerJerarquiaZonasCasoDeUso.Object,
            _mockUsuarioLugarRepositorio.Object,
            _mockUsuarioZonaRepositorio.Object,
            _mockJerarquiaZonaRepositorio.Object,
            _mockLugarRepositorio.Object);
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
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarJerarquiaLugaresRespuesta()
    {
        var idCompania = Guid.NewGuid();
        var idZona = Guid.NewGuid();
        var lugarHoja = new LugarHoja(
            Guid.NewGuid(),
            idCompania,
            idZona,
            null,
            "COD",
            "Lugar Test",
            true,
            null);
        var componentesLugar = new List<ILugarComponente> { lugarHoja };
        var jerarquiaZonas = new JerarquiaZonasRespuesta(idCompania, new List<JerarquiaZonaDto>());

        _mockServicioJerarquiaLugar
            .Setup(s => s.ConstruirJerarquiaPorCompaniaAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(componentesLugar);
        _mockObtenerJerarquiaZonasCasoDeUso
            .Setup(o => o.EjecutarAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(jerarquiaZonas);
        _mockCompaniaNegocioRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync((SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.CompaniaNegocio?)null);

        var resultado = await _casoDeUso.EjecutarAsync(idCompania);

        Assert.NotNull(resultado);
        Assert.Equal(idCompania, resultado.IdCompania);
        Assert.Single(resultado.Lugares);
        Assert.Equal(lugarHoja.IdLugar, resultado.Lugares[0].IdLugar);
        Assert.Equal(lugarHoja.NombreLugar, resultado.Lugares[0].NombreLugar);
        Assert.NotNull(resultado.Zonas);
        Assert.Empty(resultado.Zonas);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelServicio_DeberiaLanzarEntidadNoEncontradaException()
    {
        var idCompania = Guid.NewGuid();
        _mockServicioJerarquiaLugar
            .Setup(s => s.ConstruirJerarquiaPorCompaniaAsync(idCompania, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error"));

        var ex = await Assert.ThrowsAsync<SaludSa.Compartido.Dominio.Excepciones.EntidadNoEncontradaException>(() =>
            _casoDeUso.EjecutarAsync(idCompania));

        Assert.Contains("Lugares", ex.Message);
    }
}
