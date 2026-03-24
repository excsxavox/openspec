using Moq;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ActualizarNombreCarpetaBlobCompaniaNegocioCasoDeUso"/>.
/// </summary>
public class ActualizarNombreCarpetaBlobCompaniaNegocioCasoDeUsoPruebasUnitarias
{
    private readonly Mock<ICompaniaNegocioRepositorio> _mockRepositorio = new();

    [Fact]
    public async Task EjecutarAsync_ConNombreVacio_DeberiaRetornarExitoFalse()
    {
        var sut = new ActualizarNombreCarpetaBlobCompaniaNegocioCasoDeUso(_mockRepositorio.Object);

        var (exito, mensaje) = await sut.EjecutarAsync(Guid.NewGuid(), "   ");

        Assert.False(exito);
        Assert.Contains("requerido", mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoNegocioNoExiste_DeberiaRetornarExitoFalse()
    {
        var idTenant = Guid.NewGuid();
        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CompaniaNegocio?)null);

        var sut = new ActualizarNombreCarpetaBlobCompaniaNegocioCasoDeUso(_mockRepositorio.Object);

        var (exito, mensaje) = await sut.EjecutarAsync(idTenant, "Digitalizacion_Test");

        Assert.False(exito);
        Assert.Contains("no encontrado", mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoYaTieneNombreCarpeta_DeberiaRetornarExitoSinActualizar()
    {
        var idTenant = Guid.NewGuid();
        var idCodigoRol = Guid.NewGuid();
        var negocio = new CompaniaNegocio(Guid.NewGuid(), null, idCodigoRol, "SPONSOR", "Sponsor", "test");
        negocio.EstablecerNombreCarpetaBlob("existente", "test");

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync(negocio);

        var sut = new ActualizarNombreCarpetaBlobCompaniaNegocioCasoDeUso(_mockRepositorio.Object);

        var (exito, mensaje) = await sut.EjecutarAsync(idTenant, "Digitalizacion_Nuevo");

        Assert.True(exito);
        Assert.Null(mensaje);
        _mockRepositorio.Verify(r => r.ActualizarAsync(It.IsAny<CompaniaNegocio>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockRepositorio.Verify(r => r.GuardarCambiosAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoVacioYActivo_DeberiaGuardar()
    {
        var idTenant = Guid.NewGuid();
        var idCodigoRol = Guid.NewGuid();
        var negocio = new CompaniaNegocio(Guid.NewGuid(), null, idCodigoRol, "SPONSOR", "Sponsor", "test");

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync(negocio);
        _mockRepositorio
            .Setup(r => r.GuardarCambiosAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var sut = new ActualizarNombreCarpetaBlobCompaniaNegocioCasoDeUso(_mockRepositorio.Object);

        var (exito, mensaje) = await sut.EjecutarAsync(idTenant, "Digitalizacion_MiSponsor");

        Assert.True(exito);
        Assert.Null(mensaje);
        _mockRepositorio.Verify(r => r.ActualizarAsync(negocio, It.IsAny<CancellationToken>()), Times.Once);
        _mockRepositorio.Verify(r => r.GuardarCambiosAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
