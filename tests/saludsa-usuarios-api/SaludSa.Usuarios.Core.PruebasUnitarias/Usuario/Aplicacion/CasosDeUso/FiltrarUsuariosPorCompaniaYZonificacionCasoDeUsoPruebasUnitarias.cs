using Moq;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="FiltrarUsuariosPorCompaniaYZonificacionCasoDeUso"/>.
/// </summary>
public class FiltrarUsuariosPorCompaniaYZonificacionCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IObtenerIdsLugaresIncluyendoHijosCasoDeUso> _mockObtenerIdsHijos;
    private readonly FiltrarUsuariosPorCompaniaYZonificacionCasoDeUso _casoDeUso;

    public FiltrarUsuariosPorCompaniaYZonificacionCasoDeUsoPruebasUnitarias()
    {
        _mockObtenerIdsHijos = new Mock<IObtenerIdsLugaresIncluyendoHijosCasoDeUso>();
        _casoDeUso = new FiltrarUsuariosPorCompaniaYZonificacionCasoDeUso(_mockObtenerIdsHijos.Object);
    }

    [Fact]
    public void Constructor_ConObtenerIdsNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new FiltrarUsuariosPorCompaniaYZonificacionCasoDeUso(null!));

        Assert.Equal("obtenerIdsLugaresIncluyendoHijosCasoDeUso", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdTenantVacio_DeberiaRetornarListaVacia()
    {
        var idLugar = Guid.NewGuid();

        var resultado = await _casoDeUso.EjecutarAsync(Guid.Empty, [idLugar]);

        Assert.Empty(resultado.IdsLugares);
        _mockObtenerIdsHijos.Verify(
            x => x.EjecutarAsync(It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_ConListaLugaresNull_DeberiaRetornarListaVacia()
    {
        var resultado = await _casoDeUso.EjecutarAsync(Guid.NewGuid(), null!);

        Assert.Empty(resultado.IdsLugares);
        _mockObtenerIdsHijos.Verify(
            x => x.EjecutarAsync(It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_ConListaLugaresVacia_DeberiaRetornarListaVacia()
    {
        var resultado = await _casoDeUso.EjecutarAsync(Guid.NewGuid(), Array.Empty<Guid>());

        Assert.Empty(resultado.IdsLugares);
    }

    [Fact]
    public async Task EjecutarAsync_OmiteIdLugarVacioYExpandeResto()
    {
        var idTenant = Guid.NewGuid();
        var idA = Guid.NewGuid();
        var idB = Guid.NewGuid();
        var idHijo = Guid.NewGuid();

        _mockObtenerIdsHijos
            .Setup(x => x.EjecutarAsync(idA, idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Guid> { idA, idHijo });
        _mockObtenerIdsHijos
            .Setup(x => x.EjecutarAsync(idB, idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Guid> { idB });

        var resultado = await _casoDeUso.EjecutarAsync(
            idTenant,
            [Guid.Empty, idA, idB]);

        Assert.Equal(3, resultado.IdsLugares.Count);
        Assert.Contains(idA, resultado.IdsLugares);
        Assert.Contains(idB, resultado.IdsLugares);
        Assert.Contains(idHijo, resultado.IdsLugares);
        _mockObtenerIdsHijos.Verify(x => x.EjecutarAsync(idA, idTenant, It.IsAny<CancellationToken>()), Times.Once);
        _mockObtenerIdsHijos.Verify(x => x.EjecutarAsync(idB, idTenant, It.IsAny<CancellationToken>()), Times.Once);
        _mockObtenerIdsHijos.Verify(
            x => x.EjecutarAsync(Guid.Empty, It.IsAny<Guid?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_DeduplicaIdsEntreVariasRaices()
    {
        var idTenant = Guid.NewGuid();
        var idCompartido = Guid.NewGuid();

        _mockObtenerIdsHijos
            .Setup(x => x.EjecutarAsync(idCompartido, idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Guid> { idCompartido });

        var resultado = await _casoDeUso.EjecutarAsync(idTenant, [idCompartido, idCompartido]);

        Assert.Single(resultado.IdsLugares);
        Assert.Equal(idCompartido, resultado.IdsLugares[0]);
        _mockObtenerIdsHijos.Verify(
            x => x.EjecutarAsync(idCompartido, idTenant, It.IsAny<CancellationToken>()),
            Times.Exactly(2));
    }
}
