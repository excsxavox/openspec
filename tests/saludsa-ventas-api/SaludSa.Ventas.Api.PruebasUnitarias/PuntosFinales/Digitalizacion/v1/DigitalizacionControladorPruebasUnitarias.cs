using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Api.PuntosFinales.Digitalizacion.v1;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Puertos;
using Xunit;

namespace SaludSa.Ventas.Api.PruebasUnitarias.PuntosFinales.Digitalizacion.v1;

/// <summary>
/// Pruebas unitarias para <see cref="DigitalizacionControlador"/>.
/// </summary>
public class DigitalizacionControladorPruebasUnitarias
{
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<IConsultarDigitalizacionCasoDeUso> _mockConsultarDigitalizacion;
    private readonly ConsultarDocumentosCasoDeUso _consultarDocumentosCasoDeUso;
    private readonly CrearDocumentoCasoDeUso _crearDocumentoCasoDeUso;
    private readonly EliminarDocumentoCasoDeUso _eliminarDocumentoCasoDeUso;
    private readonly Mock<ICrearEstructuraCarpetasBlobDigitalizacionCasoDeUso> _mockCrearEstructuraBlob;
    private readonly DigitalizacionControlador _controlador;

    public DigitalizacionControladorPruebasUnitarias()
    {
        _mockLogger = new Mock<ILoggerPort>();
        _mockConsultarDigitalizacion = new Mock<IConsultarDigitalizacionCasoDeUso>();

        var mockDocRepositorio = new Mock<IDocumentoRepositorio>();
        var mockVentaRepositorio = new Mock<IVentaRepositorio>();
        var mockActualizarCertificado = new Mock<IActualizarNumeroCertificadoReportesServicio>();
        var mockBlobStorage = new Mock<IServicioBlobStorage>();
        var mockServicioCatalogos = new Mock<IServicioCatalogos>();
        var mockObtenerNombreArchivo = new Mock<IObtenerNombreArchivoDigitalizacionServicio>();
        var mockLoggerEliminar = new Mock<Microsoft.Extensions.Logging.ILogger<EliminarDocumentoCasoDeUso>>();
        var mockObtenerNombreArchivoPorIdVenta = new Mock<IObtenerNombreArchivoPorIdVentaCasoDeUso>();
        var mockObtenerIdContratoAffinityPorIdVenta = new Mock<IObtenerIdContratoAffinityPorIdVentaCasoDeUso>();
        var mockObtenerPdfPorIdDocumento = new Mock<IObtenerPdfDocumentoPorIdDocumentoCasoDeUso>();
        _mockCrearEstructuraBlob = new Mock<ICrearEstructuraCarpetasBlobDigitalizacionCasoDeUso>();

        _consultarDocumentosCasoDeUso = new ConsultarDocumentosCasoDeUso(
            mockDocRepositorio.Object,
            _mockLogger.Object);
        _crearDocumentoCasoDeUso = new CrearDocumentoCasoDeUso(
            mockDocRepositorio.Object,
            mockVentaRepositorio.Object,
            mockActualizarCertificado.Object,
            mockBlobStorage.Object,
            mockServicioCatalogos.Object,
            mockObtenerNombreArchivo.Object,
            _mockLogger.Object);
        _eliminarDocumentoCasoDeUso = new EliminarDocumentoCasoDeUso(
            mockDocRepositorio.Object,
            mockLoggerEliminar.Object);

        _controlador = new DigitalizacionControlador(
            _mockLogger.Object,
            _mockConsultarDigitalizacion.Object,
            mockObtenerNombreArchivoPorIdVenta.Object,
            mockObtenerIdContratoAffinityPorIdVenta.Object,
            _consultarDocumentosCasoDeUso,
            _crearDocumentoCasoDeUso,
            _eliminarDocumentoCasoDeUso,
            mockObtenerPdfPorIdDocumento.Object,
            _mockCrearEstructuraBlob.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };
    }

    #region Constructor

    [Fact]
    public void Constructor_ConConsultarDigitalizacionCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var mockObtenerNombre = new Mock<IObtenerNombreArchivoPorIdVentaCasoDeUso>();
        var mockObtenerIdContrato = new Mock<IObtenerIdContratoAffinityPorIdVentaCasoDeUso>();
        var mockObtenerPdf = new Mock<IObtenerPdfDocumentoPorIdDocumentoCasoDeUso>();
        var mockCrearEstructura = new Mock<ICrearEstructuraCarpetasBlobDigitalizacionCasoDeUso>();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DigitalizacionControlador(
                _mockLogger.Object,
                null!,
                mockObtenerNombre.Object,
                mockObtenerIdContrato.Object,
                _consultarDocumentosCasoDeUso,
                _crearDocumentoCasoDeUso,
                _eliminarDocumentoCasoDeUso,
                mockObtenerPdf.Object,
                mockCrearEstructura.Object));

        Assert.Equal("consultarDigitalizacionCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConsultarDocumentosCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var mockObtenerNombre = new Mock<IObtenerNombreArchivoPorIdVentaCasoDeUso>();
        var mockObtenerIdContrato = new Mock<IObtenerIdContratoAffinityPorIdVentaCasoDeUso>();
        var mockObtenerPdf = new Mock<IObtenerPdfDocumentoPorIdDocumentoCasoDeUso>();
        var mockCrearEstructura = new Mock<ICrearEstructuraCarpetasBlobDigitalizacionCasoDeUso>();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DigitalizacionControlador(
                _mockLogger.Object,
                _mockConsultarDigitalizacion.Object,
                mockObtenerNombre.Object,
                mockObtenerIdContrato.Object,
                null!,
                _crearDocumentoCasoDeUso,
                _eliminarDocumentoCasoDeUso,
                mockObtenerPdf.Object,
                mockCrearEstructura.Object));

        Assert.Equal("consultarDocumentosCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConCrearDocumentoCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var mockObtenerNombre = new Mock<IObtenerNombreArchivoPorIdVentaCasoDeUso>();
        var mockObtenerIdContrato = new Mock<IObtenerIdContratoAffinityPorIdVentaCasoDeUso>();
        var mockObtenerPdf = new Mock<IObtenerPdfDocumentoPorIdDocumentoCasoDeUso>();
        var mockCrearEstructura = new Mock<ICrearEstructuraCarpetasBlobDigitalizacionCasoDeUso>();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DigitalizacionControlador(
                _mockLogger.Object,
                _mockConsultarDigitalizacion.Object,
                mockObtenerNombre.Object,
                mockObtenerIdContrato.Object,
                _consultarDocumentosCasoDeUso,
                null!,
                _eliminarDocumentoCasoDeUso,
                mockObtenerPdf.Object,
                mockCrearEstructura.Object));

        Assert.Equal("crearDocumentoCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConEliminarDocumentoCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var mockObtenerNombre = new Mock<IObtenerNombreArchivoPorIdVentaCasoDeUso>();
        var mockObtenerIdContrato = new Mock<IObtenerIdContratoAffinityPorIdVentaCasoDeUso>();
        var mockObtenerPdf = new Mock<IObtenerPdfDocumentoPorIdDocumentoCasoDeUso>();
        var mockCrearEstructura = new Mock<ICrearEstructuraCarpetasBlobDigitalizacionCasoDeUso>();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DigitalizacionControlador(
                _mockLogger.Object,
                _mockConsultarDigitalizacion.Object,
                mockObtenerNombre.Object,
                mockObtenerIdContrato.Object,
                _consultarDocumentosCasoDeUso,
                _crearDocumentoCasoDeUso,
                null!,
                mockObtenerPdf.Object,
                mockCrearEstructura.Object));

        Assert.Equal("eliminarDocumentoCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConCrearEstructuraCarpetasBlobDigitalizacionCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var mockObtenerNombre = new Mock<IObtenerNombreArchivoPorIdVentaCasoDeUso>();
        var mockObtenerIdContrato = new Mock<IObtenerIdContratoAffinityPorIdVentaCasoDeUso>();
        var mockObtenerPdf = new Mock<IObtenerPdfDocumentoPorIdDocumentoCasoDeUso>();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DigitalizacionControlador(
                _mockLogger.Object,
                _mockConsultarDigitalizacion.Object,
                mockObtenerNombre.Object,
                mockObtenerIdContrato.Object,
                _consultarDocumentosCasoDeUso,
                _crearDocumentoCasoDeUso,
                _eliminarDocumentoCasoDeUso,
                mockObtenerPdf.Object,
                null!));

        Assert.Equal("crearEstructuraCarpetasBlobDigitalizacionCasoDeUso", ex.ParamName);
    }

    #endregion

    #region ConsultarDigitalizacionGet

    [Fact]
    public async Task ConsultarDigitalizacionGet_ConSponsorEnQueryYConsultaExitosa_DeberiaRetornarOk()
    {
        var idCompania = Guid.NewGuid();
        var parametros = new ConsultarDigitalizacionParametrosQuery
        {
            IdTenant = idCompania,
            Pagina = 1,
            TamanoPagina = 10
        };
        var respuesta = RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
            new List<VentaConClienteDto>(),
            totalRegistros: 0,
            pagina: 1,
            tamanoPagina: 10);

        _mockConsultarDigitalizacion
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarDigitalizacionSolicitud>(),
                idCompania,
                1,
                10,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.ConsultarDigitalizacionGet(parametros, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);
        _mockConsultarDigitalizacion.Verify(
            x => x.EjecutarAsync(
                It.IsAny<ConsultarDigitalizacionSolicitud>(),
                idCompania,
                1,
                10,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarDigitalizacionGet_SinParametros_DeberiaUsarRequestPorDefecto()
    {
        var respuesta = RespuestaConsultaRepositorio<VentaConClienteDto>.SinPaginacion(new List<VentaConClienteDto>());
        _mockConsultarDigitalizacion
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarDigitalizacionSolicitud>(),
                null,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.ConsultarDigitalizacionGet(null, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);
    }

    #endregion

    #region ConsultarDigitalizacionPost

    [Fact]
    public async Task ConsultarDigitalizacionPost_ConRequestYConsultaExitosa_DeberiaRetornarOk()
    {
        var request = new ConsultarDigitalizacionRequest(Sponsor: Guid.NewGuid().ToString());
        var respuesta = RespuestaConsultaRepositorio<VentaConClienteDto>.SinPaginacion(new List<VentaConClienteDto>());
        _mockConsultarDigitalizacion
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarDigitalizacionSolicitud>(),
                It.IsAny<Guid?>(),
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.ConsultarDigitalizacionPost(
            request,
            pagina: null,
            tamanoPagina: null,
            CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(resultado);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);
    }

    #endregion

    #region CrearDocumento

    [Fact]
    public async Task CrearDocumento_SinArchivo_DeberiaRetornarBadRequest()
    {
        var idVenta = Guid.NewGuid();
        var formRequest = new CrearDocumentoFormRequest { Archivo = null! };

        var resultado = await _controlador.CrearDocumento(idVenta, formRequest, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequest.StatusCode);
    }

    [Fact]
    public async Task CrearDocumento_ConArchivoVacio_DeberiaRetornarBadRequest()
    {
        var idVenta = Guid.NewGuid();
        var mockArchivo = new Mock<IFormFile>();
        mockArchivo.Setup(x => x.Length).Returns(0);
        mockArchivo.Setup(x => x.FileName).Returns("test.pdf");
        mockArchivo.Setup(x => x.CopyToAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var formRequest = new CrearDocumentoFormRequest { Archivo = mockArchivo.Object };

        var resultado = await _controlador.CrearDocumento(idVenta, formRequest, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequest.StatusCode);
    }

    #endregion
}
