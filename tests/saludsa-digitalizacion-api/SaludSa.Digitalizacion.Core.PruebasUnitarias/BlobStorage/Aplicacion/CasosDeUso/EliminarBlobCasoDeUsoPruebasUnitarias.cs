using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.CasosDeUso;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Dominio.Repositorios;

namespace SaludSa.Digitalizacion.Core.PruebasUnitarias.BlobStorage.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="EliminarBlobCasoDeUso"/>.
/// </summary>
public class EliminarBlobCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IBlobStorageRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly EliminarBlobCasoDeUso _casoDeUso;

    public EliminarBlobCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IBlobStorageRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new EliminarBlobCasoDeUso(_mockRepositorio.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EliminarBlobCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EliminarBlobCasoDeUso(_mockRepositorio.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConContenedorVacio_DeberiaRetornarFallo()
    {
        var dto = new EliminarBlobDto { Contenedor = "", NombreBlob = "doc.pdf" };

        var resultado = await _casoDeUso.EjecutarAsync(dto);

        Assert.False(resultado.EsExitoso);
        Assert.Contains("contenedor", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConNombreBlobVacio_DeberiaRetornarFallo()
    {
        var dto = new EliminarBlobDto { Contenedor = "cont", NombreBlob = "" };

        var resultado = await _casoDeUso.EjecutarAsync(dto);

        Assert.False(resultado.EsExitoso);
        Assert.Contains("blob", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoBlobNoExiste_DeberiaRetornarFallo()
    {
        var dto = new EliminarBlobDto { Contenedor = "cont", NombreBlob = "doc.pdf" };
        _mockRepositorio
            .Setup(r => r.ExisteAsync("cont", "doc.pdf", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var resultado = await _casoDeUso.EjecutarAsync(dto);

        Assert.False(resultado.EsExitoso);
        Assert.Contains("no existe", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoEliminacionFalla_DeberiaRetornarFallo()
    {
        var dto = new EliminarBlobDto { Contenedor = "cont", NombreBlob = "doc.pdf" };
        _mockRepositorio
            .Setup(r => r.ExisteAsync("cont", "doc.pdf", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockRepositorio
            .Setup(r => r.EliminarAsync("cont", "doc.pdf", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var resultado = await _casoDeUso.EjecutarAsync(dto);

        Assert.False(resultado.EsExitoso);
        Assert.Contains("No se pudo eliminar", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoEliminacionExitosa_DeberiaRetornarExito()
    {
        var dto = new EliminarBlobDto { Contenedor = "cont", NombreBlob = "doc.pdf" };
        _mockRepositorio
            .Setup(r => r.ExisteAsync("cont", "doc.pdf", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockRepositorio
            .Setup(r => r.EliminarAsync("cont", "doc.pdf", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var resultado = await _casoDeUso.EjecutarAsync(dto);

        Assert.True(resultado.EsExitoso);
        Assert.True(resultado.Valor);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRetornarFalloYRegistrarError()
    {
        var dto = new EliminarBlobDto { Contenedor = "cont", NombreBlob = "doc.pdf" };
        _mockRepositorio
            .Setup(r => r.ExisteAsync("cont", "doc.pdf", null, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var resultado = await _casoDeUso.EjecutarAsync(dto);

        Assert.False(resultado.EsExitoso);
        Assert.Contains("Error al eliminar", resultado.Error);
        _mockLogger.Verify(l => l.Error("Error al eliminar blob", It.IsAny<Exception>(), It.IsAny<Dictionary<string, string>>()), Times.Once);
    }
}
