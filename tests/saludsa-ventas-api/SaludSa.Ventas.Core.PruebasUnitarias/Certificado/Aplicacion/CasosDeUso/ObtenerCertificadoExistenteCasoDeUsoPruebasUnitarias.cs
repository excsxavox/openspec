using Moq;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ObtenerCertificadoExistenteCasoDeUso.
/// </summary>
public class ObtenerCertificadoExistenteCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IServicioBlobStorage> _mockBlobStorage;
    private readonly Mock<IDocumentoRepositorio> _mockDocumentoRepositorio;
    private readonly ObtenerCertificadoExistenteCasoDeUso _casoDeUso;

    public ObtenerCertificadoExistenteCasoDeUsoPruebasUnitarias()
    {
        _mockBlobStorage = new Mock<IServicioBlobStorage>();
        _mockDocumentoRepositorio = new Mock<IDocumentoRepositorio>();
        _casoDeUso = new ObtenerCertificadoExistenteCasoDeUso(
            _mockBlobStorage.Object,
            _mockDocumentoRepositorio.Object);
    }

    [Fact]
    public async Task ObtenerAsync_ConDocumentoExistente_DeberiaRetornarBytesDelPdf()
    {
        var idVentas = Guid.NewGuid();
        var numeroCertificado = "CERT-001";
        var pdfBytes = new byte[] { 0x25, 0x50, 0x44, 0x46 };
        var documento = new Documento
        {
            IdDocumentos = Guid.NewGuid(),
            IdVentas = idVentas,
            NumeroCertificado = numeroCertificado,
            Repositorio = "ruta/cert.pdf"
        };
        documento.MarcarCreacion("test");

        _mockDocumentoRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarDocumentosFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Documento> { documento });
        _mockBlobStorage
            .Setup(s => s.DescargarCertificadoPdfAsync("ruta/cert.pdf", It.IsAny<CancellationToken>()))
            .ReturnsAsync(pdfBytes);

        var resultado = await _casoDeUso.ObtenerAsync(idVentas, numeroCertificado);

        Assert.NotNull(resultado);
        Assert.Equal(pdfBytes, resultado);
    }

    [Fact]
    public async Task ObtenerAsync_SinDocumento_DeberiaRetornarNull()
    {
        var idVentas = Guid.NewGuid();

        _mockDocumentoRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarDocumentosFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Documento>());

        var resultado = await _casoDeUso.ObtenerAsync(idVentas, "CERT-999");

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerAsync_SinIdVentas_DeberiaUsarObtenerPorNumeroCertificado()
    {
        var numeroCertificado = "CERT-001";

        _mockDocumentoRepositorio
            .Setup(r => r.ObtenerPorNumeroCertificadoConTrackingAsync(numeroCertificado, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Documento?)null);

        var resultado = await _casoDeUso.ObtenerAsync(null, numeroCertificado);

        Assert.Null(resultado);
        _mockDocumentoRepositorio.Verify(
            r => r.ObtenerPorNumeroCertificadoConTrackingAsync(numeroCertificado, It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
