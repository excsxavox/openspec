using Microsoft.Extensions.Logging;
using Moq;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.CasosDeUso.Providers;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Pruebas unitarias para <see cref="AlertasDevolucionesDataProvider"/>.
/// </summary>
public class AlertasDevolucionesDataProviderPruebasUnitarias
{
    [Fact]
    public void Constructor_ConCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new AlertasDevolucionesDataProvider(null!));

        Assert.Equal("consultarCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void NombreReporte_DeberiaSerReporteDeAlertasDevoluciones()
    {
        var mockRepo = new Mock<IAlertasRepositorio>();
        var mockLogger = new Mock<ILogger<ConsultarAlertasDevolucionesCasoDeUso>>();
        var casoDeUso = new ConsultarAlertasDevolucionesCasoDeUso(mockRepo.Object, mockLogger.Object);
        var provider = new AlertasDevolucionesDataProvider(casoDeUso);

        Assert.Equal("REPORTE DE ALERTAS - DEVOLUCIONES", provider.NombreReporte);
    }

    [Fact]
    public async Task ObtenerDatosAsync_ConRequestValido_DeberiaRetornarDatos()
    {
        var mockRepo = new Mock<IAlertasRepositorio>();
        var mockLogger = new Mock<ILogger<ConsultarAlertasDevolucionesCasoDeUso>>();
        var casoDeUso = new ConsultarAlertasDevolucionesCasoDeUso(mockRepo.Object, mockLogger.Object);
        var provider = new AlertasDevolucionesDataProvider(casoDeUso);

        var request = new ReporteAlertasDevolucionesExportarRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");

        var datosEsperados = new List<ReporteAlertasDevolucionesItemDto>
        {
            new ReporteAlertasDevolucionesItemDto
            {
                IdentificacionTitular = "1234567890",
                NombreTitular = "Test Usuario",
                ValoresDevueltos = 100.50m,
                Estado = "Devuelto"
            }
        };

        var respuestaCasoDeUso = new RespuestaConsultaRepositorio<ReporteAlertasDevolucionesItemDto>
        {
            Datos = datosEsperados,
            TotalRegistros = 1
        };

        mockLogger.Setup(l => l.IsEnabled(LogLevel.Information)).Returns(true);
        mockRepo
            .Setup(r => r.ConsultarDevolucionesParaExportarAsync(
                It.IsAny<ReporteAlertasDevolucionesExportarRequest>(),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosEsperados);

        var resultado = await provider.ObtenerDatosAsync(request);

        Assert.NotNull(resultado);
        Assert.Equal(datosEsperados, resultado);
        Assert.Single(resultado);
    }

    [Fact]
    public async Task ObtenerDatosAsync_ConFiltrosCompletos_DeberiaPasarFiltrosAlCasoDeUso()
    {
        var mockRepo = new Mock<IAlertasRepositorio>();
        var mockLogger = new Mock<ILogger<ConsultarAlertasDevolucionesCasoDeUso>>();
        var casoDeUso = new ConsultarAlertasDevolucionesCasoDeUso(mockRepo.Object, mockLogger.Object);
        var provider = new AlertasDevolucionesDataProvider(casoDeUso);

        var request = new ReporteAlertasDevolucionesExportarRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Sponsors: ["9"],
            GruposProducto: ["1"],
            Productos: ["2"],
            Planes: ["3"]);

        var datosEsperados = new List<ReporteAlertasDevolucionesItemDto>();

        mockLogger.Setup(l => l.IsEnabled(LogLevel.Information)).Returns(true);
        mockRepo
            .Setup(r => r.ConsultarDevolucionesParaExportarAsync(
                It.Is<ReporteAlertasDevolucionesExportarRequest>(req => 
                    req.Sponsors != null && req.Sponsors.Contains("9") &&
                    req.GruposProducto != null && req.GruposProducto.Contains("1") &&
                    req.Productos != null && req.Productos.Contains("2") &&
                    req.Planes != null && req.Planes.Contains("3")),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosEsperados);

        var resultado = await provider.ObtenerDatosAsync(request);

        Assert.NotNull(resultado);
        mockRepo.Verify(
            r => r.ConsultarDevolucionesParaExportarAsync(
                It.Is<ReporteAlertasDevolucionesExportarRequest>(req => 
                    req.Sponsors != null && req.Sponsors.Count == 1 &&
                    req.GruposProducto != null && req.GruposProducto.Count == 1 &&
                    req.Productos != null && req.Productos.Count == 1 &&
                    req.Planes != null && req.Planes.Count == 1),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
