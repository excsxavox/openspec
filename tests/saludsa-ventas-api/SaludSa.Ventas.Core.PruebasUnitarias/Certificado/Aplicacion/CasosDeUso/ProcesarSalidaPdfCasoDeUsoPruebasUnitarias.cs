using Moq;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Infraestructura.Servicios;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ProcesarSalidaPdfCasoDeUso.
/// </summary>
public class ProcesarSalidaPdfCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IServicioPdf> _mockServicioPdf;
    private readonly Mock<IServicioBlobStorage> _mockBlobStorage;
    private readonly Mock<IDocumentoRepositorio> _mockDocumentoRepositorio;
    private readonly ProcesarSalidaPdfCasoDeUso _casoDeUso;

    public ProcesarSalidaPdfCasoDeUsoPruebasUnitarias()
    {
        _mockServicioPdf = new Mock<IServicioPdf>();
        _mockBlobStorage = new Mock<IServicioBlobStorage>();
        _mockDocumentoRepositorio = new Mock<IDocumentoRepositorio>();
        _casoDeUso = new ProcesarSalidaPdfCasoDeUso(
            _mockServicioPdf.Object,
            _mockBlobStorage.Object,
            _mockDocumentoRepositorio.Object);
    }

    [Fact]
    public async Task EjecutarAsync_ConPlantillasValidas_DeberiaRetornarPdfBytes()
    {
        var pdfBytes = new byte[] { 0x25, 0x50, 0x44, 0x46 };
        var request = new GenerarCertificadoRequest(
            idEmpresa: null, idTipoCliente: 1, idPlan: 1, idTipoPago: 1, IdGrupoProducto: 1);
        var response = new GenerarCertificadoResponse(
            PlantillasHtml: new List<string> { "<html>Test</html>" },
            TotalPlantillas: 1,
            VariablesReemplazadas: 0,
            VariablesEncontradas: new List<string>());

        _mockServicioPdf
            .Setup(s => s.ConvertirHtmlAPdfAsync(It.IsAny<List<string>>(), It.IsAny<OpcionesPdf?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(pdfBytes);

        var resultado = await _casoDeUso.EjecutarAsync(request, response);

        Assert.NotNull(resultado);
        Assert.Equal(pdfBytes, resultado);
    }

    [Fact]
    public async Task EjecutarAsync_SinPlantillas_DeberiaLanzarInvalidOperationException()
    {
        var request = new GenerarCertificadoRequest(
            idEmpresa: null, idTipoCliente: 1, idPlan: 1, idTipoPago: 1, IdGrupoProducto: 1);
        var response = new GenerarCertificadoResponse(
            PlantillasHtml: new List<string>(),
            TotalPlantillas: 0,
            VariablesReemplazadas: 0,
            VariablesEncontradas: new List<string>());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(request, response));
    }
}
