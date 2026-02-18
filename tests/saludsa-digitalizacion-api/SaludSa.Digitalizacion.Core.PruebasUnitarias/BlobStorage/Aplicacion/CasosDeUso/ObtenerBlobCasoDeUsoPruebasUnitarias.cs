using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.CasosDeUso;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Dominio.Repositorios;

namespace SaludSa.Digitalizacion.Core.PruebasUnitarias.BlobStorage.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerBlobCasoDeUso"/>.
/// </summary>
public class ObtenerBlobCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IBlobStorageRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ObtenerBlobCasoDeUso _casoDeUso;

    public ObtenerBlobCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IBlobStorageRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ObtenerBlobCasoDeUso(_mockRepositorio.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerBlobCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerBlobCasoDeUso(_mockRepositorio.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Theory]
    [InlineData("", "blob")]
    [InlineData("   ", "blob")]
    [InlineData("cont", "")]
    [InlineData("cont", "   ")]
    public async Task EjecutarAsync_ConParametrosInvalidos_DeberiaRetornarFallo(string contenedor, string nombreBlob)
    {
        var resultado = await _casoDeUso.EjecutarAsync(contenedor, nombreBlob);

        Assert.False(resultado.EsExitoso);
        _mockRepositorio.Verify(r => r.ExisteAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoBlobNoExiste_DeberiaRetornarFallo()
    {
        _mockRepositorio
            .Setup(r => r.ExisteAsync("cont", "doc.pdf", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var resultado = await _casoDeUso.EjecutarAsync("cont", "doc.pdf");

        Assert.False(resultado.EsExitoso);
        Assert.Contains("no existe", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoContenidoONull_DeberiaRetornarFallo()
    {
        _mockRepositorio
            .Setup(r => r.ExisteAsync("cont", "doc.pdf", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockRepositorio
            .Setup(r => r.ObtenerContenidoAsync("cont", "doc.pdf", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((byte[]?)null);

        var resultado = await _casoDeUso.EjecutarAsync("cont", "doc.pdf");

        Assert.False(resultado.EsExitoso);
        Assert.Contains("No se pudo obtener", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoInformacionEsNull_DeberiaRetornarFallo()
    {
        _mockRepositorio
            .Setup(r => r.ExisteAsync("cont", "doc.pdf", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockRepositorio
            .Setup(r => r.ObtenerContenidoAsync("cont", "doc.pdf", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync([1, 2, 3]);
        _mockRepositorio
            .Setup(r => r.ObtenerInformacionAsync("cont", "doc.pdf", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((BlobInfo?)null);

        var resultado = await _casoDeUso.EjecutarAsync("cont", "doc.pdf");

        Assert.False(resultado.EsExitoso);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoExiste_DeberiaRetornarExito()
    {
        var informacion = new BlobInfo
        {
            Uri = "https://storage.blob/core.windows.net/cont/doc.pdf",
            TipoContenido = "application/pdf",
            Tamanio = 100,
            FechaModificacion = DateTimeOffset.UtcNow,
            Metadatos = new Dictionary<string, string>()
        };
        _mockRepositorio
            .Setup(r => r.ExisteAsync("cont", "doc.pdf", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockRepositorio
            .Setup(r => r.ObtenerContenidoAsync("cont", "doc.pdf", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync([1, 2, 3]);
        _mockRepositorio
            .Setup(r => r.ObtenerInformacionAsync("cont", "doc.pdf", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(informacion);

        var resultado = await _casoDeUso.EjecutarAsync("cont", "doc.pdf");

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Equal("cont", resultado.Valor.Contenedor);
        Assert.Equal("doc.pdf", resultado.Valor.NombreBlob);
        Assert.Equal([1, 2, 3], resultado.Valor.Contenido);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRetornarFalloYRegistrarError()
    {
        _mockRepositorio
            .Setup(r => r.ExisteAsync("cont", "doc.pdf", null, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var resultado = await _casoDeUso.EjecutarAsync("cont", "doc.pdf");

        Assert.False(resultado.EsExitoso);
        Assert.Contains("Error al obtener", resultado.Error);
        _mockLogger.Verify(l => l.Error("Error al obtener blob", It.IsAny<Exception>(), It.IsAny<Dictionary<string, string>>()), Times.Once);
    }
}
