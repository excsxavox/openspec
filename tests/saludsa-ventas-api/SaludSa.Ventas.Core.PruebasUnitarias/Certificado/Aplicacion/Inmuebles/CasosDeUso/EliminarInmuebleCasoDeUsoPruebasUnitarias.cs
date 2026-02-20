using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Inmuebles.CasosDeUso;

/// <summary>
/// Pruebas unitarias para EliminarInmuebleCasoDeUso.
/// </summary>
public class EliminarInmuebleCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IInmuebleRepositorio> _mockRepositorio;
    private readonly Mock<ILogger<EliminarInmuebleCasoDeUso>> _mockLogger;
    private readonly EliminarInmuebleCasoDeUso _casoDeUso;

    public EliminarInmuebleCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IInmuebleRepositorio>();
        _mockLogger = new Mock<ILogger<EliminarInmuebleCasoDeUso>>();
        _casoDeUso = new EliminarInmuebleCasoDeUso(
            _mockRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EliminarInmuebleCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EliminarInmuebleCasoDeUso(_mockRepositorio.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarResultadoExitoso()
    {
        var idInmueble = Guid.NewGuid();
        var inmueble = new Inmueble
        {
            IdInmuebles = idInmueble
        };
        inmueble.MarcarCreacion("test");

        var request = new EliminarInmuebleRequest(IdInmuebles: idInmueble);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idInmueble, It.IsAny<CancellationToken>()))
            .ReturnsAsync(inmueble);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdConTrackingAsync(idInmueble, It.IsAny<CancellationToken>()))
            .ReturnsAsync(inmueble);

        _mockRepositorio
            .Setup(r => r.ActualizarAsync(It.IsAny<Inmueble>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(inmueble);

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsExitoso);
        Assert.Equal(idInmueble, resultado.Valor!.IdInmuebles);
    }

    [Fact]
    public async Task EjecutarAsync_ConInmuebleInexistente_DeberiaRetornarFallo()
    {
        var idInmueble = Guid.NewGuid();
        var request = new EliminarInmuebleRequest(IdInmuebles: idInmueble);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idInmueble, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Inmueble?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("No se encontró", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConInmuebleYaInactivo_DeberiaRetornarFallo()
    {
        var idInmueble = Guid.NewGuid();
        var inmuebleInactivo = new Inmueble
        {
            IdInmuebles = idInmueble
        };
        inmuebleInactivo.MarcarCreacion("test");
        inmuebleInactivo.MarcarEliminacion("test");

        var request = new EliminarInmuebleRequest(IdInmuebles: idInmueble);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idInmueble, It.IsAny<CancellationToken>()))
            .ReturnsAsync(inmuebleInactivo);

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("ya está inactivo", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRetornarFallo()
    {
        var idInmueble = Guid.NewGuid();
        var request = new EliminarInmuebleRequest(IdInmuebles: idInmueble);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idInmueble, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Error de BD"));

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("Error al eliminar inmueble", resultado.Error);
    }
}
