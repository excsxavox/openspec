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
/// Pruebas unitarias para <see cref="ConversionCodigosAffinityServicio"/>.
/// </summary>
public class ConversionCodigosAffinityServicioPruebasUnitarias
{
    /// <summary>Debe coincidir con el código de catálogo usado en <see cref="ConversionCodigosAffinityServicio"/>.</summary>
    private const string CodigoCatalogoGeneros = "GENEROS";

    private const string JsonGenerosMasculinoCodigoAffinity1 =
        """{"detalles":[{"codigo":"M","valor":"MASCULINO","activo":true,"codigoAffinity":"1"}]}""";

    private const string JsonGenerosSoloFemenino =
        """{"detalles":[{"codigo":"F","valor":"FEMENINO","activo":true,"codigoAffinity":"2"}]}""";

    private static DependenciasGrpcClientes CrearDependenciasGrpcClientes(ICatalogosGrpcClient? catalogos = null)
    {
        var usuarios = new Mock<IUsuariosGrpcClient>().Object;
        var catalogosClient = catalogos ?? new Mock<ICatalogosGrpcClient>().Object;
        return new DependenciasGrpcClientes(usuarios, catalogosClient);
    }

    /// <summary>
    /// El género se resuelve vía catálogo GENEROS (ObtenerCatalogoPorCodigoAsync), no ObtenerGenerosAsync.
    /// </summary>
    private static void ConfigurarMockCatalogoGeneros(Mock<ICatalogosGrpcClient> mockCatalogos, string datosJson)
    {
        mockCatalogos
            .Setup(x => x.ObtenerCatalogoPorCodigoAsync(
                CodigoCatalogoGeneros,
                It.IsAny<Guid?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(true, string.Empty, datosJson, 1));
    }

    [Fact]
    public void Constructor_ConDependenciasGrpcClientesNull_DeberiaLanzarArgumentNullException()
    {
        var logger = new Mock<ILoggerPort>().Object;

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConversionCodigosAffinityServicio(null!, logger));

        Assert.Equal("grpcClientes", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var grpcClientes = CrearDependenciasGrpcClientes();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConversionCodigosAffinityServicio(grpcClientes, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    #region ConvertirCodigoProvinciaAIdAffinityAsync

    [Fact]
    public async Task ConvertirCodigoProvinciaAIdAffinityAsync_ConCodigoNull_DeberiaRetornarNull()
    {
        var mockGrpc = new Mock<DependenciasGrpcClientes>(
            new Mock<IUsuariosGrpcClient>().Object,
            new Mock<ICatalogosGrpcClient>().Object);
        var mockLogger = new Mock<ILoggerPort>();
        var servicio = new ConversionCodigosAffinityServicio(mockGrpc.Object, mockLogger.Object);

        var resultado = await servicio.ConvertirCodigoProvinciaAIdAffinityAsync(null!, CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ConvertirCodigoProvinciaAIdAffinityAsync_ConCodigoVacio_DeberiaRetornarNull()
    {
        var servicio = new ConversionCodigosAffinityServicio(CrearDependenciasGrpcClientes(), new Mock<ILoggerPort>().Object);

        var resultado = await servicio.ConvertirCodigoProvinciaAIdAffinityAsync("   ");

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ConvertirCodigoProvinciaAIdAffinityAsync_ConCodigoNumericoValido_DeberiaRetornarIdDirecto()
    {
        var servicio = new ConversionCodigosAffinityServicio(CrearDependenciasGrpcClientes(), new Mock<ILoggerPort>().Object);

        var resultado = await servicio.ConvertirCodigoProvinciaAIdAffinityAsync("5", CancellationToken.None);

        Assert.Equal(5, resultado);
    }

    [Fact]
    public async Task ConvertirCodigoProvinciaAIdAffinityAsync_ConRespuestaNoExitosa_DeberiaRetornarNull()
    {
        var mockCatalogos = new Mock<ICatalogosGrpcClient>();
        mockCatalogos
            .Setup(x => x.ObtenerProvinciasAsync<AffinityDtos.ProvinciaDto>(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto<List<AffinityDtos.ProvinciaDto>>(false, "Error", null, 0));
        var dependencias = CrearDependenciasGrpcClientes(mockCatalogos.Object);
        var servicio = new ConversionCodigosAffinityServicio(dependencias, new Mock<ILoggerPort>().Object);

        var resultado = await servicio.ConvertirCodigoProvinciaAIdAffinityAsync("PICHINCHA", CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ConvertirCodigoProvinciaAIdAffinityAsync_ConDatosEncontradosPorCodigo_DeberiaRetornarIdAffinity()
    {
        var provincias = new List<AffinityDtos.ProvinciaDto>
        {
            new() { Id = 19, Code = "PICHINCHA", Name = "Pichincha" }
        };
        var mockCatalogos = new Mock<ICatalogosGrpcClient>();
        mockCatalogos
            .Setup(x => x.ObtenerProvinciasAsync<AffinityDtos.ProvinciaDto>(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto<List<AffinityDtos.ProvinciaDto>>(true, string.Empty, provincias, 1));
        var dependencias = CrearDependenciasGrpcClientes(mockCatalogos.Object);
        var servicio = new ConversionCodigosAffinityServicio(dependencias, new Mock<ILoggerPort>().Object);

        var resultado = await servicio.ConvertirCodigoProvinciaAIdAffinityAsync("PICHINCHA", CancellationToken.None);

        Assert.Equal(19, resultado);
    }

    [Fact]
    public async Task ConvertirCodigoProvinciaAIdAffinityAsync_ConRpcExceptionUnavailable_DeberiaRetornarNull()
    {
        var mockCatalogos = new Mock<ICatalogosGrpcClient>();
        mockCatalogos
            .Setup(x => x.ObtenerProvinciasAsync<AffinityDtos.ProvinciaDto>(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RpcException(new Status(StatusCode.Unavailable, "No disponible")));
        var dependencias = CrearDependenciasGrpcClientes(mockCatalogos.Object);
        var mockLogger = new Mock<ILoggerPort>();
        var servicio = new ConversionCodigosAffinityServicio(dependencias, mockLogger.Object);

        var resultado = await servicio.ConvertirCodigoProvinciaAIdAffinityAsync("PICHINCHA", CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ConvertirCodigoProvinciaAIdAffinityAsync_ConJsonException_DeberiaRetornarNull()
    {
        var mockCatalogos = new Mock<ICatalogosGrpcClient>();
        mockCatalogos
            .Setup(x => x.ObtenerProvinciasAsync<AffinityDtos.ProvinciaDto>(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new JsonException("JSON inválido"));
        var dependencias = CrearDependenciasGrpcClientes(mockCatalogos.Object);
        var mockLogger = new Mock<ILoggerPort>();
        var servicio = new ConversionCodigosAffinityServicio(dependencias, mockLogger.Object);

        var resultado = await servicio.ConvertirCodigoProvinciaAIdAffinityAsync("PICHINCHA", CancellationToken.None);

        Assert.Null(resultado);
    }

    #endregion

    #region ConvertirCodigoCiudadAIdAffinityAsync

    [Fact]
    public async Task ConvertirCodigoCiudadAIdAffinityAsync_ConCodigoNull_DeberiaRetornarNull()
    {
        var servicio = new ConversionCodigosAffinityServicio(CrearDependenciasGrpcClientes(), new Mock<ILoggerPort>().Object);

        var resultado = await servicio.ConvertirCodigoCiudadAIdAffinityAsync(null!, 19, CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ConvertirCodigoCiudadAIdAffinityAsync_ConCodigoNumericoValido_DeberiaRetornarIdDirecto()
    {
        var servicio = new ConversionCodigosAffinityServicio(CrearDependenciasGrpcClientes(), new Mock<ILoggerPort>().Object);

        var resultado = await servicio.ConvertirCodigoCiudadAIdAffinityAsync("101", 19, CancellationToken.None);

        Assert.Equal(101, resultado);
    }

    [Fact]
    public async Task ConvertirCodigoCiudadAIdAffinityAsync_ConDatosEncontrados_DeberiaRetornarIdAffinity()
    {
        var ciudades = new List<AffinityDtos.CiudadDto>
        {
            new() { Id = 101, Code = "QUITO", Name = "Quito" }
        };
        var mockCatalogos = new Mock<ICatalogosGrpcClient>();
        mockCatalogos
            .Setup(x => x.ObtenerCiudadesAsync<AffinityDtos.CiudadDto>(19, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto<List<AffinityDtos.CiudadDto>>(true, string.Empty, ciudades, 1));
        var dependencias = CrearDependenciasGrpcClientes(mockCatalogos.Object);
        var servicio = new ConversionCodigosAffinityServicio(dependencias, new Mock<ILoggerPort>().Object);

        var resultado = await servicio.ConvertirCodigoCiudadAIdAffinityAsync("QUITO", 19, CancellationToken.None);

        Assert.Equal(101, resultado);
    }

    #endregion

    #region ConvertirCodigoGeneroAIdAffinityAsync

    [Fact]
    public async Task ConvertirCodigoGeneroAIdAffinityAsync_ConCodigoNull_DeberiaRetornarNull()
    {
        var mockGrpc = new Mock<DependenciasGrpcClientes>(
            new Mock<IUsuariosGrpcClient>().Object,
            new Mock<ICatalogosGrpcClient>().Object);
        var mockLogger = new Mock<ILoggerPort>();
        var servicio = new ConversionCodigosAffinityServicio(mockGrpc.Object, mockLogger.Object);

        var resultado = await servicio.ConvertirCodigoGeneroAIdAffinityAsync(null!, CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ConvertirCodigoGeneroAIdAffinityAsync_ConCodigoVacio_DeberiaRetornarNull()
    {
        var servicio = new ConversionCodigosAffinityServicio(CrearDependenciasGrpcClientes(), new Mock<ILoggerPort>().Object);

        var resultado = await servicio.ConvertirCodigoGeneroAIdAffinityAsync("   ", CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ConvertirCodigoGeneroAIdAffinityAsync_ConDatosEncontrados_DeberiaRetornarIdAffinity()
    {
        var mockCatalogos = new Mock<ICatalogosGrpcClient>();
        mockCatalogos
            .Setup(x => x.ObtenerCatalogoPorCodigoAsync("GENEROS", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(true, string.Empty, JsonGenerosMasculinoCodigoAffinity1, 1));
        var dependencias = CrearDependenciasGrpcClientes(mockCatalogos.Object);
        var servicio = new ConversionCodigosAffinityServicio(dependencias, new Mock<ILoggerPort>().Object);

        var resultado = await servicio.ConvertirCodigoGeneroAIdAffinityAsync("M", CancellationToken.None);

        Assert.Equal(1, resultado);
    }

    [Fact]
    public async Task ConvertirCodigoGeneroAIdAffinityAsync_ConRespuestaSinDatos_DeberiaRetornarNull()
    {
        const string jsonVacio = """{"Detalles":[]}""";
        var mockCatalogos = new Mock<ICatalogosGrpcClient>();
        mockCatalogos
            .Setup(x => x.ObtenerCatalogoPorCodigoAsync("GENEROS", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(true, string.Empty, JsonGenerosSoloFemenino, 1));
        var dependencias = CrearDependenciasGrpcClientes(mockCatalogos.Object);
        var servicio = new ConversionCodigosAffinityServicio(dependencias, new Mock<ILoggerPort>().Object);

        var resultado = await servicio.ConvertirCodigoGeneroAIdAffinityAsync("X", CancellationToken.None);

        Assert.Null(resultado);
    }

    #endregion

    #region ConvertirCodigoTipoCuentaAIdAffinityAsync

    [Fact]
    public async Task ConvertirCodigoTipoCuentaAIdAffinityAsync_ConCodigoNull_DeberiaRetornarNull()
    {
        var servicio = new ConversionCodigosAffinityServicio(CrearDependenciasGrpcClientes(), new Mock<ILoggerPort>().Object);

        var resultado = await servicio.ConvertirCodigoTipoCuentaAIdAffinityAsync(null);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ConvertirCodigoTipoCuentaAIdAffinityAsync_ConCodigoVacio_DeberiaRetornarNull()
    {
        var servicio = new ConversionCodigosAffinityServicio(CrearDependenciasGrpcClientes(), new Mock<ILoggerPort>().Object);

        var resultado = await servicio.ConvertirCodigoTipoCuentaAIdAffinityAsync("   ");

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ConvertirCodigoTipoCuentaAIdAffinityAsync_ConDatosEncontrados_DeberiaRetornarIdAffinity()
    {
        var tiposCuenta = new List<AffinityDtos.TipoCuentaDto>
        {
            new()
            {
                AccountTypeCategoryId = 1,
                AccountTypeCode = "AHORROS",
                AccountTypeName = "Ahorros"
            }
        };
        var mockCatalogos = new Mock<ICatalogosGrpcClient>();
        mockCatalogos
            .Setup(x => x.ObtenerTiposCuentaAsync<AffinityDtos.TipoCuentaDto>(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto<List<AffinityDtos.TipoCuentaDto>>(true, string.Empty, tiposCuenta, 1));
        var dependencias = CrearDependenciasGrpcClientes(mockCatalogos.Object);
        var servicio = new ConversionCodigosAffinityServicio(dependencias, new Mock<ILoggerPort>().Object);

        var resultado = await servicio.ConvertirCodigoTipoCuentaAIdAffinityAsync("AHORROS", CancellationToken.None);

        Assert.Equal(1, resultado);
    }

    #endregion

    #region ConvertirCodigosAIdsAffinityAsync

    [Fact]
    public async Task ConvertirCodigosAIdsAffinityAsync_ConCodigosNumericosParaProvinciaYCiudadYGeneroEnCatalogo_DeberiaRetornarTuplaConIds()
    {
        var mockCatalogos = new Mock<ICatalogosGrpcClient>();
        mockCatalogos
            .Setup(x => x.ObtenerCatalogoPorCodigoAsync("GENEROS", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(true, string.Empty, JsonGenerosMasculinoCodigoAffinity1, 1));
        var dependencias = CrearDependenciasGrpcClientes(mockCatalogos.Object);
        var servicio = new ConversionCodigosAffinityServicio(dependencias, new Mock<ILoggerPort>().Object);

        // Provincia "19" y ciudad "101" se resuelven como ID directo; género "M" vía catálogo GENEROS
        var (provinciaId, ciudadId, generoId) = await servicio.ConvertirCodigosAIdsAffinityAsync("19", "101", "M", CancellationToken.None);

        Assert.Equal(19, provinciaId);
        Assert.Equal(101, ciudadId);
        Assert.Equal(1, generoId);
    }

    [Fact]
    public async Task ConvertirCodigosAIdsAffinityAsync_CuandoProvinciaFalla_DeberiaLanzarInvalidOperationException()
    {
        var mockCatalogos = new Mock<ICatalogosGrpcClient>();
        mockCatalogos
            .Setup(x => x.ObtenerProvinciasAsync<AffinityDtos.ProvinciaDto>(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto<List<AffinityDtos.ProvinciaDto>>(true, string.Empty, new List<AffinityDtos.ProvinciaDto>(), 0));
        var dependencias = CrearDependenciasGrpcClientes(mockCatalogos.Object);
        var servicio = new ConversionCodigosAffinityServicio(dependencias, new Mock<ILoggerPort>().Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.ConvertirCodigosAIdsAffinityAsync("PICHINCHA", "101", "1", CancellationToken.None));
    }

    #endregion

    #region ObtenerCodigoIdentificacionDesdeCatalogoAsync

    [Fact]
    public async Task ObtenerCodigoIdentificacionDesdeCatalogoAsync_ConTipoNull_DeberiaRetornarNull()
    {
        var servicio = new ConversionCodigosAffinityServicio(CrearDependenciasGrpcClientes(), new Mock<ILoggerPort>().Object);

        var resultado = await servicio.ObtenerCodigoIdentificacionDesdeCatalogoAsync(null!, CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerCodigoIdentificacionDesdeCatalogoAsync_ConTipoVacio_DeberiaRetornarNull()
    {
        var servicio = new ConversionCodigosAffinityServicio(CrearDependenciasGrpcClientes(), new Mock<ILoggerPort>().Object);

        var resultado = await servicio.ObtenerCodigoIdentificacionDesdeCatalogoAsync("   ", CancellationToken.None);

        Assert.Null(resultado);
    }

    #endregion

    #region ObtenerCodigoAffinityDesdeGuidAsync y ObtenerIdAffinity*DesdeGuidAsync

    [Fact]
    public async Task ObtenerCodigoAffinityDesdeGuidAsync_ConCatalogoNull_DeberiaRetornarNull()
    {
        var mockCatalogos = new Mock<ICatalogosGrpcClient>();
        mockCatalogos
            .Setup(x => x.ObtenerCatalogoPorCodigoAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(false, string.Empty, string.Empty, 0));
        var dependencias = CrearDependenciasGrpcClientes(mockCatalogos.Object);
        var servicio = new ConversionCodigosAffinityServicio(dependencias, new Mock<ILoggerPort>().Object);
        var guid = Guid.NewGuid();

        var resultado = await servicio.ObtenerCodigoAffinityDesdeGuidAsync(guid, "PROVINCIAS", CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerCodigoAffinityDesdeGuidAsync_ConDetalleEncontradoYCodigoAffinity_DeberiaRetornarCodigo()
    {
        var idDetalle = Guid.NewGuid();
        var catalogoCompleto = new CatalogoCompletoDto
        {
            Catalogo = new CatalogoDto(),
            Detalles = new List<CatalogoDetalleDto>
            {
                new()
                {
                    IdCatalogoDetalles = idDetalle,
                    CodigoAffinity = "19",
                    Activo = true,
                    Valor = "Pichincha"
                }
            }
        };
        var datosJson = JsonSerializer.Serialize(catalogoCompleto);
        var mockCatalogos = new Mock<ICatalogosGrpcClient>();
        mockCatalogos
            .Setup(x => x.ObtenerCatalogoPorCodigoAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(true, string.Empty, datosJson, 1));
        var dependencias = CrearDependenciasGrpcClientes(mockCatalogos.Object);
        var servicio = new ConversionCodigosAffinityServicio(dependencias, new Mock<ILoggerPort>().Object);

        var resultado = await servicio.ObtenerCodigoAffinityDesdeGuidAsync(idDetalle, "PROVINCIAS", CancellationToken.None);

        Assert.Equal("19", resultado);
    }

    [Fact]
    public async Task ObtenerIdAffinityProvinciaDesdeGuidAsync_ConCatalogoValido_DeberiaRetornarIdEntero()
    {
        var idDetalle = Guid.NewGuid();
        var catalogoCompleto = new CatalogoCompletoDto
        {
            Catalogo = new CatalogoDto(),
            Detalles = new List<CatalogoDetalleDto>
            {
                new()
                {
                    IdCatalogoDetalles = idDetalle,
                    CodigoAffinity = "19",
                    Activo = true,
                    Valor = "Pichincha"
                }
            }
        };
        var datosJson = JsonSerializer.Serialize(catalogoCompleto);
        var mockCatalogos = new Mock<ICatalogosGrpcClient>();
        mockCatalogos
            .Setup(x => x.ObtenerCatalogoPorCodigoAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(true, string.Empty, datosJson, 1));
        var dependencias = CrearDependenciasGrpcClientes(mockCatalogos.Object);
        var servicio = new ConversionCodigosAffinityServicio(dependencias, new Mock<ILoggerPort>().Object);

        var resultado = await servicio.ObtenerIdAffinityProvinciaDesdeGuidAsync(idDetalle, CancellationToken.None);

        Assert.Equal(19, resultado);
    }

    [Fact]
    public async Task ObtenerIdAffinityProvinciaDesdeGuidAsync_ConCodigoAffinityNoNumerico_DeberiaRetornarNull()
    {
        var idDetalle = Guid.NewGuid();
        var catalogoCompleto = new CatalogoCompletoDto
        {
            Catalogo = new CatalogoDto(),
            Detalles = new List<CatalogoDetalleDto>
            {
                new()
                {
                    IdCatalogoDetalles = idDetalle,
                    CodigoAffinity = "N/A",
                    Activo = true,
                    Valor = "N/A"
                }
            }
        };
        var datosJson = JsonSerializer.Serialize(catalogoCompleto);
        var mockCatalogos = new Mock<ICatalogosGrpcClient>();
        mockCatalogos
            .Setup(x => x.ObtenerCatalogoPorCodigoAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(true, string.Empty, datosJson, 1));
        var dependencias = CrearDependenciasGrpcClientes(mockCatalogos.Object);
        var servicio = new ConversionCodigosAffinityServicio(dependencias, new Mock<ILoggerPort>().Object);

        var resultado = await servicio.ObtenerIdAffinityProvinciaDesdeGuidAsync(idDetalle, CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerCodigoAffinityDesdeGuidAsync_ConRpcExceptionDeadlineExceeded_DeberiaRetornarNull()
    {
        var mockCatalogos = new Mock<ICatalogosGrpcClient>();
        mockCatalogos
            .Setup(x => x.ObtenerCatalogoPorCodigoAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RpcException(new Status(StatusCode.DeadlineExceeded, "Timeout")));
        var dependencias = CrearDependenciasGrpcClientes(mockCatalogos.Object);
        var mockLogger = new Mock<ILoggerPort>();
        var servicio = new ConversionCodigosAffinityServicio(dependencias, mockLogger.Object);

        var resultado = await servicio.ObtenerCodigoAffinityDesdeGuidAsync(Guid.NewGuid(), "PROVINCIAS", CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerCodigoAffinityDesdeGuidAsync_ConJsonException_DeberiaRetornarNull()
    {
        var mockCatalogos = new Mock<ICatalogosGrpcClient>();
        mockCatalogos
            .Setup(x => x.ObtenerCatalogoPorCodigoAsync(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(true, string.Empty, "{ invalid json }", 0));
        var dependencias = CrearDependenciasGrpcClientes(mockCatalogos.Object);
        var mockLogger = new Mock<ILoggerPort>();
        var servicio = new ConversionCodigosAffinityServicio(dependencias, mockLogger.Object);

        var resultado = await servicio.ObtenerCodigoAffinityDesdeGuidAsync(Guid.NewGuid(), "PROVINCIAS", CancellationToken.None);

        Assert.Null(resultado);
    }

    #endregion
}
