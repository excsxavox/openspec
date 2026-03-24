using Moq;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Infraestructura.Servicios;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ProcesarSalidaPdfCasoDeUso.
/// </summary>
public class ProcesarSalidaPdfCasoDeUsoPruebasUnitarias
{
    private const string IdCatTipoDocumentoCertificado = "c9e8b847-7730-4937-8287-879dbca74db8";

    private readonly Mock<IServicioPdf> _mockServicioPdf;
    private readonly Mock<IServicioBlobStorage> _mockBlobStorage;
    private readonly Mock<IDocumentoRepositorio> _mockDocumentoRepositorio;
    private readonly ProcesarSalidaPdfCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias
    /// </summary>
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

    /// <summary>
    /// Verifica que retorna bytes PDF cuando las plantillas son validas
    /// </summary>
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

    /// <summary>
    /// Verifica que lanza excepcion cuando la lista de plantillas esta vacia
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConPlantillasVacias_DeberiaLanzarInvalidOperationException()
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

    /// <summary>
    /// Verifica que lanza excepcion cuando PlantillasHtml es null
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConPlantillasNull_DeberiaLanzarInvalidOperationException()
    {
        var request = new GenerarCertificadoRequest(
            idEmpresa: null, idTipoCliente: 1, idPlan: 1, idTipoPago: 1, IdGrupoProducto: 1);
        var response = new GenerarCertificadoResponse(
            PlantillasHtml: null!,
            TotalPlantillas: 0,
            VariablesReemplazadas: 0,
            VariablesEncontradas: new List<string>());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(request, response));
    }

    /// <summary>
    /// Verifica que retorna PDF y llama a PersistirCertificado cuando hay NumeroCertificado
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarPdfBytesYLlamarPersistirCertificado()
    {
        var pdfBytes = new byte[] { 0x25, 0x50, 0x44, 0x46 };
        var idVentas = Guid.NewGuid();
        var idUsuario = Guid.NewGuid();
        var numeroCertificado = "CERT-001";

        var request = new GenerarCertificadoRequest(
            idEmpresa: null, idTipoCliente: 1, idPlan: 1, idTipoPago: 1, IdGrupoProducto: 1,
            NumeroCertificado: numeroCertificado,
            IdVentas: idVentas,
            IdGeneradoPorUsuario: idUsuario);
        var response = new GenerarCertificadoResponse(
            PlantillasHtml: new List<string> { "<html>Certificado</html>" },
            TotalPlantillas: 1,
            VariablesReemplazadas: 0,
            VariablesEncontradas: new List<string>());

        _mockServicioPdf
            .Setup(s => s.ConvertirHtmlAPdfAsync(It.IsAny<List<string>>(), It.IsAny<OpcionesPdf?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(pdfBytes);

        _mockDocumentoRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarDocumentosFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Documento>());

        _mockDocumentoRepositorio
            .Setup(r => r.CrearAsync(It.IsAny<Documento>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Documento d, CancellationToken _) => d);

        _mockBlobStorage
            .Setup(s => s.SubirCertificadoPdfAsync(It.IsAny<byte[]>(), numeroCertificado, It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("https://blob.storage/cert.pdf");

        _mockDocumentoRepositorio
            .Setup(r => r.ObtenerPorIdConTrackingAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Documento?)null);

        var resultado = await _casoDeUso.EjecutarAsync(request, response);

        Assert.NotNull(resultado);
        Assert.Equal(pdfBytes, resultado);
        _mockBlobStorage.Verify(
            s => s.SubirCertificadoPdfAsync(pdfBytes, numeroCertificado, idVentas, It.IsAny<CancellationToken>()),
            Times.Once);
        _mockDocumentoRepositorio.Verify(
            r => r.CrearAsync(It.IsAny<Documento>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    /// <summary>
    /// Verifica que no crea documento cuando NumeroCertificado esta vacio
    /// </summary>
    [Fact]
    public async Task PersistirCertificado_ConNumeroCertificadoVacio_NoDeberiaCrearDocumento()
    {
        var pdfBytes = new byte[] { 0x25, 0x50, 0x44, 0x46 };
        var request = new GenerarCertificadoRequest(
            idEmpresa: null, idTipoCliente: 1, idPlan: 1, idTipoPago: 1, IdGrupoProducto: 1,
            NumeroCertificado: null,
            IdVentas: Guid.NewGuid(),
            IdGeneradoPorUsuario: Guid.NewGuid());
        var response = new GenerarCertificadoResponse(
            PlantillasHtml: new List<string> { "<html>Test</html>" },
            TotalPlantillas: 1,
            VariablesReemplazadas: 0,
            VariablesEncontradas: new List<string>());

        _mockServicioPdf
            .Setup(s => s.ConvertirHtmlAPdfAsync(It.IsAny<List<string>>(), It.IsAny<OpcionesPdf?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(pdfBytes);

        await _casoDeUso.EjecutarAsync(request, response);

        _mockDocumentoRepositorio.Verify(
            r => r.CrearAsync(It.IsAny<Documento>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _mockBlobStorage.Verify(
            s => s.SubirCertificadoPdfAsync(It.IsAny<byte[]>(), It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    /// <summary>
    /// Verifica que crea documento cuando IdVentas y IdGeneradoPorUsuario son validos y no existe documento previo
    /// </summary>
    [Fact]
    public async Task PersistirCertificado_ConIdVentasYUsuarioValidos_DeberiaCrearDocumentoSiNoExiste()
    {
        var pdfBytes = new byte[] { 0x25, 0x50, 0x44, 0x46 };
        var idVentas = Guid.NewGuid();
        var idUsuario = Guid.NewGuid();
        var numeroCertificado = "CERT-002";

        var request = new GenerarCertificadoRequest(
            idEmpresa: null, idTipoCliente: 1, idPlan: 1, idTipoPago: 1, IdGrupoProducto: 1,
            NumeroCertificado: numeroCertificado,
            IdVentas: idVentas,
            IdGeneradoPorUsuario: idUsuario,
            IdContratoAffinity: 42);
        var response = new GenerarCertificadoResponse(
            PlantillasHtml: new List<string> { "<html>Test</html>" },
            TotalPlantillas: 1,
            VariablesReemplazadas: 0,
            VariablesEncontradas: new List<string>());

        _mockServicioPdf
            .Setup(s => s.ConvertirHtmlAPdfAsync(It.IsAny<List<string>>(), It.IsAny<OpcionesPdf?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(pdfBytes);

        _mockDocumentoRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarDocumentosFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Documento>());

        _mockDocumentoRepositorio
            .Setup(r => r.CrearAsync(It.IsAny<Documento>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Documento d, CancellationToken _) => d);

        _mockBlobStorage
            .Setup(s => s.SubirCertificadoPdfAsync(pdfBytes, numeroCertificado, It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("https://blob.storage/cert.pdf");

        await _casoDeUso.EjecutarAsync(request, response);

        _mockDocumentoRepositorio.Verify(
            r => r.CrearAsync(
                It.Is<Documento>(d =>
                    d.IdVentas == idVentas &&
                    d.NumeroCertificado == numeroCertificado &&
                    d.IdGeneradoPorUsuario == idUsuario &&
                    d.IdContratoAffinity == 42),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    /// <summary>
    /// Verifica que no crea un nuevo documento cuando ya existe uno
    /// </summary>
    [Fact]
    public async Task PersistirCertificado_ConDocumentoExistente_NoDeberiaCrearNuevoDocumento()
    {
        var pdfBytes = new byte[] { 0x25, 0x50, 0x44, 0x46 };
        var idVentas = Guid.NewGuid();
        var idUsuario = Guid.NewGuid();
        var numeroCertificado = "CERT-003";
        var idDocExistente = Guid.NewGuid();

        var documentoExistente = new Documento
        {
            IdDocumentos = idDocExistente,
            IdVentas = idVentas,
            IdCatTipoDocumento = IdCatTipoDocumentoCertificado,
            NumeroCertificado = numeroCertificado,
            NombreArchivo = "CERT-003.pdf",
            Extension = "pdf"
        };
        documentoExistente.MarcarCreacion("SISTEMA");

        var request = new GenerarCertificadoRequest(
            idEmpresa: null, idTipoCliente: 1, idPlan: 1, idTipoPago: 1, IdGrupoProducto: 1,
            NumeroCertificado: numeroCertificado,
            IdVentas: idVentas,
            IdGeneradoPorUsuario: idUsuario);
        var response = new GenerarCertificadoResponse(
            PlantillasHtml: new List<string> { "<html>Test</html>" },
            TotalPlantillas: 1,
            VariablesReemplazadas: 0,
            VariablesEncontradas: new List<string>());

        _mockServicioPdf
            .Setup(s => s.ConvertirHtmlAPdfAsync(It.IsAny<List<string>>(), It.IsAny<OpcionesPdf?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(pdfBytes);

        _mockDocumentoRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarDocumentosFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Documento> { documentoExistente });

        _mockDocumentoRepositorio
            .Setup(r => r.ObtenerPorIdConTrackingAsync(idDocExistente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(documentoExistente);

        _mockBlobStorage
            .Setup(s => s.SubirCertificadoPdfAsync(pdfBytes, numeroCertificado, It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("https://blob.storage/cert.pdf");

        _mockDocumentoRepositorio
            .Setup(r => r.ActualizarAsync(It.IsAny<Documento>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Documento d, CancellationToken _) => d);

        await _casoDeUso.EjecutarAsync(request, response);

        _mockDocumentoRepositorio.Verify(
            r => r.CrearAsync(It.IsAny<Documento>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    /// <summary>
    /// Verifica que actualiza el documento existente con la URL del blob storage
    /// </summary>
    [Fact]
    public async Task GuardarEnBlob_ConDocumentoExistente_DeberiaActualizarConUrl()
    {
        var pdfBytes = new byte[] { 0x25, 0x50, 0x44, 0x46 };
        var idVentas = Guid.NewGuid();
        var numeroCertificado = "CERT-004";
        var urlBlob = "https://blob.storage/CERT-004.pdf";
        var idDocExistente = Guid.NewGuid();

        var documentoExistente = new Documento
        {
            IdDocumentos = idDocExistente,
            IdVentas = idVentas,
            IdCatTipoDocumento = IdCatTipoDocumentoCertificado,
            NumeroCertificado = numeroCertificado,
            NombreArchivo = "CERT-004.pdf",
            Extension = "pdf"
        };
        documentoExistente.MarcarCreacion("SISTEMA");

        var request = new GenerarCertificadoRequest(
            idEmpresa: null, idTipoCliente: 1, idPlan: 1, idTipoPago: 1, IdGrupoProducto: 1,
            NumeroCertificado: numeroCertificado,
            IdVentas: idVentas);
        var response = new GenerarCertificadoResponse(
            PlantillasHtml: new List<string> { "<html>Test</html>" },
            TotalPlantillas: 1,
            VariablesReemplazadas: 0,
            VariablesEncontradas: new List<string>());

        _mockServicioPdf
            .Setup(s => s.ConvertirHtmlAPdfAsync(It.IsAny<List<string>>(), It.IsAny<OpcionesPdf?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(pdfBytes);

        _mockDocumentoRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarDocumentosFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Documento> { documentoExistente });

        _mockDocumentoRepositorio
            .Setup(r => r.ObtenerPorIdConTrackingAsync(idDocExistente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(documentoExistente);

        _mockBlobStorage
            .Setup(s => s.SubirCertificadoPdfAsync(pdfBytes, numeroCertificado, It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(urlBlob);

        _mockDocumentoRepositorio
            .Setup(r => r.ActualizarAsync(It.IsAny<Documento>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Documento d, CancellationToken _) => d);

        await _casoDeUso.EjecutarAsync(request, response);

        _mockDocumentoRepositorio.Verify(
            r => r.ActualizarAsync(
                It.Is<Documento>(d =>
                    d.Repositorio == urlBlob &&
                    d.Tamanio == pdfBytes.Length),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    /// <summary>
    /// Verifica que no actualiza cuando no existe documento para el blob
    /// </summary>
    [Fact]
    public async Task GuardarEnBlob_SinDocumentoExistente_NoDeberiaActualizar()
    {
        var pdfBytes = new byte[] { 0x25, 0x50, 0x44, 0x46 };
        var idVentas = Guid.NewGuid();
        var numeroCertificado = "CERT-005";

        var request = new GenerarCertificadoRequest(
            idEmpresa: null, idTipoCliente: 1, idPlan: 1, idTipoPago: 1, IdGrupoProducto: 1,
            NumeroCertificado: numeroCertificado,
            IdVentas: idVentas);
        var response = new GenerarCertificadoResponse(
            PlantillasHtml: new List<string> { "<html>Test</html>" },
            TotalPlantillas: 1,
            VariablesReemplazadas: 0,
            VariablesEncontradas: new List<string>());

        _mockServicioPdf
            .Setup(s => s.ConvertirHtmlAPdfAsync(It.IsAny<List<string>>(), It.IsAny<OpcionesPdf?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(pdfBytes);

        _mockDocumentoRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarDocumentosFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Documento>());

        _mockBlobStorage
            .Setup(s => s.SubirCertificadoPdfAsync(pdfBytes, numeroCertificado, It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("https://blob.storage/cert.pdf");

        await _casoDeUso.EjecutarAsync(request, response);

        _mockDocumentoRepositorio.Verify(
            r => r.ActualizarAsync(It.IsAny<Documento>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    /// <summary>
    /// Verifica que usa NumeroCertificado para buscar documento cuando no hay IdVentas
    /// </summary>
    [Fact]
    public async Task ObtenerDocumentoParaActualizar_SinIdVentas_DeberiaUsarNumeroCertificado()
    {
        var pdfBytes = new byte[] { 0x25, 0x50, 0x44, 0x46 };
        var numeroCertificado = "CERT-006";
        var urlBlob = "https://blob.storage/CERT-006.pdf";

        var documentoExistente = new Documento
        {
            IdDocumentos = Guid.NewGuid(),
            IdVentas = Guid.NewGuid(),
            IdCatTipoDocumento = IdCatTipoDocumentoCertificado,
            NumeroCertificado = numeroCertificado,
            NombreArchivo = "CERT-006.pdf",
            Extension = "pdf"
        };
        documentoExistente.MarcarCreacion("SISTEMA");

        var request = new GenerarCertificadoRequest(
            idEmpresa: null, idTipoCliente: 1, idPlan: 1, idTipoPago: 1, IdGrupoProducto: 1,
            NumeroCertificado: numeroCertificado,
            IdVentas: null);
        var response = new GenerarCertificadoResponse(
            PlantillasHtml: new List<string> { "<html>Test</html>" },
            TotalPlantillas: 1,
            VariablesReemplazadas: 0,
            VariablesEncontradas: new List<string>());

        _mockServicioPdf
            .Setup(s => s.ConvertirHtmlAPdfAsync(It.IsAny<List<string>>(), It.IsAny<OpcionesPdf?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(pdfBytes);

        _mockDocumentoRepositorio
            .Setup(r => r.ObtenerPorNumeroCertificadoConTrackingAsync(numeroCertificado, It.IsAny<CancellationToken>()))
            .ReturnsAsync(documentoExistente);

        _mockBlobStorage
            .Setup(s => s.SubirCertificadoPdfAsync(
                pdfBytes,
                numeroCertificado,
                documentoExistente.IdVentas,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(urlBlob);

        _mockDocumentoRepositorio
            .Setup(r => r.ActualizarAsync(It.IsAny<Documento>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Documento d, CancellationToken _) => d);

        await _casoDeUso.EjecutarAsync(request, response);

        _mockDocumentoRepositorio.Verify(
            r => r.ObtenerPorNumeroCertificadoConTrackingAsync(numeroCertificado, It.IsAny<CancellationToken>()),
            Times.Exactly(2));
        _mockDocumentoRepositorio.Verify(
            r => r.ActualizarAsync(
                It.Is<Documento>(d => d.Repositorio == urlBlob),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
