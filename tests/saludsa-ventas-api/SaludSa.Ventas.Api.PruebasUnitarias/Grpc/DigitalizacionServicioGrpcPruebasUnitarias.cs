using Grpc.Core;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Api.Grpc;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;
using Xunit;

namespace SaludSa.Ventas.Api.PruebasUnitarias.Grpc;

/// <summary>
/// Pruebas unitarias para <see cref="DigitalizacionServicioGrpc"/>.
/// </summary>
public class DigitalizacionServicioGrpcPruebasUnitarias
{
    private readonly ConsultarVentasConClienteCasoDeUso _consultarVentasConClienteCasoDeUso;
    private readonly ConsultarDocumentosCasoDeUso _consultarDocumentosCasoDeUso;
    private readonly CrearDocumentoCasoDeUso _crearDocumentoCasoDeUso;
    private readonly EliminarDocumentoCasoDeUso _eliminarDocumentoCasoDeUso;
    private readonly DependenciasDigitalizacionGrpc _dependencias;
    private readonly DigitalizacionServicioGrpc _servicioGrpc;

    public DigitalizacionServicioGrpcPruebasUnitarias()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var mockDocRepositorio = new Mock<IDocumentoRepositorio>();
        var mockVentaRepositorio = new Mock<IVentaRepositorio>();
        var mockClienteRepositorio = new Mock<IClienteRepositorio>();
        var mockMetodoPagoClienteRepositorio = new Mock<IMetodoPagoClienteRepositorio>();
        var mockServicioCatalogos = new Mock<IServicioCatalogos>();
        var mockServicioUsuarios = new Mock<IServicioUsuarios>();
        var mockActualizarCertificado = new Mock<IActualizarNumeroCertificadoReportesServicio>();
        var mockBlobStorage = new Mock<IServicioBlobStorage>();
        var mockObtenerNombreArchivo = new Mock<IObtenerNombreArchivoDigitalizacionServicio>();
        var mockLoggerEliminar = new Mock<Microsoft.Extensions.Logging.ILogger<EliminarDocumentoCasoDeUso>>();
        var mockIntervinienteRepositorio = new Mock<IIntervinienteRepositorio>();
        var mockParametrizacionIncentivo = new Mock<IParametrizacionIncentivoRepositorio>();
        mockParametrizacionIncentivo
            .Setup(r => r.ObtenerParametrosPorCodigoIncentivoAsync(
                It.IsAny<string>(),
                It.IsAny<Guid?>(),
                It.IsAny<DateOnly>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ParametroIncentivoDto>());
        mockVentaRepositorio
            .Setup(r => r.ObtenerPrimeraCuotaPorContratosAffinityAsync(
                It.IsAny<IReadOnlyCollection<long>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<long, PrimeraCuotaPorContratoAffinityLectura>());
        mockVentaRepositorio
            .Setup(r => r.ObtenerIdsVentasConCodigoDigitalizacionAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<Guid>());

        var mockServiciosExternosConsultaVentas = new Mock<IConsultaVentasConClienteServiciosExternos>();
        mockServiciosExternosConsultaVentas.Setup(x => x.Catalogos).Returns(mockServicioCatalogos.Object);
        mockServiciosExternosConsultaVentas.Setup(x => x.Usuarios).Returns(mockServicioUsuarios.Object);
        _consultarVentasConClienteCasoDeUso = new ConsultarVentasConClienteCasoDeUso(
            mockVentaRepositorio.Object,
            mockClienteRepositorio.Object,
            mockIntervinienteRepositorio.Object,
            mockMetodoPagoClienteRepositorio.Object,
            mockServiciosExternosConsultaVentas.Object,
            mockParametrizacionIncentivo.Object,
            mockLogger.Object);
        _consultarDocumentosCasoDeUso = new ConsultarDocumentosCasoDeUso(
            mockDocRepositorio.Object,
            mockLogger.Object);
        _crearDocumentoCasoDeUso = new CrearDocumentoCasoDeUso(
            mockDocRepositorio.Object,
            mockVentaRepositorio.Object,
            mockActualizarCertificado.Object,
            mockBlobStorage.Object,
            mockServicioCatalogos.Object,
            mockObtenerNombreArchivo.Object,
            mockLogger.Object);
        var mockBlobEliminar = new Mock<IServicioBlobStorage>();
        mockBlobEliminar
            .Setup(s => s.MoverCertificadoDeDestinoAEliminadosSiCorrespondeAsync(
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _eliminarDocumentoCasoDeUso = new EliminarDocumentoCasoDeUso(
            mockDocRepositorio.Object,
            mockBlobEliminar.Object,
            mockLoggerEliminar.Object);
        _dependencias = new DependenciasDigitalizacionGrpc(
            mockIntervinienteRepositorio.Object,
            mockClienteRepositorio.Object,
            mockDocRepositorio.Object,
            mockServicioCatalogos.Object);

        _servicioGrpc = new DigitalizacionServicioGrpc(
            _consultarVentasConClienteCasoDeUso,
            _consultarDocumentosCasoDeUso,
            _crearDocumentoCasoDeUso,
            _eliminarDocumentoCasoDeUso,
            _dependencias);
    }

    private static ServerCallContext CrearServerCallContext()
    {
        return new ServerCallContextPruebas(CancellationToken.None);
    }

    #region Constructor

    [Fact]
    public void Constructor_ConConsultarVentasConClienteCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DigitalizacionServicioGrpc(
                null!,
                _consultarDocumentosCasoDeUso,
                _crearDocumentoCasoDeUso,
                _eliminarDocumentoCasoDeUso,
                _dependencias));

        Assert.Equal("consultarVentasConClienteCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConsultarDocumentosCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DigitalizacionServicioGrpc(
                _consultarVentasConClienteCasoDeUso,
                null!,
                _crearDocumentoCasoDeUso,
                _eliminarDocumentoCasoDeUso,
                _dependencias));

        Assert.Equal("consultarDocumentosCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConCrearDocumentoCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DigitalizacionServicioGrpc(
                _consultarVentasConClienteCasoDeUso,
                _consultarDocumentosCasoDeUso,
                null!,
                _eliminarDocumentoCasoDeUso,
                _dependencias));

        Assert.Equal("crearDocumentoCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConEliminarDocumentoCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DigitalizacionServicioGrpc(
                _consultarVentasConClienteCasoDeUso,
                _consultarDocumentosCasoDeUso,
                _crearDocumentoCasoDeUso,
                null!,
                _dependencias));

        Assert.Equal("eliminarDocumentoCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConDependenciasNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DigitalizacionServicioGrpc(
                _consultarVentasConClienteCasoDeUso,
                _consultarDocumentosCasoDeUso,
                _crearDocumentoCasoDeUso,
                _eliminarDocumentoCasoDeUso,
                null!));

        Assert.Equal("dependencias", ex.ParamName);
    }

    #endregion

    #region ConsultarDocumentosPorVenta

    [Fact]
    public async Task ConsultarDocumentosPorVenta_ConIdVentaInvalido_DeberiaLanzarRpcExceptionInternal()
    {
        var request = new ConsultarDocumentosPorVentaSolicitud { IdVenta = "no-es-guid" };
        var context = CrearServerCallContext();

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            _servicioGrpc.ConsultarDocumentosPorVenta(request, context));

        Assert.Equal(StatusCode.Internal, ex.StatusCode);
        Assert.Contains("Error al consultar documentos:", ex.Status.Detail);
        Assert.Contains("ID de venta", ex.Status.Detail);
    }

    #endregion

    #region CrearDocumento

    [Fact]
    public async Task CrearDocumento_ConIdVentaInvalido_DeberiaLanzarRpcExceptionInternal()
    {
        var request = new CrearDocumentoSolicitud
        {
            IdVenta = "invalido",
            ContenidoArchivo = Google.Protobuf.ByteString.CopyFromUtf8("x"),
            NombreArchivo = "a.pdf",
            Extension = "pdf",
            Tamanio = 1
        };
        var context = CrearServerCallContext();

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            _servicioGrpc.CrearDocumento(request, context));

        Assert.Equal(StatusCode.Internal, ex.StatusCode);
        Assert.Contains("Error al crear documento:", ex.Status.Detail);
        Assert.Contains("ID de venta", ex.Status.Detail);
    }

    [Fact]
    public async Task CrearDocumento_ConContenidoArchivoVacio_DeberiaLanzarRpcExceptionInternal()
    {
        var request = new CrearDocumentoSolicitud
        {
            IdVenta = Guid.NewGuid().ToString(),
            ContenidoArchivo = Google.Protobuf.ByteString.Empty,
            NombreArchivo = "a.pdf",
            Extension = "pdf",
            Tamanio = 0
        };
        var context = CrearServerCallContext();

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            _servicioGrpc.CrearDocumento(request, context));

        Assert.Equal(StatusCode.Internal, ex.StatusCode);
        Assert.Contains("Error al crear documento:", ex.Status.Detail);
        Assert.Contains("contenido del archivo", ex.Status.Detail);
    }

    #endregion

    #region EliminarDocumento

    [Fact]
    public async Task EliminarDocumento_ConIdDocumentoInvalido_DeberiaLanzarRpcExceptionInternal()
    {
        var request = new EliminarDocumentoSolicitud { IdDocumento = "no-es-guid" };
        var context = CrearServerCallContext();

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            _servicioGrpc.EliminarDocumento(request, context));

        Assert.Equal(StatusCode.Internal, ex.StatusCode);
        Assert.Contains("Error al eliminar documento:", ex.Status.Detail);
        Assert.Contains("ID del documento", ex.Status.Detail);
    }

    #endregion

    /// <summary>
    /// Contexto mínimo de gRPC para pruebas unitarias.
    /// </summary>
    private sealed class ServerCallContextPruebas : ServerCallContext
    {
        private readonly CancellationToken _cancellationToken;
        private readonly Metadata _responseTrailers = new();
        private Status _status;
        private WriteOptions? _writeOptions;

        public ServerCallContextPruebas(CancellationToken cancellationToken)
        {
            _cancellationToken = cancellationToken;
        }

        protected override string MethodCore => "test_method";
        protected override string HostCore => "localhost";
        protected override string PeerCore => "peer";
        protected override DateTime DeadlineCore => DateTime.UtcNow.AddMinutes(1);
        protected override Metadata RequestHeadersCore => new();
        protected override CancellationToken CancellationTokenCore => _cancellationToken;
        protected override Metadata ResponseTrailersCore => _responseTrailers;
        protected override Status StatusCore
        {
            get => _status;
            set => _status = value;
        }

        protected override WriteOptions? WriteOptionsCore
        {
            get => _writeOptions;
            set => _writeOptions = value;
        }

        protected override AuthContext AuthContextCore =>
            new("test", new Dictionary<string, List<AuthProperty>>());

        protected override ContextPropagationToken CreatePropagationTokenCore(ContextPropagationOptions? options)
        {
            throw new NotSupportedException();
        }

        protected override Task WriteResponseHeadersAsyncCore(Metadata responseHeaders)
        {
            return Task.CompletedTask;
        }
    }
}
