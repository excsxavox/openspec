using Grpc.Core;
using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Requerimientos.Infraestructura.Servicios;

namespace SaludSa.Requerimientos.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ObtencionDatosEmpresaServicio"/>.
/// </summary>
public class ObtencionDatosEmpresaServicioPruebasUnitarias
{
    #region Constructor

    [Fact]
    public void Constructor_ConUsuariosGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var mockLogger = new Mock<ILoggerPort>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosEmpresaServicio(null!, mockLogger.Object));

        Assert.Equal("usuariosGrpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var mockGrpc = new Mock<IUsuariosGrpcClient>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosEmpresaServicio(mockGrpc.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    #endregion

    #region ObtenerIdAffinityAsync - Éxito

    [Fact]
    public async Task ObtenerIdAffinityAsync_ConIdAffinityEncontrado_DeberiaRetornarValor()
    {
        var idTenant = Guid.NewGuid();
        const int idAffinityEsperado = 42;
        var mockGrpc = new Mock<IUsuariosGrpcClient>();
        var mockLogger = new Mock<ILoggerPort>();
        mockGrpc
            .Setup(g => g.ObtenerIdAffinityPorCompaniaAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync((idAffinityEsperado, true, "Compania", "http://logo", (string?)null, (Guid?)null));

        var sut = new ObtencionDatosEmpresaServicio(mockGrpc.Object, mockLogger.Object);

        var resultado = await sut.ObtenerIdAffinityAsync(idTenant);

        Assert.Equal(idAffinityEsperado, resultado);
        mockGrpc.Verify(
            g => g.ObtenerIdAffinityPorCompaniaAsync(idTenant, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion

    #region ObtenerIdAffinityAsync - No encontrado

    [Fact]
    public async Task ObtenerIdAffinityAsync_ConEncontradoFalse_DeberiaLanzarInvalidOperationException()
    {
        var idTenant = Guid.NewGuid();
        var mockGrpc = new Mock<IUsuariosGrpcClient>();
        var mockLogger = new Mock<ILoggerPort>();
        mockGrpc
            .Setup(g => g.ObtenerIdAffinityPorCompaniaAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync((null, false, (string?)null, (string?)null, (string?)null, (Guid?)null));

        var sut = new ObtencionDatosEmpresaServicio(mockGrpc.Object, mockLogger.Object);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sut.ObtenerIdAffinityAsync(idTenant));

        Assert.Contains(idTenant.ToString(), ex.Message);
        Assert.Contains("IdAffinity", ex.Message);
    }

    [Fact]
    public async Task ObtenerIdAffinityAsync_ConIdAffinityNull_DeberiaLanzarInvalidOperationException()
    {
        var idTenant = Guid.NewGuid();
        var mockGrpc = new Mock<IUsuariosGrpcClient>();
        var mockLogger = new Mock<ILoggerPort>();
        mockGrpc
            .Setup(g => g.ObtenerIdAffinityPorCompaniaAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync((null, true, "Compania", (string?)null, (string?)null, (Guid?)null));

        var sut = new ObtencionDatosEmpresaServicio(mockGrpc.Object, mockLogger.Object);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sut.ObtenerIdAffinityAsync(idTenant));

        Assert.Contains("IdAffinity", ex.Message);
    }

    #endregion

    #region ObtenerIdAffinityAsync - RpcException

    [Fact]
    public async Task ObtenerIdAffinityAsync_ConRpcExceptionNotFound_DeberiaRegistrarErrorYLanzarInvalidOperationException()
    {
        var idTenant = Guid.NewGuid();
        var rpcEx = new RpcException(new Status(StatusCode.NotFound, "No encontrado"));
        var mockGrpc = new Mock<IUsuariosGrpcClient>();
        var mockLogger = new Mock<ILoggerPort>();
        mockGrpc
            .Setup(g => g.ObtenerIdAffinityPorCompaniaAsync(idTenant, It.IsAny<CancellationToken>()))
            .ThrowsAsync(rpcEx);

        var sut = new ObtencionDatosEmpresaServicio(mockGrpc.Object, mockLogger.Object);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sut.ObtenerIdAffinityAsync(idTenant));

        Assert.Same(rpcEx, ex.InnerException);
        mockLogger.Verify(
            l => l.Error("Error gRPC al obtener IdAffinity desde CompaniaNegocio", rpcEx),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerIdAffinityAsync_ConRpcExceptionUnavailable_DeberiaRegistrarErrorYLanzarInvalidOperationException()
    {
        var idTenant = Guid.NewGuid();
        var rpcEx = new RpcException(new Status(StatusCode.Unavailable, "No disponible"));
        var mockGrpc = new Mock<IUsuariosGrpcClient>();
        var mockLogger = new Mock<ILoggerPort>();
        mockGrpc
            .Setup(g => g.ObtenerIdAffinityPorCompaniaAsync(idTenant, It.IsAny<CancellationToken>()))
            .ThrowsAsync(rpcEx);

        var sut = new ObtencionDatosEmpresaServicio(mockGrpc.Object, mockLogger.Object);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sut.ObtenerIdAffinityAsync(idTenant));

        Assert.Same(rpcEx, ex.InnerException);
        mockLogger.Verify(
            l => l.Error("Error gRPC al obtener IdAffinity desde CompaniaNegocio", rpcEx),
            Times.Once);
    }

    #endregion
}
