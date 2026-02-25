using Microsoft.EntityFrameworkCore;
using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.DbContext;
using SaludSa.Ventas.Infraestructura.Servicios;
using Xunit;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ObtencionDatosPlanServicio"/>.
/// </summary>
public class ObtencionDatosPlanServicioPruebasUnitarias
{
    [Fact]
    public void Constructor_ConServicioCatalogosNull_DeberiaLanzarArgumentNullException()
    {
        var logger = new Mock<ILoggerPort>().Object;
        var catalogos = new Mock<ICatalogosGrpcClient>().Object;
        var options = new DbContextOptionsBuilder<VentasDbContext>().UseInMemoryDatabase("test").Options;
        var factory = new Mock<IDbContextFactory<VentasDbContext>>();
        factory.Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VentasDbContext(options));

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosPlanServicio(null!, logger, catalogos, factory.Object));

        Assert.Equal("servicioCatalogos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var servicioCatalogos = new Mock<IServicioCatalogos>().Object;
        var catalogos = new Mock<ICatalogosGrpcClient>().Object;
        var options = new DbContextOptionsBuilder<VentasDbContext>().UseInMemoryDatabase("test").Options;
        var factory = new Mock<IDbContextFactory<VentasDbContext>>();
        factory.Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VentasDbContext(options));

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosPlanServicio(servicioCatalogos, null!, catalogos, factory.Object));

        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerNombrePlanAsync_ConIdEmpresaNull_DeberiaRetornarNull()
    {
        var servicioCatalogos = new Mock<IServicioCatalogos>().Object;
        var logger = new Mock<ILoggerPort>().Object;
        var catalogos = new Mock<ICatalogosGrpcClient>().Object;
        var options = new DbContextOptionsBuilder<VentasDbContext>().UseInMemoryDatabase("test").Options;
        var factory = new Mock<IDbContextFactory<VentasDbContext>>();
        factory.Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VentasDbContext(options));

        var servicio = new ObtencionDatosPlanServicio(servicioCatalogos, logger, catalogos, factory.Object);

        var resultado = await servicio.ObtenerNombrePlanAsync(idPlan: 1, idEmpresa: null, CancellationToken.None);

        Assert.Null(resultado);
    }
}
using System.Text.Json;
using Grpc.Core;
using Microsoft.EntityFrameworkCore;
using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.DbContext;
using SaludSa.Ventas.Infraestructura.Servicios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ObtencionDatosPlanServicio"/>.
/// </summary>
public class ObtencionDatosPlanServicioPruebasUnitarias
{
    #region Constructor

    [Fact]
    public void Constructor_ConServicioCatalogosNull_DeberiaLanzarArgumentNullException()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var mockGrpc = new Mock<ICatalogosGrpcClient>();
        var mockFactory = new Mock<IDbContextFactory<VentasDbContext>>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosPlanServicio(null!, mockLogger.Object, mockGrpc.Object, mockFactory.Object));

        Assert.Equal("servicioCatalogos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var mockCatalogos = new Mock<IServicioCatalogos>();
        var mockGrpc = new Mock<ICatalogosGrpcClient>();
        var mockFactory = new Mock<IDbContextFactory<VentasDbContext>>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosPlanServicio(mockCatalogos.Object, null!, mockGrpc.Object, mockFactory.Object));

        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConCatalogosGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var mockCatalogos = new Mock<IServicioCatalogos>();
        var mockLogger = new Mock<ILoggerPort>();
        var mockFactory = new Mock<IDbContextFactory<VentasDbContext>>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosPlanServicio(mockCatalogos.Object, mockLogger.Object, null!, mockFactory.Object));

        Assert.Equal("catalogosGrpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConDbContextFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var mockCatalogos = new Mock<IServicioCatalogos>();
        var mockLogger = new Mock<ILoggerPort>();
        var mockGrpc = new Mock<ICatalogosGrpcClient>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosPlanServicio(mockCatalogos.Object, mockLogger.Object, mockGrpc.Object, null!));

        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    #endregion

    #region ObtenerNombrePlanAsync

    [Fact]
    public async Task ObtenerNombrePlanAsync_SinIdEmpresa_DeberiaRetornarNull()
    {
        var mockCatalogos = new Mock<IServicioCatalogos>();
        var mockLogger = new Mock<ILoggerPort>();
        var mockGrpc = new Mock<ICatalogosGrpcClient>();
        var mockFactory = new Mock<IDbContextFactory<VentasDbContext>>();
        var sut = new ObtencionDatosPlanServicio(mockCatalogos.Object, mockLogger.Object, mockGrpc.Object, mockFactory.Object);

        var resultado = await sut.ObtenerNombrePlanAsync(1, null);

        Assert.Null(resultado);
        mockCatalogos.Verify(s => s.ObtenerPlanPorIdAsync(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ObtenerNombrePlanAsync_ConPlanEnServicio_DeberiaRetornarNombre()
    {
        const string nombreEsperado = "Plan Test";
        var plan = new PlanDetalle { Id = 10, Nombre = nombreEsperado, Precio = 100m };
        var mockCatalogos = new Mock<IServicioCatalogos>();
        mockCatalogos
            .Setup(s => s.ObtenerPlanPorIdAsync(10, 5, It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(plan);
        var mockLogger = new Mock<ILoggerPort>();
        var mockGrpc = new Mock<ICatalogosGrpcClient>();
        var mockFactory = new Mock<IDbContextFactory<VentasDbContext>>();
        var sut = new ObtencionDatosPlanServicio(mockCatalogos.Object, mockLogger.Object, mockGrpc.Object, mockFactory.Object);

        var resultado = await sut.ObtenerNombrePlanAsync(10, 5);

        Assert.Equal(nombreEsperado, resultado);
    }

    [Fact]
    public async Task ObtenerNombrePlanAsync_ConExcepcionEnServicio_DeberiaRegistrarErrorYRetornarNull()
    {
        var mockCatalogos = new Mock<IServicioCatalogos>();
        mockCatalogos
            .Setup(s => s.ObtenerPlanPorIdAsync(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error catálogo"));
        var mockLogger = new Mock<ILoggerPort>();
        var mockGrpc = new Mock<ICatalogosGrpcClient>();
        var mockFactory = new Mock<IDbContextFactory<VentasDbContext>>();
        var sut = new ObtencionDatosPlanServicio(mockCatalogos.Object, mockLogger.Object, mockGrpc.Object, mockFactory.Object);

        var resultado = await sut.ObtenerNombrePlanAsync(1, 2);

        Assert.Null(resultado);
        mockLogger.Verify(
            l => l.Error(
                "Error al obtener el nombre del plan desde el servicio de catálogos",
                It.IsAny<Exception>(),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("IdPlan") && d.ContainsKey("IdEmpresa"))),
            Times.Once);
    }

    #endregion

    #region ObtenerDetailPlanIdDesdeCatalogoAsync

    [Fact]
    public async Task ObtenerDetailPlanIdDesdeCatalogoAsync_RespuestaNoExitosa_DeberiaRetornarNull()
    {
        var mockCatalogos = new Mock<IServicioCatalogos>();
        var mockLogger = new Mock<ILoggerPort>();
        var mockGrpc = new Mock<ICatalogosGrpcClient>();
        mockGrpc
            .Setup(c => c.ObtenerCatalogoAsync("planes", 9, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(Exito: false, Mensaje: "Error", DatosJson: "{}", TotalRegistros: 0));
        var mockFactory = new Mock<IDbContextFactory<VentasDbContext>>();
        var sut = new ObtencionDatosPlanServicio(mockCatalogos.Object, mockLogger.Object, mockGrpc.Object, mockFactory.Object);

        var resultado = await sut.ObtenerDetailPlanIdDesdeCatalogoAsync(9, 1, 5);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task CatalogosGrpcStub_ObtenerCatalogoAsync_DeberiaRetornarRespuestaConfigurada()
    {
        const string json = "{\"data\":[{\"plan_id\":5,\"detail_plan_id\":100}]}";
        var dto = new CatalogoRespuestaDto(true, "", json, 1);
        var stub = new CatalogosGrpcStub(obtenerCatalogoResponse: dto);
        var result = await stub.ObtenerCatalogoAsync("planes", 9, CancellationToken.None);
        Assert.True(result.Exito);
        Assert.Equal(json, result.DatosJson);
    }

    [Fact]
    public void JsonPlanesHelper_ConDataObjetoYPlanes_ExtraeArrayCorrectamente()
    {
        // JsonPlanesHelper espera data como objeto con "planes", "productos" o "planesAgrupados", no data como array directo
        const string json = "{\"data\":{\"planes\":[{\"plan_id\":5,\"detail_plan_id\":100}]}}";
        var root = JsonSerializer.Deserialize<JsonElement>(json);
        var array = JsonPlanesHelper.ExtraerArrayPlanes(root);
        Assert.NotNull(array);
        Assert.True(array.Value.ValueKind == JsonValueKind.Array);
        var count = 0;
        foreach (var _ in array.Value.EnumerateArray())
            count++;
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task ObtenerDetailPlanIdDesdeCatalogoAsync_RespuestaExitosaConDetailPlanId_DeberiaRetornarValor()
    {
        const int idPlan = 5;
        const int detailPlanIdEsperado = 100;
        // JsonPlanesHelper espera data como objeto con "planes" (no array directo); cada elemento con plan_id y detail_plan_id
        const string json = "{\"data\":{\"planes\":[{\"plan_id\":5,\"detail_plan_id\":100}]}}";
        var response = new CatalogoRespuestaDto(true, "", json, 1);
        var grpcClient = new CatalogosGrpcStub(obtenerCatalogoResponse: response);
        var mockCatalogos = new Mock<IServicioCatalogos>();
        var mockLogger = new Mock<ILoggerPort>();
        var mockFactory = new Mock<IDbContextFactory<VentasDbContext>>();
        var sut = new ObtencionDatosPlanServicio(mockCatalogos.Object, mockLogger.Object, grpcClient, mockFactory.Object);

        var resultado = await sut.ObtenerDetailPlanIdDesdeCatalogoAsync(9, 1, idPlan);

        Assert.Equal(detailPlanIdEsperado, resultado);
    }

    [Fact]
    public async Task ObtenerDetailPlanIdDesdeCatalogoAsync_ConRpcException_DeberiaRegistrarYRetornarNull()
    {
        var mockCatalogos = new Mock<IServicioCatalogos>();
        var mockLogger = new Mock<ILoggerPort>();
        var mockGrpc = new Mock<ICatalogosGrpcClient>();
        mockGrpc
            .Setup(c => c.ObtenerCatalogoAsync("planes", It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RpcException(new Status(StatusCode.Unavailable, "gRPC error")));
        var mockFactory = new Mock<IDbContextFactory<VentasDbContext>>();
        var sut = new ObtencionDatosPlanServicio(mockCatalogos.Object, mockLogger.Object, mockGrpc.Object, mockFactory.Object);

        var resultado = await sut.ObtenerDetailPlanIdDesdeCatalogoAsync(9, 1, 5);

        Assert.Null(resultado);
        mockLogger.Verify(
            l => l.Error(
                "Error gRPC al consultar catálogo de planes para obtener detail_plan_id",
                It.IsAny<RpcException>(),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("StatusCode"))),
            Times.Once);
    }

    #endregion

    #region ObtenerPlanIdAffinityDesdeCatalogoAsync

    [Fact]
    public async Task ObtenerPlanIdAffinityDesdeCatalogoAsync_RespuestaNoExitosa_DeberiaRetornarNull()
    {
        var mockCatalogos = new Mock<IServicioCatalogos>();
        var mockLogger = new Mock<ILoggerPort>();
        var mockGrpc = new Mock<ICatalogosGrpcClient>();
        mockGrpc
            .Setup(c => c.ObtenerPlanesConPreciosAsync(It.IsAny<long>(), It.IsAny<List<long>>(), null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(Exito: false, Mensaje: "Error", DatosJson: "", TotalRegistros: 0));
        var mockFactory = new Mock<IDbContextFactory<VentasDbContext>>();
        var sut = new ObtencionDatosPlanServicio(mockCatalogos.Object, mockLogger.Object, mockGrpc.Object, mockFactory.Object);

        var resultado = await sut.ObtenerPlanIdAffinityDesdeCatalogoAsync(9, 1, 5);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerPlanIdAffinityDesdeCatalogoAsync_ConRpcException_DeberiaRegistrarYRetornarNull()
    {
        var mockCatalogos = new Mock<IServicioCatalogos>();
        var mockLogger = new Mock<ILoggerPort>();
        var mockGrpc = new Mock<ICatalogosGrpcClient>();
        mockGrpc
            .Setup(c => c.ObtenerPlanesConPreciosAsync(It.IsAny<long>(), It.IsAny<List<long>>(), null, null, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RpcException(new Status(StatusCode.NotFound, "not found")));
        var mockFactory = new Mock<IDbContextFactory<VentasDbContext>>();
        var sut = new ObtencionDatosPlanServicio(mockCatalogos.Object, mockLogger.Object, mockGrpc.Object, mockFactory.Object);

        var resultado = await sut.ObtenerPlanIdAffinityDesdeCatalogoAsync(9, 1, 5);

        Assert.Null(resultado);
        mockLogger.Verify(
            l => l.Error(
                "Error gRPC al consultar planes-con-precios para obtener plan_id de Affinity",
                It.IsAny<RpcException>(),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("StatusCode"))),
            Times.Once);
    }

    #endregion

    #region ObtenerTipoPlanYNombreDesdeCatalogoAsync

    [Fact]
    public async Task ObtenerTipoPlanYNombreDesdeCatalogoAsync_RespuestaExitosaConEsPersona_DeberiaRetornarTupla()
    {
        const int idPlan = 5;
        // JsonPlanesHelper espera data como objeto con "planes" (no array directo); elementos con id, nombrePlan, metadata.tipoProducto
        const string json = "{\"data\":{\"planes\":[{\"id\":5,\"nombrePlan\":\"Plan Test\",\"metadata\":{\"tipoProducto\":\"PERSONA\"}}]}}";
        var response = new CatalogoRespuestaDto(true, "", json, 1);
        var grpcClient = new CatalogosGrpcStub(obtenerPlanesConPreciosResponse: response);
        var mockCatalogos = new Mock<IServicioCatalogos>();
        var mockLogger = new Mock<ILoggerPort>();
        var options = new DbContextOptionsBuilder<VentasDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        var mockFactory = new Mock<IDbContextFactory<VentasDbContext>>();
        mockFactory.Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VentasDbContext(options));
        var sut = new ObtencionDatosPlanServicio(mockCatalogos.Object, mockLogger.Object, grpcClient, mockFactory.Object);

        var (esPersona, nombrePlan) = await sut.ObtenerTipoPlanYNombreDesdeCatalogoAsync(9, 1, idPlan, Guid.NewGuid());

        Assert.True(esPersona);
        Assert.NotNull(nombrePlan);
        Assert.Contains("Plan Test", nombrePlan);
    }

    [Fact]
    public async Task ObtenerTipoPlanYNombreDesdeCatalogoAsync_RespuestaNoExitosa_DeberiaUsarFallback()
    {
        var mockCatalogos = new Mock<IServicioCatalogos>();
        var mockLogger = new Mock<ILoggerPort>();
        var mockGrpc = new Mock<ICatalogosGrpcClient>();
        mockGrpc
            .Setup(c => c.ObtenerPlanesConPreciosAsync(It.IsAny<long>(), It.IsAny<List<long>>(), null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(Exito: false, Mensaje: "Error", DatosJson: "", TotalRegistros: 0));
        var options = new DbContextOptionsBuilder<VentasDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        var mockFactory = new Mock<IDbContextFactory<VentasDbContext>>();
        mockFactory.Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VentasDbContext(options));
        var sut = new ObtencionDatosPlanServicio(mockCatalogos.Object, mockLogger.Object, mockGrpc.Object, mockFactory.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sut.ObtenerTipoPlanYNombreDesdeCatalogoAsync(1, 1, 5, Guid.NewGuid()));
    }

    #endregion

    /// <summary>
    /// Stub de ICatalogosGrpcClient para pruebas que requieren respuestas concretas
    /// sin depender de la resolución de sobrecargas de Moq.
    /// </summary>
    private sealed class CatalogosGrpcStub : ICatalogosGrpcClient
    {
        private readonly CatalogoRespuestaDto? _obtenerCatalogoResponse;
        private readonly CatalogoRespuestaDto? _obtenerPlanesConPreciosResponse;

        public CatalogosGrpcStub(
            CatalogoRespuestaDto? obtenerCatalogoResponse = null,
            CatalogoRespuestaDto? obtenerPlanesConPreciosResponse = null)
        {
            _obtenerCatalogoResponse = obtenerCatalogoResponse;
            _obtenerPlanesConPreciosResponse = obtenerPlanesConPreciosResponse;
        }

        public Task<CatalogoRespuestaDto> ObtenerCatalogoAsync(string tipoCatalogo, long? id = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(_obtenerCatalogoResponse ?? new CatalogoRespuestaDto(false, "", "", 0));

        public Task<CatalogoRespuestaDto> ObtenerPlanesConPreciosAsync(
            long idSponsor,
            List<long>? idGruposProducto = null,
            string? periodicidad = null,
            int? tipoIdentificacion = null,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(_obtenerPlanesConPreciosResponse ?? new CatalogoRespuestaDto(false, "", "", 0));

        public Task<PrecargaCatalogosRespuesta> PrecargarCatalogosAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new PrecargaCatalogosRespuesta(false, "", 0, new List<string>(), DateTime.UtcNow));

        public Task<CatalogoRespuestaDto<T>> ObtenerCatalogoAsync<T>(string tipoCatalogo, long? id = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(new CatalogoRespuestaDto<T>(false, "", default, 0));

        public Task<CatalogoRespuestaDto<List<T>>> ObtenerProvinciasAsync<T>(CancellationToken cancellationToken = default) =>
            Task.FromResult(new CatalogoRespuestaDto<List<T>>(false, "", new List<T>(), 0));

        public Task<CatalogoRespuestaDto<List<T>>> ObtenerGenerosAsync<T>(CancellationToken cancellationToken = default) =>
            Task.FromResult(new CatalogoRespuestaDto<List<T>>(false, "", new List<T>(), 0));

        public Task<CatalogoRespuestaDto<List<T>>> ObtenerTiposIdentificacionAsync<T>(CancellationToken cancellationToken = default) =>
            Task.FromResult(new CatalogoRespuestaDto<List<T>>(false, "", new List<T>(), 0));

        public Task<CatalogoRespuestaDto<List<T>>> ObtenerEmpresasAsync<T>(CancellationToken cancellationToken = default) =>
            Task.FromResult(new CatalogoRespuestaDto<List<T>>(false, "", new List<T>(), 0));

        public Task<CatalogoRespuestaDto<List<T>>> ObtenerTiposCuentaAsync<T>(CancellationToken cancellationToken = default) =>
            Task.FromResult(new CatalogoRespuestaDto<List<T>>(false, "", new List<T>(), 0));

        public Task<CatalogoRespuestaDto<List<T>>> ObtenerPeriodicidadesPagoAsync<T>(CancellationToken cancellationToken = default) =>
            Task.FromResult(new CatalogoRespuestaDto<List<T>>(false, "", new List<T>(), 0));

        public Task<CatalogoRespuestaDto<List<T>>> ObtenerCiudadesAsync<T>(long provinciaId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new CatalogoRespuestaDto<List<T>>(false, "", new List<T>(), 0));

        public Task<CatalogoRespuestaDto<List<T>>> ObtenerPlanesAsync<T>(long sponsorId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new CatalogoRespuestaDto<List<T>>(false, "", new List<T>(), 0));

        public Task<CatalogoRespuestaDto<List<T>>> ObtenerZonificacionAsync<T>(long empresaId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new CatalogoRespuestaDto<List<T>>(false, "", new List<T>(), 0));

        public Task<CatalogoRespuestaDto> ObtenerCatalogoPorCodigoAsync(string codigoCatalogo, Guid? idEmpresa = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(new CatalogoRespuestaDto(false, "", "", 0));

        public Task<CatalogoRespuestaDto> RegistrarPersonaAsync(string datosJson, CancellationToken cancellationToken = default) =>
            Task.FromResult(new CatalogoRespuestaDto(false, "", "", 0));

        public Task<CatalogoRespuestaDto> RegistrarPropiedadAsync(string datosJson, CancellationToken cancellationToken = default) =>
            Task.FromResult(new CatalogoRespuestaDto(false, "", "", 0));

        public Task<CatalogoRespuestaDto> ObtenerPlantillasCertificadoAsync(long clientTypeId, long planId, long paymentTypeId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new CatalogoRespuestaDto(false, "", "", 0));
    }
}
