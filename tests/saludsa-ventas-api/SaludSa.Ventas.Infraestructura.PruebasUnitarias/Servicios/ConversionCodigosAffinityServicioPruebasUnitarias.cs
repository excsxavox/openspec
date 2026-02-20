using System.Text.Json;
using Grpc.Core;
using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Infraestructura.Clientes;
using SaludSa.Ventas.Infraestructura.Servicios;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ConversionCodigosAffinityServicio"/>
/// </summary>
public class ConversionCodigosAffinityServicioPruebasUnitarias
{
    private readonly Mock<IUsuariosGrpcClient> _mockUsuariosGrpcClient;
    private readonly Mock<ICatalogosGrpcClient> _mockCatalogosGrpcClient;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly DependenciasGrpcClientes _grpcClientes;

    public ConversionCodigosAffinityServicioPruebasUnitarias()
    {
        _mockUsuariosGrpcClient = new Mock<IUsuariosGrpcClient>();
        _mockCatalogosGrpcClient = new Mock<ICatalogosGrpcClient>();
        _mockLogger = new Mock<ILoggerPort>();

        _grpcClientes = new DependenciasGrpcClientes(
            _mockUsuariosGrpcClient.Object,
            _mockCatalogosGrpcClient.Object);
    }

    private ConversionCodigosAffinityServicio CrearServicio()
    {
        return new ConversionCodigosAffinityServicio(_grpcClientes, _mockLogger.Object);
    }

    #region Constructor

    [Fact]
    public void Constructor_ConGrpcClientesNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConversionCodigosAffinityServicio(null!, _mockLogger.Object));

        Assert.Equal("grpcClientes", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConversionCodigosAffinityServicio(_grpcClientes, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    #endregion

    #region ConvertirCodigoProvinciaAIdAffinityAsync

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ConvertirCodigoProvinciaAIdAffinityAsync_ConCodigoNuloOVacio_DeberiaRetornarNull(string? codigoProvincia)
    {
        var servicio = CrearServicio();
        var resultado = await servicio.ConvertirCodigoProvinciaAIdAffinityAsync(codigoProvincia!);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ConvertirCodigoProvinciaAIdAffinityAsync_ConRespuestaNoExitosa_DeberiaRetornarNull()
    {
        _mockCatalogosGrpcClient
            .Setup(c => c.ObtenerProvinciasAsync<AffinityDtos.ProvinciaDto>(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto<List<AffinityDtos.ProvinciaDto>>(false, "Error", null, 0));

        var servicio = CrearServicio();
        var resultado = await servicio.ConvertirCodigoProvinciaAIdAffinityAsync("PICHINCHA");

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ConvertirCodigoProvinciaAIdAffinityAsync_ConRespuestaVacia_DeberiaRetornarNull()
    {
        _mockCatalogosGrpcClient
            .Setup(c => c.ObtenerProvinciasAsync<AffinityDtos.ProvinciaDto>(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto<List<AffinityDtos.ProvinciaDto>>(
                true, "OK", new List<AffinityDtos.ProvinciaDto>(), 0));

        var servicio = CrearServicio();
        var resultado = await servicio.ConvertirCodigoProvinciaAIdAffinityAsync("PICHINCHA");

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ConvertirCodigoProvinciaAIdAffinityAsync_ConExcepcionRpcNoDisponible_DeberiaRetornarNull()
    {
        _mockCatalogosGrpcClient
            .Setup(c => c.ObtenerProvinciasAsync<AffinityDtos.ProvinciaDto>(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RpcException(new Status(StatusCode.Unavailable, "No disponible")));

        var servicio = CrearServicio();
        var resultado = await servicio.ConvertirCodigoProvinciaAIdAffinityAsync("PICHINCHA");

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ConvertirCodigoProvinciaAIdAffinityAsync_ConExcepcionGeneral_DeberiaRetornarNull()
    {
        _mockCatalogosGrpcClient
            .Setup(c => c.ObtenerProvinciasAsync<AffinityDtos.ProvinciaDto>(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Error inesperado"));

        var servicio = CrearServicio();
        var resultado = await servicio.ConvertirCodigoProvinciaAIdAffinityAsync("PICHINCHA");

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Error(It.IsAny<string>(), It.IsAny<Exception>(), It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task ConvertirCodigoProvinciaAIdAffinityAsync_ConCodigoNumerico_DeberiaRetornarDirectamente()
    {
        var servicio = CrearServicio();
        var resultado = await servicio.ConvertirCodigoProvinciaAIdAffinityAsync("5");

        Assert.Equal(5, resultado);
    }

    #endregion

    #region ConvertirCodigoCiudadAIdAffinityAsync

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ConvertirCodigoCiudadAIdAffinityAsync_ConCodigoNuloOVacio_DeberiaRetornarNull(string? codigoCiudad)
    {
        var servicio = CrearServicio();
        var resultado = await servicio.ConvertirCodigoCiudadAIdAffinityAsync(codigoCiudad!, 1);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ConvertirCodigoCiudadAIdAffinityAsync_ConRespuestaNoExitosa_DeberiaRetornarNull()
    {
        _mockCatalogosGrpcClient
            .Setup(c => c.ObtenerCiudadesAsync<AffinityDtos.CiudadDto>(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto<List<AffinityDtos.CiudadDto>>(false, "Error", null, 0));

        var servicio = CrearServicio();
        var resultado = await servicio.ConvertirCodigoCiudadAIdAffinityAsync("QUITO", 1);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ConvertirCodigoCiudadAIdAffinityAsync_ConExcepcionRpcTimeout_DeberiaRetornarNull()
    {
        _mockCatalogosGrpcClient
            .Setup(c => c.ObtenerCiudadesAsync<AffinityDtos.CiudadDto>(1, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RpcException(new Status(StatusCode.DeadlineExceeded, "Timeout")));

        var servicio = CrearServicio();
        var resultado = await servicio.ConvertirCodigoCiudadAIdAffinityAsync("QUITO", 1);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ConvertirCodigoCiudadAIdAffinityAsync_ConCodigoNumerico_DeberiaRetornarDirectamente()
    {
        var servicio = CrearServicio();
        var resultado = await servicio.ConvertirCodigoCiudadAIdAffinityAsync("10", 1);

        Assert.Equal(10, resultado);
    }

    #endregion

    #region ConvertirCodigoGeneroAIdAffinityAsync

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ConvertirCodigoGeneroAIdAffinityAsync_ConCodigoNuloOVacio_DeberiaRetornarNull(string? codigoGenero)
    {
        var servicio = CrearServicio();
        var resultado = await servicio.ConvertirCodigoGeneroAIdAffinityAsync(codigoGenero!);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ConvertirCodigoGeneroAIdAffinityAsync_ConRespuestaNoExitosa_DeberiaRetornarNull()
    {
        _mockCatalogosGrpcClient
            .Setup(c => c.ObtenerGenerosAsync<AffinityDtos.GeneroDto>(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto<List<AffinityDtos.GeneroDto>>(false, "Error", null, 0));

        var servicio = CrearServicio();
        var resultado = await servicio.ConvertirCodigoGeneroAIdAffinityAsync("MASCULINO");

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ConvertirCodigoGeneroAIdAffinityAsync_ConExcepcionRpcNoDisponible_DeberiaRetornarNullYLoguear()
    {
        _mockCatalogosGrpcClient
            .Setup(c => c.ObtenerGenerosAsync<AffinityDtos.GeneroDto>(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RpcException(new Status(StatusCode.Unavailable, "No disponible")));

        var servicio = CrearServicio();
        var resultado = await servicio.ConvertirCodigoGeneroAIdAffinityAsync("M");

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Warning(It.IsAny<string>(), It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task ConvertirCodigoGeneroAIdAffinityAsync_ConExcepcionGeneral_DeberiaRetornarNullYLoguear()
    {
        _mockCatalogosGrpcClient
            .Setup(c => c.ObtenerGenerosAsync<AffinityDtos.GeneroDto>(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Error inesperado"));

        var servicio = CrearServicio();
        var resultado = await servicio.ConvertirCodigoGeneroAIdAffinityAsync("M");

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Error(It.IsAny<string>(), It.IsAny<Exception>(), It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    #endregion

    #region ConvertirCodigoTipoCuentaAIdAffinityAsync

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ConvertirCodigoTipoCuentaAIdAffinityAsync_ConCodigoNuloOVacio_DeberiaRetornarNull(string? codigoTipoCuenta)
    {
        var servicio = CrearServicio();
        var resultado = await servicio.ConvertirCodigoTipoCuentaAIdAffinityAsync(codigoTipoCuenta);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ConvertirCodigoTipoCuentaAIdAffinityAsync_ConRespuestaNoExitosa_DeberiaRetornarNull()
    {
        _mockCatalogosGrpcClient
            .Setup(c => c.ObtenerTiposCuentaAsync<AffinityDtos.TipoCuentaDto>(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto<List<AffinityDtos.TipoCuentaDto>>(false, "Error", null, 0));

        var servicio = CrearServicio();
        var resultado = await servicio.ConvertirCodigoTipoCuentaAIdAffinityAsync("AHORROS");

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ConvertirCodigoTipoCuentaAIdAffinityAsync_ConExcepcionGeneral_DeberiaRetornarNullYLoguear()
    {
        _mockCatalogosGrpcClient
            .Setup(c => c.ObtenerTiposCuentaAsync<AffinityDtos.TipoCuentaDto>(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Error inesperado"));

        var servicio = CrearServicio();
        var resultado = await servicio.ConvertirCodigoTipoCuentaAIdAffinityAsync("AHORROS");

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Error(It.IsAny<string>(), It.IsAny<Exception>(), It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    #endregion

    #region ObtenerCodigoIdentificacionDesdeCatalogoAsync

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ObtenerCodigoIdentificacionDesdeCatalogoAsync_ConTipoIdentificacionNuloOVacio_DeberiaRetornarNull(string? tipoIdentificacion)
    {
        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerCodigoIdentificacionDesdeCatalogoAsync(tipoIdentificacion);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerCodigoIdentificacionDesdeCatalogoAsync_ConExcepcionRpcNoDisponible_DeberiaRetornarNull()
    {
        _mockCatalogosGrpcClient
            .Setup(c => c.ObtenerTiposIdentificacionAsync<JsonElement>(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RpcException(new Status(StatusCode.Unavailable, "No disponible")));

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerCodigoIdentificacionDesdeCatalogoAsync("CED");

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerCodigoIdentificacionDesdeCatalogoAsync_ConExcepcionJson_DeberiaRetornarNull()
    {
        _mockCatalogosGrpcClient
            .Setup(c => c.ObtenerTiposIdentificacionAsync<JsonElement>(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new JsonException("Error de deserialización"));

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerCodigoIdentificacionDesdeCatalogoAsync("CED");

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerCodigoIdentificacionDesdeCatalogoAsync_ConExcepcionGeneral_DeberiaRetornarNull()
    {
        _mockCatalogosGrpcClient
            .Setup(c => c.ObtenerTiposIdentificacionAsync<JsonElement>(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Error inesperado"));

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerCodigoIdentificacionDesdeCatalogoAsync("CED");

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerCodigoIdentificacionDesdeCatalogoAsync_ConRespuestaNoExitosa_DeberiaRetornarNull()
    {
        _mockCatalogosGrpcClient
            .Setup(c => c.ObtenerTiposIdentificacionAsync<JsonElement>(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto<List<JsonElement>>(false, "Error", null, 0));

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerCodigoIdentificacionDesdeCatalogoAsync("CED");

        Assert.Null(resultado);
    }

    #endregion

    #region ObtenerCodigoAffinityDesdeGuidAsync

    [Fact]
    public async Task ObtenerCodigoAffinityDesdeGuidAsync_ConRespuestaNoExitosa_DeberiaRetornarNull()
    {
        _mockCatalogosGrpcClient
            .Setup(c => c.ObtenerCatalogoPorCodigoAsync(
                It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(false, "Error", string.Empty, 0));

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerCodigoAffinityDesdeGuidAsync(
            Guid.NewGuid(), "PROVINCIAS");

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerCodigoAffinityDesdeGuidAsync_ConExcepcionRpcTimeout_DeberiaRetornarNull()
    {
        _mockCatalogosGrpcClient
            .Setup(c => c.ObtenerCatalogoPorCodigoAsync(
                It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RpcException(new Status(StatusCode.DeadlineExceeded, "Timeout")));

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerCodigoAffinityDesdeGuidAsync(
            Guid.NewGuid(), "PROVINCIAS");

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerCodigoAffinityDesdeGuidAsync_ConExcepcionRpcNoDisponible_DeberiaRetornarNull()
    {
        _mockCatalogosGrpcClient
            .Setup(c => c.ObtenerCatalogoPorCodigoAsync(
                It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RpcException(new Status(StatusCode.Unavailable, "No disponible")));

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerCodigoAffinityDesdeGuidAsync(
            Guid.NewGuid(), "PROVINCIAS");

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerCodigoAffinityDesdeGuidAsync_ConExcepcionJson_DeberiaRetornarNull()
    {
        _mockCatalogosGrpcClient
            .Setup(c => c.ObtenerCatalogoPorCodigoAsync(
                It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new JsonException("Error al deserializar"));

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerCodigoAffinityDesdeGuidAsync(
            Guid.NewGuid(), "PROVINCIAS");

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerCodigoAffinityDesdeGuidAsync_ConExcepcionInesperada_DeberiaRetornarNull()
    {
        _mockCatalogosGrpcClient
            .Setup(c => c.ObtenerCatalogoPorCodigoAsync(
                It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error inesperado"));

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerCodigoAffinityDesdeGuidAsync(
            Guid.NewGuid(), "PROVINCIAS");

        Assert.Null(resultado);
    }

    #endregion

    #region ObtenerIdAffinityProvinciaDesdeGuidAsync

    [Fact]
    public async Task ObtenerIdAffinityProvinciaDesdeGuidAsync_ConRespuestaVacia_DeberiaRetornarNull()
    {
        _mockCatalogosGrpcClient
            .Setup(c => c.ObtenerCatalogoPorCodigoAsync(
                "PROVINCIAS", It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(false, "Error", string.Empty, 0));

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerIdAffinityProvinciaDesdeGuidAsync(Guid.NewGuid());

        Assert.Null(resultado);
    }

    #endregion

    #region ObtenerIdAffinityCiudadDesdeGuidAsync

    [Fact]
    public async Task ObtenerIdAffinityCiudadDesdeGuidAsync_ConRespuestaVacia_DeberiaRetornarNull()
    {
        _mockCatalogosGrpcClient
            .Setup(c => c.ObtenerCatalogoPorCodigoAsync(
                "CIUDADES", It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(false, "Error", string.Empty, 0));

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerIdAffinityCiudadDesdeGuidAsync(Guid.NewGuid());

        Assert.Null(resultado);
    }

    #endregion

    #region ObtenerIdAffinityGeneroDesdeGuidAsync

    [Fact]
    public async Task ObtenerIdAffinityGeneroDesdeGuidAsync_ConRespuestaVacia_DeberiaRetornarNull()
    {
        _mockCatalogosGrpcClient
            .Setup(c => c.ObtenerCatalogoPorCodigoAsync(
                "GENEROS", It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(false, "Error", string.Empty, 0));

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerIdAffinityGeneroDesdeGuidAsync(Guid.NewGuid());

        Assert.Null(resultado);
    }

    #endregion
}
