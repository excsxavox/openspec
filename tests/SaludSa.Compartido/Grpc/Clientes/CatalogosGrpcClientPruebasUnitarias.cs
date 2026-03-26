using Grpc.Core;
using Microsoft.Extensions.Options;
using Moq;
using SaludSa.Compartido.Grpc.Catalogos;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using System.Text.Json;

namespace SaludSa.Compartido.PruebasUnitarias.Grpc.Clientes;

/// <summary>
/// Pruebas unitarias para <see cref="CatalogosGrpcClient"/>.
/// </summary>
public class CatalogosGrpcClientPruebasUnitarias
{
    private readonly Mock<CatalogosGrpc.CatalogosGrpcClient> _mockCliente;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly CatalogosGrpcClient _cliente;

    public CatalogosGrpcClientPruebasUnitarias()
    {
        _mockCliente = new Mock<CatalogosGrpc.CatalogosGrpcClient>();
        _mockLogger = new Mock<ILoggerPort>();
        _cliente = new CatalogosGrpcClient(_mockCliente.Object, _mockLogger.Object);
    }

    #region Constructor

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CatalogosGrpcClient(_mockCliente.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConOpcionesJsonNull_DeberiaUsarOpcionesPorDefecto()
    {
        var cliente = new CatalogosGrpcClient(_mockCliente.Object, _mockLogger.Object, null);
        Assert.NotNull(cliente);
    }

    #endregion

    #region PrecargarCatalogosAsync

    [Fact]
    public async Task PrecargarCatalogosAsync_ConRespuestaExitosa_DeberiaRetornarPrecargaCatalogosRespuesta()
    {
        var fechaPrecarga = DateTime.UtcNow;
        var respuesta = new PrecargarRespuesta
        {
            Exito = true,
            Mensaje = "OK",
            CatalogosActualizados = 5,
            FechaPrecarga = fechaPrecarga.ToString("O")
        };
        respuesta.Catalogos.Add("ESTADOS");

        _mockCliente
            .Setup(c => c.PrecargarCatalogosAsync(
                It.IsAny<PrecargarSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<PrecargarRespuesta>(
                Task.FromResult(respuesta),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.PrecargarCatalogosAsync();

        Assert.True(resultado.Exito);
        Assert.Equal("OK", resultado.Mensaje);
        Assert.Equal(5, resultado.CatalogosActualizados);
        Assert.Single(resultado.Catalogos);
    }

    [Fact]
    public async Task PrecargarCatalogosAsync_ConRpcException_DeberiaLoggearYPropagar()
    {
        var rpcEx = new RpcException(new Status(StatusCode.Unavailable, "Servicio no disponible"));

        _mockCliente
            .Setup(c => c.PrecargarCatalogosAsync(
                It.IsAny<PrecargarSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<PrecargarRespuesta>(
                Task.FromException<PrecargarRespuesta>(rpcEx),
                Task.FromResult(new Metadata()),
                () => rpcEx.Status,
                () => new Metadata(),
                () => { }));

        await Assert.ThrowsAsync<RpcException>(() => _cliente.PrecargarCatalogosAsync());

        _mockLogger.Verify(
            l => l.Error(
                "Error gRPC al precargar catalogos",
                It.Is<Exception>(e => e == rpcEx),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Status"))),
            Times.Once);
    }

    #endregion

    #region ObtenerCatalogoAsync (sin genérico)

    [Fact]
    public async Task ObtenerCatalogoAsync_ConRespuestaExitosa_DeberiaRetornarCatalogoRespuestaDto()
    {
        const string tipoCatalogo = "provincias";
        const string datosJson = "[{\"id\":1,\"nombre\":\"Pichincha\"}]";
        var respuesta = new CatalogoRespuesta
        {
            Exito = true,
            Mensaje = "OK",
            DatosJson = datosJson,
            TotalRegistros = 1
        };

        _mockCliente
            .Setup(c => c.ObtenerCatalogoAsync(
                It.Is<ObtenerCatalogoSolicitud>(s => s.TipoCatalogo == tipoCatalogo),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<CatalogoRespuesta>(
                Task.FromResult(respuesta),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.ObtenerCatalogoAsync(tipoCatalogo);

        Assert.True(resultado.Exito);
        Assert.Equal(datosJson, resultado.DatosJson);
        Assert.Equal(1, resultado.TotalRegistros);
    }

    #endregion

    #region ObtenerCatalogoAsync<T>

    [Fact]
    public async Task ObtenerCatalogoAsyncGenerico_ConJsonValido_DeberiaDeserializarYRetornarDatos()
    {
        const string tipoCatalogo = "generos";
        var datosEsperados = new List<ItemCatalogoDto> { new ItemCatalogoDto(1, "Masculino") };
        var datosJson = JsonSerializer.Serialize(datosEsperados);

        var respuesta = new CatalogoRespuesta
        {
            Exito = true,
            Mensaje = "OK",
            DatosJson = datosJson,
            TotalRegistros = 1
        };

        _mockCliente
            .Setup(c => c.ObtenerCatalogoAsync(
                It.IsAny<ObtenerCatalogoSolicitud>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<CatalogoRespuesta>(
                Task.FromResult(respuesta),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.ObtenerCatalogoAsync<List<ItemCatalogoDto>>(tipoCatalogo);

        Assert.True(resultado.Exito);
        Assert.NotNull(resultado.Datos);
        Assert.Single(resultado.Datos!);
        Assert.Equal(1, resultado.Datos![0].Id);
        Assert.Equal("Masculino", resultado.Datos[0].Nombre);
    }

    #endregion

    #region Delegados (ObtenerProvinciasAsync, etc.)

    [Fact]
    public async Task ObtenerProvinciasAsync_DeberiaLlamarObtenerCatalogoAsyncConTipoProvincias()
    {
        var respuesta = new CatalogoRespuesta
        {
            Exito = true,
            DatosJson = "[]",
            TotalRegistros = 0
        };

        _mockCliente
            .Setup(c => c.ObtenerCatalogoAsync(
                It.Is<ObtenerCatalogoSolicitud>(s => s.TipoCatalogo == "provincias"),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new AsyncUnaryCall<CatalogoRespuesta>(
                Task.FromResult(respuesta),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { }));

        var resultado = await _cliente.ObtenerProvinciasAsync<List<ItemCatalogoDto>>();

        Assert.True(resultado.Exito);
        _mockCliente.Verify(
            c => c.ObtenerCatalogoAsync(
                It.Is<ObtenerCatalogoSolicitud>(s => s.TipoCatalogo == "provincias"),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion
}

/// <summary>
/// DTO simple para deserializar items de catálogo en pruebas.
/// </summary>
internal record ItemCatalogoDto(int Id, string Nombre);
