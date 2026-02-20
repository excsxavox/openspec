using Moq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Excepciones;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Documentos.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ObtenerPdfDocumentoPorIdVentasCasoDeUso.
/// </summary>
public class ObtenerPdfDocumentoPorIdVentasCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IDocumentoRepositorio> _mockDocumentoRepositorio;
    private readonly Mock<IServicioBlobStorage> _mockBlobStorage;
    private readonly ObtenerPdfDocumentoPorIdVentasCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias
    /// </summary>
    public ObtenerPdfDocumentoPorIdVentasCasoDeUsoPruebasUnitarias()
    {
        _mockDocumentoRepositorio = new Mock<IDocumentoRepositorio>();
        _mockBlobStorage = new Mock<IServicioBlobStorage>();
        _casoDeUso = new ObtenerPdfDocumentoPorIdVentasCasoDeUso(
            _mockDocumentoRepositorio.Object,
            _mockBlobStorage.Object);
    }

    [Fact]
    public void Constructor_ConDocumentoRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerPdfDocumentoPorIdVentasCasoDeUso(null!, _mockBlobStorage.Object));
        Assert.Equal("documentoRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConBlobStorageNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerPdfDocumentoPorIdVentasCasoDeUso(_mockDocumentoRepositorio.Object, null!));
        Assert.Equal("servicioBlobStorage", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConDocumentoConRepositorio_DeberiaRetornarPdf()
    {
        var idVenta = Guid.NewGuid();
        var pdfBytes = new byte[] { 0x25, 0x50, 0x44, 0x46 };

        var documento = new Documento
        {
            IdDocumentos = Guid.NewGuid(),
            IdVentas = idVenta,
            IdCatTipoDocumento = "CERTIFICADO",
            NombreArchivo = "certificado.pdf",
            Extension = ".pdf",
            Tamanio = 1024,
            IdCatEstadoDocumento = "GENERADO",
            Repositorio = "https://storage.ejemplo.com/certificado.pdf",
            FechaGeneracion = DateTime.UtcNow
        };
        documento.MarcarCreacion("test");

        _mockDocumentoRepositorio
            .Setup(r => r.ObtenerPorIdVentasAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Documento> { documento });

        _mockBlobStorage
            .Setup(s => s.DescargarCertificadoPdfAsync(documento.Repositorio, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pdfBytes);

        var resultado = await _casoDeUso.EjecutarAsync(idVenta);

        Assert.NotNull(resultado);
        Assert.Equal(pdfBytes, resultado.Contenido);
        Assert.Equal("certificado.pdf", resultado.NombreArchivo);
    }

    [Fact]
    public async Task EjecutarAsync_SinDocumentos_DeberiaLanzarDocumentoNoEncontradoException()
    {
        var idVenta = Guid.NewGuid();

        _mockDocumentoRepositorio
            .Setup(r => r.ObtenerPorIdVentasAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Documento>());

        await Assert.ThrowsAsync<DocumentoNoEncontradoException>(
            () => _casoDeUso.EjecutarAsync(idVenta));
    }

    [Fact]
    public async Task EjecutarAsync_ConDocumentosSinRepositorio_DeberiaLanzarDocumentoNoEncontradoException()
    {
        var idVenta = Guid.NewGuid();

        var documento = new Documento
        {
            IdDocumentos = Guid.NewGuid(),
            IdVentas = idVenta,
            IdCatTipoDocumento = "CERTIFICADO",
            NombreArchivo = "test.pdf",
            Extension = ".pdf",
            Tamanio = 1024,
            IdCatEstadoDocumento = "GENERADO",
            Repositorio = ""
        };
        documento.MarcarCreacion("test");

        _mockDocumentoRepositorio
            .Setup(r => r.ObtenerPorIdVentasAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Documento> { documento });

        await Assert.ThrowsAsync<DocumentoNoEncontradoException>(
            () => _casoDeUso.EjecutarAsync(idVenta));
    }

    [Fact]
    public async Task EjecutarAsync_ConPdfVacio_DeberiaLanzarPdfNoDisponibleException()
    {
        var idVenta = Guid.NewGuid();

        var documento = new Documento
        {
            IdDocumentos = Guid.NewGuid(),
            IdVentas = idVenta,
            IdCatTipoDocumento = "CERTIFICADO",
            NombreArchivo = "certificado.pdf",
            Extension = ".pdf",
            Tamanio = 1024,
            IdCatEstadoDocumento = "GENERADO",
            Repositorio = "https://storage.ejemplo.com/certificado.pdf",
            FechaGeneracion = DateTime.UtcNow
        };
        documento.MarcarCreacion("test");

        _mockDocumentoRepositorio
            .Setup(r => r.ObtenerPorIdVentasAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Documento> { documento });

        _mockBlobStorage
            .Setup(s => s.DescargarCertificadoPdfAsync(documento.Repositorio, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<byte>());

        await Assert.ThrowsAsync<PdfNoDisponibleException>(
            () => _casoDeUso.EjecutarAsync(idVenta));
    }

    [Fact]
    public async Task EjecutarAsync_ConNombreArchivoVacio_DeberiaUsarNombrePorDefecto()
    {
        var idVenta = Guid.NewGuid();
        var pdfBytes = new byte[] { 0x25, 0x50, 0x44, 0x46 };

        var documento = new Documento
        {
            IdDocumentos = Guid.NewGuid(),
            IdVentas = idVenta,
            IdCatTipoDocumento = "CERTIFICADO",
            NombreArchivo = "",
            Extension = ".pdf",
            Tamanio = 1024,
            IdCatEstadoDocumento = "GENERADO",
            Repositorio = "https://storage.ejemplo.com/certificado.pdf",
            FechaGeneracion = DateTime.UtcNow
        };
        documento.MarcarCreacion("test");

        _mockDocumentoRepositorio
            .Setup(r => r.ObtenerPorIdVentasAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Documento> { documento });

        _mockBlobStorage
            .Setup(s => s.DescargarCertificadoPdfAsync(documento.Repositorio, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pdfBytes);

        var resultado = await _casoDeUso.EjecutarAsync(idVenta);

        Assert.Equal("documento.pdf", resultado.NombreArchivo);
    }

    [Fact]
    public async Task EjecutarAsync_ConDocumentoInactivo_DeberiaLanzarDocumentoNoEncontradoException()
    {
        var idVenta = Guid.NewGuid();

        var documento = new Documento
        {
            IdDocumentos = Guid.NewGuid(),
            IdVentas = idVenta,
            IdCatTipoDocumento = "CERTIFICADO",
            NombreArchivo = "certificado.pdf",
            Extension = ".pdf",
            Tamanio = 1024,
            IdCatEstadoDocumento = "GENERADO",
            Repositorio = "https://storage.ejemplo.com/certificado.pdf",
            FechaGeneracion = DateTime.UtcNow
        };
        documento.MarcarCreacion("test");
        documento.MarcarEliminacion("test");

        _mockDocumentoRepositorio
            .Setup(r => r.ObtenerPorIdVentasAsync(idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Documento> { documento });

        await Assert.ThrowsAsync<DocumentoNoEncontradoException>(
            () => _casoDeUso.EjecutarAsync(idVenta));
    }
}
