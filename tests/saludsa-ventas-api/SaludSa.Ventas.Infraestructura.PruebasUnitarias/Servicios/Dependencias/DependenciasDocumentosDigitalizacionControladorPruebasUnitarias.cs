using Moq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Puertos;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios.Dependencias;

/// <summary>
/// Pruebas unitarias para <see cref="DependenciasDocumentosDigitalizacionControlador"/>.
/// </summary>
public class DependenciasDocumentosDigitalizacionControladorPruebasUnitarias
{
    private static (ConsultarDocumentosCasoDeUso, CrearDocumentoCasoDeUso, EliminarDocumentoCasoDeUso) CrearCasosDeUsoReales()
    {
        var mockDoc = new Mock<SaludSa.Ventas.Core.Certificado.Dominio.Repositorios.IDocumentoRepositorio>();
        var mockLogger = new Mock<SaludSa.Compartido.Logging.Abstractions.ILoggerPort>();
        var consultar = new ConsultarDocumentosCasoDeUso(mockDoc.Object, mockLogger.Object);
        var mockVenta = new Mock<SaludSa.Ventas.Core.Certificado.Dominio.Repositorios.IVentaRepositorio>();
        var mockCert = new Mock<SaludSa.Ventas.Core.Certificado.Dominio.Servicios.IActualizarNumeroCertificadoReportesServicio>();
        var mockBlob = new Mock<SaludSa.Ventas.Core.Certificado.Dominio.Servicios.IServicioBlobStorage>();
        var mockCat = new Mock<SaludSa.Ventas.Core.Certificado.Dominio.Servicios.IServicioCatalogos>();
        var mockNom = new Mock<SaludSa.Ventas.Core.Certificado.Dominio.Servicios.IObtenerNombreArchivoDigitalizacionServicio>();
        var crear = new CrearDocumentoCasoDeUso(
            mockDoc.Object,
            mockVenta.Object,
            mockCert.Object,
            mockBlob.Object,
            mockCat.Object,
            mockNom.Object,
            mockLogger.Object);
        var mockMsLogger = new Mock<Microsoft.Extensions.Logging.ILogger<EliminarDocumentoCasoDeUso>>();
        mockBlob
            .Setup(s => s.MoverCertificadoDeDestinoAEliminadosSiCorrespondeAsync(
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var eliminar = new EliminarDocumentoCasoDeUso(mockDoc.Object, mockBlob.Object, mockMsLogger.Object);
        return (consultar, crear, eliminar);
    }

    [Fact]
    public void Constructor_ConConsultarDocumentosNull_DeberiaLanzarArgumentNullException()
    {
        var (_, crear, eliminar) = CrearCasosDeUsoReales();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DependenciasDocumentosDigitalizacionControlador(
                null!,
                crear,
                eliminar,
                new Mock<IObtenerPdfDocumentoPorIdDocumentoCasoDeUso>().Object,
                new Mock<ICrearEstructuraCarpetasBlobDigitalizacionCasoDeUso>().Object));

        Assert.Equal("consultarDocumentosCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaExponerPropiedades()
    {
        var (consultar, crear, eliminar) = CrearCasosDeUsoReales();
        var mockPdf = new Mock<IObtenerPdfDocumentoPorIdDocumentoCasoDeUso>();
        var mockEstructura = new Mock<ICrearEstructuraCarpetasBlobDigitalizacionCasoDeUso>();

        var d = new DependenciasDocumentosDigitalizacionControlador(
            consultar,
            crear,
            eliminar,
            mockPdf.Object,
            mockEstructura.Object);

        Assert.Same(consultar, d.ConsultarDocumentosCasoDeUso);
        Assert.Same(crear, d.CrearDocumentoCasoDeUso);
        Assert.Same(eliminar, d.EliminarDocumentoCasoDeUso);
        Assert.Same(mockPdf.Object, d.ObtenerPdfDocumentoPorIdDocumentoCasoDeUso);
        Assert.Same(mockEstructura.Object, d.CrearEstructuraCarpetasBlobDigitalizacionCasoDeUso);
    }
}
