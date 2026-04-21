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
using SaludSa.Compartido.Grpc.VentasIncentivosReporte;
using SaludSa.Compartido.Logging.Abstractions;
using System.Text.Json;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ExportarResumenIncentivosVentasMensualServicio"/>.
/// </summary>
public class ExportarResumenIncentivosVentasMensualServicioPruebasUnitarias
{
    private static readonly IReadOnlyList<PerfilIncentivoExportacionEntrada> PerfilesPruebaExportacion =
        new List<PerfilIncentivoExportacionEntrada>
        {
            new()
            {
                IdPerfil = Guid.Parse("3fa85f64-5717-4562-b3fc-2c963f66afa6"),
                CodigoPerfil = "GERENTE"
            }
        };

    private static ExportarResumenIncentivosVentasMensualServicio CrearServicio(
        IVentasIncentivosReporteGrpcClient? grpc = null,
        IUsuariosGrpcClient? usuariosGrpc = null,
        ExcelReporteBuilder? excel = null,
        IObtenerDatosSponsorParaReporteServicio? sponsor = null,
        ILoggerPort? logger = null)
    {
        var mockBlob = new Mock<IBlobStorageGrpcClient>();
        var mockConfig = new Mock<IConfiguration>();
        mockConfig.Setup(c => c["Exportacion:LogoUrlIzquierdo"]).Returns((string?)null);
        var builder = excel ?? new ExcelReporteBuilder(null, mockBlob.Object, mockConfig.Object);
        var mockGrpc = grpc ?? new Mock<IVentasIncentivosReporteGrpcClient>().Object;
        var mockUsuarios = usuariosGrpc ?? new Mock<IUsuariosGrpcClient>().Object;
        var mockSponsor = sponsor ?? new Mock<IObtenerDatosSponsorParaReporteServicio>().Object;
        var mockLogger = logger ?? new Mock<ILoggerPort>().Object;
        return new ExportarResumenIncentivosVentasMensualServicio(
            mockGrpc,
            mockUsuarios,
            builder,
            mockSponsor,
            mockLogger);
    }

    private static ExportarReporteRequest CrearRequestVentasMensual(JsonElement? filtrosPersonalizados = null)
    {
        var filtros = filtrosPersonalizados ?? JsonSerializer.SerializeToElement(new Dictionary<string, object?>
        {
            ["idCompania"] = "11111111-1111-1111-1111-111111111111",
            ["fechaInicio"] = "2024-03-01",
            ["fechaFin"] = "2024-03-31",
            ["codigoPerfil"] = "EJEMPLO"
        });
        return new ExportarReporteRequest(
            ExportType.Excel,
            "Resumen ventas",
            "rpt.xlsx",
            filtros,
            null,
            null,
            PerfilesPruebaExportacion);
    }

    [Fact]
    public void Constructor_ConVentasGrpcOUsuariosGrpcNull_DeberiaLanzarArgumentNullException()
    {
        var mockBlob = new Mock<IBlobStorageGrpcClient>();
        var mockConfig = new Mock<IConfiguration>();
        mockConfig.Setup(c => c["Exportacion:LogoUrlIzquierdo"]).Returns((string?)null);
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, mockConfig.Object);
        var mockSponsor = new Mock<IObtenerDatosSponsorParaReporteServicio>().Object;
        var mockLogger = new Mock<ILoggerPort>().Object;
        var mockUsuarios = new Mock<IUsuariosGrpcClient>().Object;
        var mockGrpc = new Mock<IVentasIncentivosReporteGrpcClient>().Object;

        var exVentas = Assert.Throws<ArgumentNullException>(() =>
            new ExportarResumenIncentivosVentasMensualServicio(null!, mockUsuarios, builder, mockSponsor, mockLogger));
        Assert.Equal("ventasGrpc", exVentas.ParamName);

        var exUsuarios = Assert.Throws<ArgumentNullException>(() =>
            new ExportarResumenIncentivosVentasMensualServicio(mockGrpc, null!, builder, mockSponsor, mockLogger));
        Assert.Equal("usuariosGrpc", exUsuarios.ParamName);
    }

    [Fact]
    public async Task ExportarAsync_ConIdCompaniaFaltante_DeberiaLanzarArgumentException()
    {
        var servicio = CrearServicio(new VentasIncentivosReporteGrpcClientStub());
        var filtros = JsonSerializer.SerializeToElement(new Dictionary<string, object?>
        {
            ["fechaInicio"] = "2024-03-01",
            ["fechaFin"] = "2024-03-31"
        });
        var request = new ExportarReporteRequest(ExportType.Excel, "", "", filtros);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            servicio.ExportarAsync(request, CancellationToken.None));
    }

    [Fact]
    public async Task ExportarAsync_ConGrpcStub_DeberiaLanzarErrorOperacionException()
    {
        var servicio = CrearServicio(new VentasIncentivosReporteGrpcClientStub());
        var request = CrearRequestVentasMensual();

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            servicio.ExportarAsync(request, CancellationToken.None));

        Assert.IsType<NotSupportedException>(ex.InnerException);
    }

    [Fact]
    public async Task ExportarAsync_ConRespuestaJsonVacia_DeberiaRetornarBytesYTotalCero()
    {
        var mockGrpc = new Mock<IVentasIncentivosReporteGrpcClient>();
        mockGrpc
            .Setup(g => g.ConsultarResumenIncentivosVentasMensualParaExportacionAsync(
                It.IsAny<string>(),
                It.IsAny<IReadOnlyList<PerfilIncentivoExportacionEntrada>>(),
                It.IsAny<Metadata?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConsultarResumenIncentivosVentasMensualExportacionRespuesta
            {
                DatosJson = "[]",
                FiltrosJson = "{}",
                FechaDesdeIso = "2024-03-01T00:00:00.0000000Z",
                FechaHastaIso = "2024-03-31T00:00:00.0000000Z",
                SponsorId = string.Empty
            });

        var mockBlob = new Mock<IBlobStorageGrpcClient>();
        var mockConfig = new Mock<IConfiguration>();
        mockConfig.Setup(c => c["Exportacion:LogoUrlIzquierdo"]).Returns((string?)null);
        var excel = new ExcelReporteBuilder(null, mockBlob.Object, mockConfig.Object);
        var servicio = CrearServicio(grpc: mockGrpc.Object, excel: excel);
        var request = CrearRequestVentasMensual();

        var (bytes, total) = await servicio.ExportarAsync(request, CancellationToken.None);

        Assert.True(bytes.Length > 0);
        Assert.Equal(0, total);
    }

    [Fact]
    public async Task ExportarAsync_ConDosFilasEnJson_DeberiaRetornarTotalDos()
    {
        const string json = """
            [{"identificacion":"1","nombre":"A","ciudad":"Q","departamento":"D","conPresupuesto":true,"ventasTitularSolo":1,"ventasTitularFamilia":2,"totalVentas":3,"totalComision":10.5},
            {"identificacion":"2","nombre":"B","ciudad":"G","departamento":"D","conPresupuesto":null,"ventasTitularSolo":0,"ventasTitularFamilia":0,"totalVentas":0,"totalComision":0}]
            """;
        var mockGrpc = new Mock<IVentasIncentivosReporteGrpcClient>();
        mockGrpc
            .Setup(g => g.ConsultarResumenIncentivosVentasMensualParaExportacionAsync(
                It.IsAny<string>(),
                It.IsAny<IReadOnlyList<PerfilIncentivoExportacionEntrada>>(),
                It.IsAny<Metadata?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConsultarResumenIncentivosVentasMensualExportacionRespuesta
            {
                DatosJson = json,
                FiltrosJson = """{"Id compañía":"11111111-1111-1111-1111-111111111111"}""",
                FechaDesdeIso = "2024-03-01T00:00:00.0000000Z",
                FechaHastaIso = "2024-03-31T00:00:00.0000000Z",
                SponsorId = string.Empty
            });

        var mockBlob = new Mock<IBlobStorageGrpcClient>();
        var mockConfig = new Mock<IConfiguration>();
        mockConfig.Setup(c => c["Exportacion:LogoUrlIzquierdo"]).Returns((string?)null);
        var excel = new ExcelReporteBuilder(null, mockBlob.Object, mockConfig.Object);
        var servicio = CrearServicio(grpc: mockGrpc.Object, excel: excel);
        var request = CrearRequestVentasMensual();

        var (bytes, total) = await servicio.ExportarAsync(request, CancellationToken.None);

        Assert.True(bytes.Length > 0);
        Assert.Equal(2, total);
    }

    [Fact]
    public async Task ExportarAsync_ConCodigoPerfilGerenteYNumeroVendedores_DeberiaGenerarExcelSinError()
    {
        const string json = """
            [{"identificacion":"1","nombre":"Gerente A","ciudad":"Q","departamento":"D","numeroVendedores":12,"ventasTitularSolo":1,"ventasTitularFamilia":2,"totalVentas":3,"totalComision":100}]
            """;
        var mockGrpc = new Mock<IVentasIncentivosReporteGrpcClient>();
        mockGrpc
            .Setup(g => g.ConsultarResumenIncentivosVentasMensualParaExportacionAsync(
                It.IsAny<string>(),
                It.IsAny<IReadOnlyList<PerfilIncentivoExportacionEntrada>>(),
                It.IsAny<Metadata?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConsultarResumenIncentivosVentasMensualExportacionRespuesta
            {
                DatosJson = json,
                FiltrosJson = "{}",
                FechaDesdeIso = "2024-03-01T00:00:00.0000000Z",
                FechaHastaIso = "2024-03-31T00:00:00.0000000Z",
                SponsorId = string.Empty
            });

        var mockBlob = new Mock<IBlobStorageGrpcClient>();
        var mockConfig = new Mock<IConfiguration>();
        mockConfig.Setup(c => c["Exportacion:LogoUrlIzquierdo"]).Returns((string?)null);
        var excel = new ExcelReporteBuilder(null, mockBlob.Object, mockConfig.Object);
        var servicio = CrearServicio(grpc: mockGrpc.Object, excel: excel);
        var filtros = JsonSerializer.SerializeToElement(new Dictionary<string, object?>
        {
            ["idCompania"] = "11111111-1111-1111-1111-111111111111",
            ["fechaInicio"] = "2024-03-01",
            ["fechaFin"] = "2024-03-31",
            ["codigoPerfil"] = "GERENTE"
        });
        var request = new ExportarReporteRequest(
            ExportType.Excel,
            "Resumen ventas",
            "rpt.xlsx",
            filtros,
            null,
            null,
            PerfilesPruebaExportacion);

        var (bytes, total) = await servicio.ExportarAsync(request, CancellationToken.None);

        Assert.True(bytes.Length > 0);
        Assert.Equal(1, total);
    }
}
