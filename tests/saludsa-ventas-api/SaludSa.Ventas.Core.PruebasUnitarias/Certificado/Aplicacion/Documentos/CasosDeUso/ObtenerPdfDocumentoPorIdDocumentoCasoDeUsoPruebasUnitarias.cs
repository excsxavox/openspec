using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Excepciones;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Documentos.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerPdfDocumentoPorIdDocumentoCasoDeUso"/>.
/// </summary>
public class ObtenerPdfDocumentoPorIdDocumentoCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IDocumentoRepositorio> _mockDocumentoRepositorio = new();
    private readonly Mock<IServicioBlobStorage> _mockBlob = new();
    private readonly Mock<ILoggerPort> _mockLogger = new();

    private ObtenerPdfDocumentoPorIdDocumentoCasoDeUso CrearCasoDeUso() =>
        new(_mockDocumentoRepositorio.Object, _mockBlob.Object, _mockLogger.Object);

    /// <summary>
    /// El constructor valida dependencias nulas.
    /// </summary>
    [Fact]
    public void Constructor_ConDocumentoRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerPdfDocumentoPorIdDocumentoCasoDeUso(null!, _mockBlob.Object, _mockLogger.Object));
        Assert.Equal("documentoRepositorio", ex.ParamName);
    }

    /// <summary>
    /// El constructor valida servicio de blob nulo.
    /// </summary>
    [Fact]
    public void Constructor_ConServicioBlobStorageNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerPdfDocumentoPorIdDocumentoCasoDeUso(_mockDocumentoRepositorio.Object, null!, _mockLogger.Object));
        Assert.Equal("servicioBlobStorage", ex.ParamName);
    }

    /// <summary>
    /// El constructor valida logger nulo.
    /// </summary>
    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerPdfDocumentoPorIdDocumentoCasoDeUso(_mockDocumentoRepositorio.Object, _mockBlob.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    /// <summary>
    /// Flujo exitoso: documento con repositorio, bytes PDF y nombre de archivo definido.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConPdfValido_DeberiaRetornarContenidoYNombre()
    {
        var id = Guid.NewGuid();
        var doc = new Documento
        {
            IdDocumentos = id,
            Repositorio = "contenedor/ruta/doc.pdf",
            NombreArchivo = "mi-cert.pdf"
        };
        var bytes = new byte[] { 1, 2, 3 };
        _mockDocumentoRepositorio
            .Setup(r => r.ObtenerPorIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(doc);
        _mockBlob
            .Setup(b => b.DescargarCertificadoPdfAsync(doc.Repositorio!, It.IsAny<CancellationToken>()))
            .ReturnsAsync(bytes);

        var resultado = await CrearCasoDeUso().EjecutarAsync(id);

        Assert.Equal(bytes, resultado.Contenido);
        Assert.Equal("mi-cert.pdf", resultado.NombreArchivo);
    }

    /// <summary>
    /// Sin nombre de archivo en el documento se usa el nombre por defecto.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinNombreArchivo_DeberiaUsarDocumentoPdfPorDefecto()
    {
        var id = Guid.NewGuid();
        var doc = new Documento
        {
            IdDocumentos = id,
            Repositorio = "x/y",
            NombreArchivo = "   "
        };
        _mockDocumentoRepositorio
            .Setup(r => r.ObtenerPorIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(doc);
        _mockBlob
            .Setup(b => b.DescargarCertificadoPdfAsync("x/y", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new byte[] { 9 });

        var resultado = await CrearCasoDeUso().EjecutarAsync(id);

        Assert.Equal("documento.pdf", resultado.NombreArchivo);
    }

    /// <summary>
    /// Documento inexistente: el bloque catch transforma la excepción en <see cref="PdfNoDisponibleException"/>.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConDocumentoNull_DeberiaLanzarPdfNoDisponibleException()
    {
        var id = Guid.NewGuid();
        _mockDocumentoRepositorio
            .Setup(r => r.ObtenerPorIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Documento?)null);

        await Assert.ThrowsAsync<PdfNoDisponibleException>(() => CrearCasoDeUso().EjecutarAsync(id));
        _mockLogger.Verify(
            l => l.Error(It.IsAny<string>(), It.IsAny<Exception>()),
            Times.Once);
    }

    /// <summary>
    /// Repositorio vacío en el documento provoca <see cref="PdfNoDisponibleException"/> tras el catch global.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConRepositorioVacio_DeberiaLanzarPdfNoDisponibleException()
    {
        var id = Guid.NewGuid();
        var doc = new Documento { IdDocumentos = id, Repositorio = " ", NombreArchivo = "a.pdf" };
        _mockDocumentoRepositorio
            .Setup(r => r.ObtenerPorIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(doc);

        await Assert.ThrowsAsync<PdfNoDisponibleException>(() => CrearCasoDeUso().EjecutarAsync(id));
    }

    /// <summary>
    /// Blob sin bytes dispara <see cref="PdfNoDisponibleException"/> dentro del try y queda unificada por el catch.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConBlobVacio_DeberiaLanzarPdfNoDisponibleException()
    {
        var id = Guid.NewGuid();
        var doc = new Documento { IdDocumentos = id, Repositorio = "ruta", NombreArchivo = "a.pdf" };
        _mockDocumentoRepositorio
            .Setup(r => r.ObtenerPorIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(doc);
        _mockBlob
            .Setup(b => b.DescargarCertificadoPdfAsync("ruta", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<byte>());

        await Assert.ThrowsAsync<PdfNoDisponibleException>(() => CrearCasoDeUso().EjecutarAsync(id));
    }
}
