using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Documentos.CasosDeUso;

/// <summary>
/// Pruebas unitarias para EliminarDocumentoCasoDeUso.
/// </summary>
public class EliminarDocumentoCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IDocumentoRepositorio> _mockRepositorio;
    private readonly Mock<IServicioBlobStorage> _mockBlobStorage;
    private readonly Mock<ILogger<EliminarDocumentoCasoDeUso>> _mockLogger;
    private readonly EliminarDocumentoCasoDeUso _casoDeUso;

    public EliminarDocumentoCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IDocumentoRepositorio>();
        _mockBlobStorage = new Mock<IServicioBlobStorage>();
        _mockLogger = new Mock<ILogger<EliminarDocumentoCasoDeUso>>();
        _mockBlobStorage
            .Setup(s => s.MoverCertificadoDeDestinoAEliminadosSiCorrespondeAsync(
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _casoDeUso = new EliminarDocumentoCasoDeUso(
            _mockRepositorio.Object,
            _mockBlobStorage.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EliminarDocumentoCasoDeUso(null!, _mockBlobStorage.Object, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioBlobStorageNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EliminarDocumentoCasoDeUso(_mockRepositorio.Object, null!, _mockLogger.Object));
        Assert.Equal("servicioBlobStorage", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EliminarDocumentoCasoDeUso(_mockRepositorio.Object, _mockBlobStorage.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarResultadoExitoso()
    {
        var idDocumento = Guid.NewGuid();
        var documento = new Documento
        {
            IdDocumentos = idDocumento
        };
        documento.MarcarCreacion("test");

        var request = new EliminarDocumentoRequest(IdDocumentos: idDocumento);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idDocumento, It.IsAny<CancellationToken>()))
            .ReturnsAsync(documento);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdConTrackingAsync(idDocumento, It.IsAny<CancellationToken>()))
            .ReturnsAsync(documento);

        _mockRepositorio
            .Setup(r => r.ActualizarAsync(It.IsAny<Documento>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(documento);

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsExitoso);
        Assert.Equal(idDocumento, resultado.Valor!.IdDocumentos);
        _mockBlobStorage.Verify(
            s => s.MoverCertificadoDeDestinoAEliminadosSiCorrespondeAsync(
                documento.Repositorio,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoMoverBlobFalla_NoDeberiaLlamarActualizarAsync()
    {
        var idDocumento = Guid.NewGuid();
        var documento = new Documento
        {
            IdDocumentos = idDocumento,
            Repositorio = "https://x.blob.core.windows.net/certificados/a/b.pdf"
        };
        documento.MarcarCreacion("test");

        var request = new EliminarDocumentoRequest(IdDocumentos: idDocumento);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idDocumento, It.IsAny<CancellationToken>()))
            .ReturnsAsync(documento);

        _mockBlobStorage
            .Setup(s => s.MoverCertificadoDeDestinoAEliminadosSiCorrespondeAsync(
                documento.Repositorio,
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de almacenamiento"));

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("archivar el archivo", resultado.Error);
        _mockRepositorio.Verify(
            r => r.ActualizarAsync(It.IsAny<Documento>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_ConDocumentoInexistente_DeberiaRetornarFallo()
    {
        var idDocumento = Guid.NewGuid();
        var request = new EliminarDocumentoRequest(IdDocumentos: idDocumento);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idDocumento, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Documento?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("No se encontró", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConDocumentoYaInactivo_DeberiaRetornarFallo()
    {
        var idDocumento = Guid.NewGuid();
        var documento = new Documento
        {
            IdDocumentos = idDocumento
        };
        documento.MarcarCreacion("test");
        documento.MarcarEliminacion("test");

        var request = new EliminarDocumentoRequest(IdDocumentos: idDocumento);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idDocumento, It.IsAny<CancellationToken>()))
            .ReturnsAsync(documento);

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("ya está inactivo", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRetornarFallo()
    {
        var idDocumento = Guid.NewGuid();
        var request = new EliminarDocumentoRequest(IdDocumentos: idDocumento);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idDocumento, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Error de BD"));

        var resultado = await _casoDeUso.EjecutarAsync(request, "usuario-test");

        Assert.True(resultado.EsFallido);
        Assert.Contains("Error al eliminar documento", resultado.Error);
    }
}
