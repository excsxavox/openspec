using Grpc.Core;
using Microsoft.Extensions.Configuration;
using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Infraestructura.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Infraestructura.Certificado.Ventas;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Certificado.Ventas;

/// <summary>
/// Pruebas unitarias para <see cref="ExportarPagosFichaClientePdfCasoDeUso"/>.
/// </summary>
public class ExportarPagosFichaClientePdfCasoDeUsoPruebasUnitarias
{
    private const string ClaveLogo = "Exportacion:LogoUrlIzquierdo";

    /// <summary>
    /// URL de blob Azure válida (mismo patrón que appsettings) para extraer contenedor y nombre.
    /// </summary>
    private const string UrlLogoBlobValida =
        "https://stblobnexsadev.blob.core.windows.net/imagenes/ImagenesCertificados/NexsaLogoV1.png";

    [Fact]
    public void Constructor_ConConsultarPagosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => new ExportarPagosFichaClientePdfCasoDeUso(
            null!,
            Mock.Of<IServicioPdf>(),
            new ConfigurationBuilder().Build(),
            Mock.Of<IBlobStorageGrpcClient>(),
            Mock.Of<ILoggerPort>()));

        Assert.Equal("consultarPagosInstalmentos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioPdfNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => new ExportarPagosFichaClientePdfCasoDeUso(
            Mock.Of<IConsultarPagosInstalmentosCasoDeUso>(),
            null!,
            new ConfigurationBuilder().Build(),
            Mock.Of<IBlobStorageGrpcClient>(),
            Mock.Of<ILoggerPort>()));

        Assert.Equal("servicioPdf", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConfigurationNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => new ExportarPagosFichaClientePdfCasoDeUso(
            Mock.Of<IConsultarPagosInstalmentosCasoDeUso>(),
            Mock.Of<IServicioPdf>(),
            null!,
            Mock.Of<IBlobStorageGrpcClient>(),
            Mock.Of<ILoggerPort>()));

        Assert.Equal("configuration", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConBlobStorageGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => new ExportarPagosFichaClientePdfCasoDeUso(
            Mock.Of<IConsultarPagosInstalmentosCasoDeUso>(),
            Mock.Of<IServicioPdf>(),
            new ConfigurationBuilder().Build(),
            null!,
            Mock.Of<ILoggerPort>()));

        Assert.Equal("blobStorageGrpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => new ExportarPagosFichaClientePdfCasoDeUso(
            Mock.Of<IConsultarPagosInstalmentosCasoDeUso>(),
            Mock.Of<IServicioPdf>(),
            new ConfigurationBuilder().Build(),
            Mock.Of<IBlobStorageGrpcClient>(),
            null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_SinPagos_DeberiaRetornarNull()
    {
        var mockConsultar = new Mock<IConsultarPagosInstalmentosCasoDeUso>();
        mockConsultar
            .Setup(c => c.EjecutarAsync(It.IsAny<ConsultarPagosInstalmentosRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConsultarPagosInstalmentosResponse(Pagos: null));

        var sut = CrearSut(mockConsultar.Object);

        var resultado = await sut.EjecutarAsync(99L, CancellationToken.None);

        Assert.Null(resultado);
    }

    private static ExportarPagosFichaClientePdfCasoDeUso CrearSut(
        IConsultarPagosInstalmentosCasoDeUso consultar,
        IConfiguration? configuration = null,
        IBlobStorageGrpcClient? blob = null,
        IServicioPdf? pdf = null,
        ILoggerPort? logger = null)
    {
        configuration ??= new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            [ClaveLogo] = UrlLogoBlobValida
        }).Build();
        blob ??= Mock.Of<IBlobStorageGrpcClient>();
        pdf ??= Mock.Of<IServicioPdf>();
        logger ??= Mock.Of<ILoggerPort>();
        return new ExportarPagosFichaClientePdfCasoDeUso(consultar, pdf, configuration, blob, logger);
    }

    [Fact]
    public async Task EjecutarAsync_SinLogoEnConfiguracion_DeberiaLanzarErrorOperacionException()
    {
        var mockConsultar = new Mock<IConsultarPagosInstalmentosCasoDeUso>();
        mockConsultar
            .Setup(c => c.EjecutarAsync(It.IsAny<ConsultarPagosInstalmentosRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConsultarPagosInstalmentosResponse(CrearPagosMinimos()));

        var config = new ConfigurationBuilder().AddInMemoryCollection(Array.Empty<KeyValuePair<string, string?>>()).Build();
        var sut = new ExportarPagosFichaClientePdfCasoDeUso(
            mockConsultar.Object,
            Mock.Of<IServicioPdf>(),
            config,
            Mock.Of<IBlobStorageGrpcClient>(),
            Mock.Of<ILoggerPort>());

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() => sut.EjecutarAsync(1L, CancellationToken.None));

        Assert.Contains(ClaveLogo, ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task EjecutarAsync_UrlLogoNoEsBlobAzure_DeberiaLanzarErrorOperacionException()
    {
        var mockConsultar = new Mock<IConsultarPagosInstalmentosCasoDeUso>();
        mockConsultar
            .Setup(c => c.EjecutarAsync(It.IsAny<ConsultarPagosInstalmentosRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConsultarPagosInstalmentosResponse(CrearPagosMinimos()));

        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            [ClaveLogo] = "https://cdn.ejemplo.com/logo.png"
        }).Build();

        var sut = new ExportarPagosFichaClientePdfCasoDeUso(
            mockConsultar.Object,
            Mock.Of<IServicioPdf>(),
            config,
            Mock.Of<IBlobStorageGrpcClient>(),
            Mock.Of<ILoggerPort>());

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() => sut.EjecutarAsync(1L, CancellationToken.None));

        Assert.Contains("URL del logo", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task EjecutarAsync_BlobVacio_DeberiaLanzarErrorOperacionException()
    {
        var mockConsultar = new Mock<IConsultarPagosInstalmentosCasoDeUso>();
        mockConsultar
            .Setup(c => c.EjecutarAsync(It.IsAny<ConsultarPagosInstalmentosRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConsultarPagosInstalmentosResponse(CrearPagosMinimos()));

        var mockBlob = new Mock<IBlobStorageGrpcClient>();
        mockBlob
            .Setup(b => b.ObtenerBlobAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<byte>());

        var sut = CrearSut(mockConsultar.Object, blob: mockBlob.Object);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() => sut.EjecutarAsync(1L, CancellationToken.None));

        Assert.Contains("vacío", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_BlobNull_DeberiaLanzarErrorOperacionException()
    {
        var mockConsultar = new Mock<IConsultarPagosInstalmentosCasoDeUso>();
        mockConsultar
            .Setup(c => c.EjecutarAsync(It.IsAny<ConsultarPagosInstalmentosRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConsultarPagosInstalmentosResponse(CrearPagosMinimos()));

        var mockBlob = new Mock<IBlobStorageGrpcClient>();
        mockBlob
            .Setup(b => b.ObtenerBlobAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((byte[]?)null);

        var sut = CrearSut(mockConsultar.Object, blob: mockBlob.Object);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() => sut.EjecutarAsync(1L, CancellationToken.None));

        Assert.Contains("vacío", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_RpcExceptionEnBlob_DeberiaLanzarErrorOperacionException()
    {
        var mockConsultar = new Mock<IConsultarPagosInstalmentosCasoDeUso>();
        mockConsultar
            .Setup(c => c.EjecutarAsync(It.IsAny<ConsultarPagosInstalmentosRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConsultarPagosInstalmentosResponse(CrearPagosMinimos()));

        var mockBlob = new Mock<IBlobStorageGrpcClient>();
        mockBlob
            .Setup(b => b.ObtenerBlobAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RpcException(new Status(StatusCode.Unavailable, "sin conexion")));

        var mockLogger = new Mock<ILoggerPort>();
        var sut = CrearSut(mockConsultar.Object, blob: mockBlob.Object, logger: mockLogger.Object);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() => sut.EjecutarAsync(1L, CancellationToken.None));

        Assert.Contains("gRPC", ex.Message, StringComparison.Ordinal);
        mockLogger.Verify(
            l => l.Error(It.IsAny<string>(), It.IsAny<RpcException>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ErrorGenericoAlLeerBlob_DeberiaLanzarErrorOperacionException()
    {
        var mockConsultar = new Mock<IConsultarPagosInstalmentosCasoDeUso>();
        mockConsultar
            .Setup(c => c.EjecutarAsync(It.IsAny<ConsultarPagosInstalmentosRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConsultarPagosInstalmentosResponse(CrearPagosMinimos()));

        var mockBlob = new Mock<IBlobStorageGrpcClient>();
        mockBlob
            .Setup(b => b.ObtenerBlobAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("fallo inesperado"));

        var mockLogger = new Mock<ILoggerPort>();
        var sut = CrearSut(mockConsultar.Object, blob: mockBlob.Object, logger: mockLogger.Object);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() => sut.EjecutarAsync(1L, CancellationToken.None));

        Assert.Contains("logo", ex.Message, StringComparison.OrdinalIgnoreCase);
        mockLogger.Verify(
            l => l.Error(It.IsAny<string>(), It.IsAny<InvalidOperationException>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConDatosValidos_DeberiaRetornarPdfYNombreArchivoYHtmlConTituloCentrado()
    {
        const long idContrato = 42L;
        var mockConsultar = new Mock<IConsultarPagosInstalmentosCasoDeUso>();
        mockConsultar
            .Setup(c => c.EjecutarAsync(It.IsAny<ConsultarPagosInstalmentosRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConsultarPagosInstalmentosResponse(CrearPagosMinimos()));

        var pngMinimo = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        var mockBlob = new Mock<IBlobStorageGrpcClient>();
        mockBlob
            .Setup(b => b.ObtenerBlobAsync(
                "imagenes",
                "ImagenesCertificados/NexsaLogoV1.png",
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(pngMinimo);

        string? htmlCapturado = null;
        var mockPdf = new Mock<IServicioPdf>();
        mockPdf
            .Setup(p => p.ConvertirHtmlAPdfAsync(
                It.IsAny<List<string>>(),
                null,
                It.IsAny<CancellationToken>()))
            .Callback<List<string>, OpcionesPdf?, CancellationToken>((plantillas, _, _) =>
            {
                htmlCapturado = plantillas[0];
            })
            .ReturnsAsync(new byte[] { 0x25, 0x50, 0x44, 0x46 });

        var sut = CrearSut(mockConsultar.Object, blob: mockBlob.Object, pdf: mockPdf.Object);

        var resultado = await sut.EjecutarAsync(idContrato, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal($"pagos-ficha-cliente-{idContrato}.pdf", resultado.NombreArchivo);
        Assert.NotNull(resultado.Contenido);
        Assert.NotNull(htmlCapturado);
        var html = htmlCapturado;
        Assert.Contains("Historial de pagos y próximo pago", html, StringComparison.Ordinal);
        Assert.Contains("text-align:center", html, StringComparison.Ordinal);
        Assert.Contains("#00338D", html, StringComparison.Ordinal);
        Assert.Contains("data:image/png;base64,", html, StringComparison.Ordinal);
        mockPdf.Verify(
            p => p.ConvertirHtmlAPdfAsync(
                It.Is<List<string>>(l => l.Count == 1 && l[0].Contains("pagos-ficha-pdf", StringComparison.Ordinal)),
                null,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static PagosInstalmentosDto CrearPagosMinimos() =>
        new()
        {
            Total = 100m,
            TotalPaid = 50m,
            TotalCreditNote = 0m,
            Installments = new List<InstalmentoDto>
            {
                new()
                {
                    PaymentInstallmentNumber = 1,
                    DateToPay = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc),
                    DatePaid = null,
                    InstallmentAmount = 100m,
                    InstallmentStatusName = "Pendiente"
                }
            }
        };
}
