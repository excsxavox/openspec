using Grpc.Core;
using Microsoft.Extensions.Configuration;
using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.Puertos;
using Reportes.Infraestructura.Exportacion.Excel;
using Reportes.Infraestructura.Servicios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Grpc.VentasIncentivosPuntos;
using SaludSa.Compartido.Logging.Abstractions;
using System.Text.Json;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ExportarResumenIncentivosPuntosServicio"/>.
/// </summary>
public class ExportarResumenIncentivosPuntosServicioPruebasUnitarias
{
    private static readonly IReadOnlyList<PerfilIncentivoExportacionEntrada> PerfilesPruebaExportacion =
        new List<PerfilIncentivoExportacionEntrada>
        {
            new()
            {
                IdPerfil = Guid.Parse("3fa85f64-5717-4562-b3fc-2c963f66afa6"),
                CodigoPerfil = "VENDEDOR"
            }
        };

    private static IResolverTextoPerfilFiltrosCabeceraIncentivosServicio CrearMockResolverPerfilCabecera()
    {
        var mock = new Mock<IResolverTextoPerfilFiltrosCabeceraIncentivosServicio>();
        mock.Setup(r => r.ResolverTextoParaCabeceraAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string? codigo, CancellationToken _) => codigo);
        return mock.Object;
    }

    private static IUsuariosGrpcClient CrearMockUsuariosGrpc()
    {
        var mock = new Mock<IUsuariosGrpcClient>();
        mock.Setup(u => u.ObtenerLugarPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) =>
                new LugarRespuestaDto(id, Guid.Empty, Guid.Empty, null, string.Empty, "Lugar " + id.ToString("N")[..8], true, null));
        return mock.Object;
    }

    private static ExportarResumenIncentivosPuntosServicio CrearServicio(
        IVentasIncentivosPuntosGrpcClient? grpc = null,
        ExcelReporteBuilder? excel = null,
        IObtenerDatosSponsorParaReporteServicio? sponsor = null,
        ILoggerPort? logger = null,
        IUsuariosGrpcClient? usuariosGrpc = null)
    {
        var mockBlob = new Mock<IBlobStorageGrpcClient>();
        var mockConfig = new Mock<IConfiguration>();
        mockConfig.Setup(c => c["Exportacion:LogoUrlIzquierdo"]).Returns((string?)null);
        var builder = excel ?? new ExcelReporteBuilder(null, mockBlob.Object, mockConfig.Object);
        var mockGrpc = grpc ?? new Mock<IVentasIncentivosPuntosGrpcClient>().Object;
        var mockSponsor = sponsor ?? new Mock<IObtenerDatosSponsorParaReporteServicio>().Object;
        var mockLogger = logger ?? new Mock<ILoggerPort>().Object;
        var mockUsuarios = usuariosGrpc ?? CrearMockUsuariosGrpc();
        return new ExportarResumenIncentivosPuntosServicio(
            mockGrpc,
            builder,
            mockSponsor,
            CrearMockResolverPerfilCabecera(),
            mockUsuarios,
            mockLogger);
    }

    private static ExportarReporteRequest CrearRequestConCompania(JsonElement? filtrosPersonalizados = null)
    {
        var filtros = filtrosPersonalizados ?? JsonSerializer.SerializeToElement(new Dictionary<string, object?>
        {
            ["companiaId"] = "1",
            ["fechaInicio"] = "2024-01-01",
            ["fechaFin"] = "2024-01-31"
        });
        return new ExportarReporteRequest(
            ExportType.Excel,
            "Resumen",
            "rpt.xlsx",
            filtros,
            null,
            null,
            PerfilesPruebaExportacion);
    }

    [Fact]
    public void Constructor_ConGrpcNull_DeberiaLanzarArgumentNullException()
    {
        var mockBlob = new Mock<IBlobStorageGrpcClient>();
        var mockConfig = new Mock<IConfiguration>();
        mockConfig.Setup(c => c["Exportacion:LogoUrlIzquierdo"]).Returns((string?)null);
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, mockConfig.Object);
        var mockSponsor = new Mock<IObtenerDatosSponsorParaReporteServicio>().Object;
        var mockLogger = new Mock<ILoggerPort>().Object;
        var mockUsuarios = CrearMockUsuariosGrpc();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ExportarResumenIncentivosPuntosServicio(null!, builder, mockSponsor, CrearMockResolverPerfilCabecera(), mockUsuarios, mockLogger));

        Assert.Equal("ventasIncentivosPuntosGrpc", ex.ParamName);
    }

    [Fact]
    public async Task ExportarAsync_ConCompaniaFaltante_DeberiaLanzarArgumentException()
    {
        var servicio = CrearServicio(new VentasIncentivosPuntosGrpcClientStub());
        var filtros = JsonSerializer.SerializeToElement(new Dictionary<string, object?>());
        var request = new ExportarReporteRequest(ExportType.Excel, "", "", filtros);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            servicio.ExportarAsync(request, CancellationToken.None));
    }

    [Fact]
    public async Task ExportarAsync_ConGrpcQueFallaAlEsperarTarea_DeberiaLanzarErrorOperacionException()
    {
        var mockGrpc = new Mock<IVentasIncentivosPuntosGrpcClient>();
        mockGrpc
            .Setup(g => g.ConsultarResumenPorMesParaExportacionAsync(
                It.IsAny<IncentivosPuntosExportacionSolicitud>(),
                It.IsAny<Metadata?>(),
                It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromException<IncentivosPuntosExportacionRespuesta>(
                new NotSupportedException("Cliente gRPC de Ventas no configurado.")));

        var mockLogger = new Mock<ILoggerPort>();
        var servicio = CrearServicio(mockGrpc.Object, logger: mockLogger.Object);
        var request = CrearRequestConCompania();

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            servicio.ExportarAsync(request, CancellationToken.None));

        Assert.IsType<NotSupportedException>(ex.InnerException);
        mockLogger.Verify(
            l => l.Error("Exportación resumen incentivos por puntos: cliente gRPC no configurado", It.IsAny<NotSupportedException>()),
            Times.Once);
    }

    [Fact]
    public async Task ExportarAsync_ConRespuestaVacia_DeberiaRetornarBytes()
    {
        var mockGrpc = new Mock<IVentasIncentivosPuntosGrpcClient>();
        mockGrpc
            .Setup(g => g.ConsultarResumenPorMesParaExportacionAsync(
                It.IsAny<IncentivosPuntosExportacionSolicitud>(),
                It.IsAny<Metadata?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new IncentivosPuntosExportacionRespuesta { DatosJson = "[]" });

        var mockBlob = new Mock<IBlobStorageGrpcClient>();
        var mockConfig = new Mock<IConfiguration>();
        mockConfig.Setup(c => c["Exportacion:LogoUrlIzquierdo"]).Returns((string?)null);
        var excel = new ExcelReporteBuilder(null, mockBlob.Object, mockConfig.Object);
        var servicio = CrearServicio(mockGrpc.Object, excel);
        var request = CrearRequestConCompania();

        var (bytes, total) = await servicio.ExportarAsync(request, CancellationToken.None);

        Assert.True(bytes.Length > 0);
        Assert.Equal(0, total);
    }
}
