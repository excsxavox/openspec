using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Infraestructura.Servicios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioCatalogos"/>.
/// </summary>
public class ServicioCatalogosPruebasUnitarias
{
    private readonly Mock<ICatalogosGrpcClient> _mockCatalogosGrpcClient;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ServicioCatalogosPruebasUnitarias()
    {
        _mockCatalogosGrpcClient = new Mock<ICatalogosGrpcClient>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ServicioCatalogos(_mockCatalogosGrpcClient.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarse()
    {
        var servicio = new ServicioCatalogos(_mockCatalogosGrpcClient.Object, _mockLogger.Object);
        Assert.NotNull(servicio);
    }

    [Fact]
    public async Task ObtenerValoresEstadoParaFiltroAsync_ConCodigosBuscadosNull_DeberiaRetornarListaVacia()
    {
        var servicio = new ServicioCatalogos(_mockCatalogosGrpcClient.Object, _mockLogger.Object);
        var resultado = await servicio.ObtenerValoresEstadoParaFiltroAsync("ESTADO", null!);
        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockCatalogosGrpcClient.Verify(
            x => x.ObtenerCatalogoPorCodigoAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerValoresEstadoParaFiltroAsync_ConCodigosBuscadosVacios_DeberiaRetornarListaVacia()
    {
        var servicio = new ServicioCatalogos(_mockCatalogosGrpcClient.Object, _mockLogger.Object);
        var resultado = await servicio.ObtenerValoresEstadoParaFiltroAsync(
            "ESTADO",
            new List<string>());
        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockCatalogosGrpcClient.Verify(
            x => x.ObtenerCatalogoPorCodigoAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
using Grpc.Core;
using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.Servicios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioCatalogos"/>.
/// </summary>
public class ServicioCatalogosPruebasUnitarias
{
    /// <summary>
    /// Stub de <see cref="ICatalogosGrpcClient"/> para pruebas que usan ObtenerPlanesAsync sin referenciar DTOs privados.
    /// </summary>
    private sealed class PlanCatalogosGrpcStub : ICatalogosGrpcClient
    {
        private readonly Exception? _planesException;

        internal PlanCatalogosGrpcStub(Exception? planesException = null) => _planesException = planesException;

        public Task<CatalogoRespuestaDto<List<T>>> ObtenerPlanesAsync<T>(long sponsorId, CancellationToken cancellationToken = default)
        {
            if (_planesException != null)
                return Task.FromException<CatalogoRespuestaDto<List<T>>>(_planesException);
            return Task.FromResult(new CatalogoRespuestaDto<List<T>>(Exito: true, Mensaje: "", Datos: new List<T>(), TotalRegistros: 0));
        }

        public Task<PrecargaCatalogosRespuesta> PrecargarCatalogosAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<CatalogoRespuestaDto> ObtenerCatalogoAsync(string tipoCatalogo, long? id = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<CatalogoRespuestaDto<T>> ObtenerCatalogoAsync<T>(string tipoCatalogo, long? id = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<CatalogoRespuestaDto<List<T>>> ObtenerProvinciasAsync<T>(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<CatalogoRespuestaDto<List<T>>> ObtenerGenerosAsync<T>(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<CatalogoRespuestaDto<List<T>>> ObtenerTiposIdentificacionAsync<T>(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<CatalogoRespuestaDto<List<T>>> ObtenerEmpresasAsync<T>(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<CatalogoRespuestaDto<List<T>>> ObtenerTiposCuentaAsync<T>(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<CatalogoRespuestaDto<List<T>>> ObtenerPeriodicidadesPagoAsync<T>(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<CatalogoRespuestaDto<List<T>>> ObtenerCiudadesAsync<T>(long provinciaId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<CatalogoRespuestaDto<List<T>>> ObtenerZonificacionAsync<T>(long empresaId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<CatalogoRespuestaDto> ObtenerCatalogoPorCodigoAsync(string codigoCatalogo, Guid? idEmpresa = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<CatalogoRespuestaDto> ObtenerPlanesConPreciosAsync(long idSponsor, List<long>? idGruposProducto = null, string? periodicidad = null, int? tipoIdentificacion = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<CatalogoRespuestaDto> RegistrarPersonaAsync(string datosJson, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<CatalogoRespuestaDto> RegistrarPropiedadAsync(string datosJson, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<CatalogoRespuestaDto> ObtenerPlantillasCertificadoAsync(long clientTypeId, long planId, long paymentTypeId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }

    #region Constructor

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var mockGrpc = new Mock<ICatalogosGrpcClient>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ServicioCatalogos(mockGrpc.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConDependenciasValidas_DeberiaInstanciarse()
    {
        var mockGrpc = new Mock<ICatalogosGrpcClient>();
        var mockLogger = new Mock<ILoggerPort>();

        var sut = new ServicioCatalogos(mockGrpc.Object, mockLogger.Object);

        Assert.NotNull(sut);
    }

    #endregion

    #region ObtenerCatalogoCompletoAsync

    [Fact]
    public async Task ObtenerCatalogoCompletoAsync_RespuestaExitosaConDatosValidos_DeberiaRetornarCatalogoCompleto()
    {
        const string codigo = "TIPOS_IDENTIFICACION";
        var datosJson = """{"catalogo":{"codigo":"TIPOS_IDENTIFICACION","valor":"Tipos"},"detalles":[{"codigo":"@prmTipo","valor":"Cédula","orden":1,"activo":true}]}""";
        var mockGrpc = new Mock<ICatalogosGrpcClient>();
        mockGrpc
            .Setup(c => c.ObtenerCatalogoPorCodigoAsync(codigo, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(Exito: true, Mensaje: "", DatosJson: datosJson, TotalRegistros: 1));
        var mockLogger = new Mock<ILoggerPort>();
        var sut = new ServicioCatalogos(mockGrpc.Object, mockLogger.Object);

        var resultado = await sut.ObtenerCatalogoCompletoAsync(codigo);

        Assert.NotNull(resultado);
        Assert.Equal("TIPOS_IDENTIFICACION", resultado.Codigo);
        Assert.NotEmpty(resultado.Variables);
    }

    [Fact]
    public async Task ObtenerCatalogoCompletoAsync_RespuestaNoExitosa_DeberiaRetornarNull()
    {
        var mockGrpc = new Mock<ICatalogosGrpcClient>();
        mockGrpc
            .Setup(c => c.ObtenerCatalogoPorCodigoAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(Exito: false, Mensaje: "Error", DatosJson: "", TotalRegistros: 0));
        var mockLogger = new Mock<ILoggerPort>();
        var sut = new ServicioCatalogos(mockGrpc.Object, mockLogger.Object);

        var resultado = await sut.ObtenerCatalogoCompletoAsync("X");

        Assert.Null(resultado);
        mockLogger.Verify(
            l => l.Error(
                "Error al obtener catálogo completo vía gRPC",
                null,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Codigo") && d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerCatalogoCompletoAsync_ExcepcionGrpc_DeberiaRegistrarYRetornarNull()
    {
        var mockGrpc = new Mock<ICatalogosGrpcClient>();
        mockGrpc
            .Setup(c => c.ObtenerCatalogoPorCodigoAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RpcException(new Status(StatusCode.Unavailable, "gRPC error")));
        var mockLogger = new Mock<ILoggerPort>();
        var sut = new ServicioCatalogos(mockGrpc.Object, mockLogger.Object);

        var resultado = await sut.ObtenerCatalogoCompletoAsync("X");

        Assert.Null(resultado);
        mockLogger.Verify(
            l => l.Error(
                "Error gRPC al obtener catálogo completo",
                It.IsAny<RpcException>(),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Status"))),
            Times.Once);
    }

    #endregion

    #region ObtenerPlanPorIdAsync

    [Fact]
    public async Task ObtenerPlanPorIdAsync_SinDatosEnRespuesta_DeberiaRetornarNull()
    {
        var stubGrpc = new PlanCatalogosGrpcStub();
        var mockLogger = new Mock<ILoggerPort>();
        var sut = new ServicioCatalogos(stubGrpc, mockLogger.Object);

        var resultado = await sut.ObtenerPlanPorIdAsync(10, 5);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerPlanPorIdAsync_Excepcion_DeberiaRegistrarYRetornarNull()
    {
        var stubGrpc = new PlanCatalogosGrpcStub(new InvalidOperationException("Error"));
        var mockLogger = new Mock<ILoggerPort>();
        var sut = new ServicioCatalogos(stubGrpc, mockLogger.Object);

        var resultado = await sut.ObtenerPlanPorIdAsync(10, 5);

        Assert.Null(resultado);
        mockLogger.Verify(
            l => l.Error(
                "Error al obtener plan para empresa vía gRPC",
                It.IsAny<Exception>(),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("PlanId") && d.ContainsKey("EmpresaId"))),
            Times.Once);
    }

    #endregion

    #region ObtenerPlanesCompletosAsync

    [Fact]
    public async Task ObtenerPlanesCompletosAsync_Excepcion_DeberiaRegistrarYRetornarDiccionarioVacio()
    {
        var stubGrpc = new PlanCatalogosGrpcStub(new RpcException(new Status(StatusCode.Internal, "error")));
        var mockLogger = new Mock<ILoggerPort>();
        var sut = new ServicioCatalogos(stubGrpc, mockLogger.Object);

        var resultado = await sut.ObtenerPlanesCompletosAsync(9);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        mockLogger.Verify(
            l => l.Error(
                "Error al obtener planes completos vía gRPC",
                It.IsAny<Exception>(),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("SponsorId"))),
            Times.Once);
    }

    #endregion

    #region ObtenerNombresZonificacionAsync

    [Fact]
    public async Task ObtenerNombresZonificacionAsync_RespuestaExitosa_DeberiaRetornarTupla()
    {
        var mockGrpc = new Mock<ICatalogosGrpcClient>();
        mockGrpc
            .Setup(c => c.ObtenerCatalogoAsync("zonificacion", It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(Exito: true, Mensaje: "", DatosJson: "[]", TotalRegistros: 0));
        var mockLogger = new Mock<ILoggerPort>();
        var sut = new ServicioCatalogos(mockGrpc.Object, mockLogger.Object);

        var (nombresZonas, nombresLugares) = await sut.ObtenerNombresZonificacionAsync(
            Array.Empty<Guid>(),
            Array.Empty<Guid>(),
            9);

        Assert.NotNull(nombresZonas);
        Assert.NotNull(nombresLugares);
        Assert.Empty(nombresZonas);
        Assert.Empty(nombresLugares);
    }

    [Fact]
    public async Task ObtenerNombresZonificacionAsync_RespuestaNoExitosa_DeberiaRetornarDiccionariosVacios()
    {
        var mockGrpc = new Mock<ICatalogosGrpcClient>();
        mockGrpc
            .Setup(c => c.ObtenerCatalogoAsync("zonificacion", It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(Exito: false, Mensaje: "Error", DatosJson: "", TotalRegistros: 0));
        var mockLogger = new Mock<ILoggerPort>();
        var sut = new ServicioCatalogos(mockGrpc.Object, mockLogger.Object);

        var (nombresZonas, nombresLugares) = await sut.ObtenerNombresZonificacionAsync(
            Array.Empty<Guid>(),
            Array.Empty<Guid>(),
            9);

        Assert.NotNull(nombresZonas);
        Assert.NotNull(nombresLugares);
        Assert.Empty(nombresZonas);
        Assert.Empty(nombresLugares);
    }

    #endregion
}
