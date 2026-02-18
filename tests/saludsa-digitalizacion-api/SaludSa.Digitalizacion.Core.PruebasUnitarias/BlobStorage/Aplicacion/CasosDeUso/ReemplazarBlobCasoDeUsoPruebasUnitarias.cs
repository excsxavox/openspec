using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.CasosDeUso;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Dominio.Repositorios;

namespace SaludSa.Digitalizacion.Core.PruebasUnitarias.BlobStorage.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ReemplazarBlobCasoDeUso"/>.
/// </summary>
public class ReemplazarBlobCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IBlobStorageRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ReemplazarBlobCasoDeUso _casoDeUso;

    public ReemplazarBlobCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IBlobStorageRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ReemplazarBlobCasoDeUso(_mockRepositorio.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReemplazarBlobCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReemplazarBlobCasoDeUso(_mockRepositorio.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConDtoInvalido_DeberiaRetornarFallo()
    {
        var dto = new ReemplazarBlobDto
        {
            Contenedor = "",
            NombreBlob = "doc.pdf",
            Contenido = [1, 2, 3]
        };

        var resultado = await _casoDeUso.EjecutarAsync(dto);

        Assert.False(resultado.EsExitoso);
        _mockRepositorio.Verify(r => r.ExisteAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoBlobNoExiste_DeberiaRetornarFallo()
    {
        var dto = new ReemplazarBlobDto
        {
            Contenedor = "cont",
            NombreBlob = "doc.pdf",
            Contenido = [1, 2, 3]
        };
        _mockRepositorio
            .Setup(r => r.ExisteAsync("cont", "doc.pdf", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var resultado = await _casoDeUso.EjecutarAsync(dto);

        Assert.False(resultado.EsExitoso);
        Assert.Contains("no existe", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoInformacionEsNull_DeberiaRetornarFallo()
    {
        var dto = new ReemplazarBlobDto
        {
            Contenedor = "cont",
            NombreBlob = "doc.pdf",
            Contenido = [1, 2, 3]
        };
        _mockRepositorio
            .Setup(r => r.ExisteAsync("cont", "doc.pdf", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockRepositorio
            .Setup(r => r.ReemplazarAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<string?>(), It.IsAny<Dictionary<string, string>?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("https://uri.com");
        _mockRepositorio
            .Setup(r => r.ObtenerInformacionAsync("cont", "doc.pdf", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((BlobInfo?)null);

        var resultado = await _casoDeUso.EjecutarAsync(dto);

        Assert.False(resultado.EsExitoso);
        Assert.Contains("No se pudo obtener la información", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoReemplazoExitoso_DeberiaRetornarExito()
    {
        var dto = new ReemplazarBlobDto
        {
            Contenedor = "cont",
            NombreBlob = "doc.pdf",
            Contenido = [1, 2, 3, 4, 5]
        };
        var informacion = new BlobInfo
        {
            Uri = "https://storage.blob/core.windows.net/cont/doc.pdf",
            TipoContenido = "application/pdf",
            Tamanio = 5,
            FechaModificacion = DateTimeOffset.UtcNow,
            Metadatos = new Dictionary<string, string>()
        };
        _mockRepositorio
            .Setup(r => r.ExisteAsync("cont", "doc.pdf", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockRepositorio
            .Setup(r => r.ReemplazarAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<string?>(), It.IsAny<Dictionary<string, string>?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("https://uri.com");
        _mockRepositorio
            .Setup(r => r.ObtenerInformacionAsync("cont", "doc.pdf", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(informacion);

        var resultado = await _casoDeUso.EjecutarAsync(dto);

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Equal("cont", resultado.Valor.Contenedor);
        Assert.Equal("doc.pdf", resultado.Valor.NombreBlob);
        Assert.Equal("https://uri.com", resultado.Valor.Uri);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRetornarFalloYRegistrarError()
    {
        var dto = new ReemplazarBlobDto
        {
            Contenedor = "cont",
            NombreBlob = "doc.pdf",
            Contenido = [1, 2, 3]
        };
        _mockRepositorio
            .Setup(r => r.ExisteAsync("cont", "doc.pdf", null, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var resultado = await _casoDeUso.EjecutarAsync(dto);

        Assert.False(resultado.EsExitoso);
        Assert.Contains("Error al reemplazar", resultado.Error);
        _mockLogger.Verify(l => l.Error("Error al reemplazar blob", It.IsAny<Exception>(), It.IsAny<Dictionary<string, string>>()), Times.Once);
    }
}
