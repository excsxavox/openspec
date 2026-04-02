using Moq;
using Reportes.Aplicacion.Puertos;
using Reportes.Infraestructura.Servicios;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerDatosSponsorParaReporteServicio"/>.
/// </summary>
public class ObtenerDatosSponsorParaReporteServicioPruebasUnitarias
{
    private readonly Mock<IUsuariosGrpcClient> _mockUsuariosGrpcClient;
    private readonly Mock<IBlobStorageGrpcClient> _mockBlobStorageGrpcClient;
    private readonly Mock<INombreSponsorServicio> _mockNombreSponsorServicio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ObtenerDatosSponsorParaReporteServicio _servicio;

    public ObtenerDatosSponsorParaReporteServicioPruebasUnitarias()
    {
        _mockUsuariosGrpcClient = new Mock<IUsuariosGrpcClient>();
        _mockBlobStorageGrpcClient = new Mock<IBlobStorageGrpcClient>();
        _mockNombreSponsorServicio = new Mock<INombreSponsorServicio>();
        _mockLogger = new Mock<ILoggerPort>();
        _servicio = new ObtenerDatosSponsorParaReporteServicio(
            _mockUsuariosGrpcClient.Object,
            _mockBlobStorageGrpcClient.Object,
            _mockNombreSponsorServicio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConUsuariosGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerDatosSponsorParaReporteServicio(
                null!,
                _mockBlobStorageGrpcClient.Object,
                _mockNombreSponsorServicio.Object,
                _mockLogger.Object));

        Assert.Equal("usuariosGrpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConBlobStorageGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerDatosSponsorParaReporteServicio(
                _mockUsuariosGrpcClient.Object,
                null!,
                _mockNombreSponsorServicio.Object,
                _mockLogger.Object));

        Assert.Equal("blobStorageGrpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConNombreSponsorServicioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerDatosSponsorParaReporteServicio(
                _mockUsuariosGrpcClient.Object,
                _mockBlobStorageGrpcClient.Object,
                null!,
                _mockLogger.Object));

        Assert.Equal("nombreSponsorServicio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerDatosSponsorParaReporteServicio(
                _mockUsuariosGrpcClient.Object,
                _mockBlobStorageGrpcClient.Object,
                _mockNombreSponsorServicio.Object,
                null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerNombreYLogoAsync_ConSponsorIdNull_DeberiaRetornarResultadoVacio()
    {
        var resultado = await _servicio.ObtenerNombreYLogoAsync(null, CancellationToken.None);

        Assert.Null(resultado.NombreCompania);
        Assert.Null(resultado.LogoBytes);
    }

    [Fact]
    public async Task ObtenerNombreYLogoAsync_ConSponsorIdVacio_DeberiaRetornarResultadoVacio()
    {
        var resultado = await _servicio.ObtenerNombreYLogoAsync("", CancellationToken.None);

        Assert.Null(resultado.NombreCompania);
        Assert.Null(resultado.LogoBytes);
    }

    [Fact]
    public async Task ObtenerNombreYLogoAsync_ConGuidNoEncontrado_DeberiaRetornarResultadoVacio()
    {
        var guid = Guid.NewGuid();
        _mockUsuariosGrpcClient
            .Setup(c => c.ObtenerIdAffinityPorCompaniaAsync(guid, It.IsAny<CancellationToken>()))
            .ReturnsAsync((0, false, null, null, null, null));

        var resultado = await _servicio.ObtenerNombreYLogoAsync(guid.ToString(), CancellationToken.None);

        Assert.Null(resultado.NombreCompania);
        Assert.Null(resultado.LogoBytes);
    }

    [Fact]
    public async Task ObtenerNombreYLogoAsync_ConExcepcionEnGrpc_DeberiaRetornarResultadoVacioYRegistrarError()
    {
        var guid = Guid.NewGuid();
        var excepcion = new InvalidOperationException("Error gRPC");

        _mockUsuariosGrpcClient
            .Setup(c => c.ObtenerIdAffinityPorCompaniaAsync(guid, It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var resultado = await _servicio.ObtenerNombreYLogoAsync(guid.ToString(), CancellationToken.None);

        Assert.Null(resultado.NombreCompania);
        Assert.Null(resultado.LogoBytes);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains(guid.ToString())),
                excepcion),
            Times.Once);
    }
}
