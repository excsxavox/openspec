using Microsoft.EntityFrameworkCore;
using Moq;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="LiquidacionPagosMensualesDesgloseRepositorioEjecucion"/>.
/// </summary>
public class LiquidacionPagosMensualesDesgloseRepositorioEjecucionPruebasUnitarias
{
    private const string MensajeErrorPrueba = "Error de prueba desglose pagos mensuales";
    private const string FechaHastaValida = "31/01/2024";
    private const string FechaDesdeValida = "01/01/2024";

    private static IFabricDbContextFactory<ReportesDbContext> CrearFabricaContextoInMemory()
    {
        var mock = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        mock.Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                var opciones = new DbContextOptionsBuilder<ReportesDbContext>()
                    .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                    .Options;
                return new ReportesDbContext(opciones);
            });
        return mock.Object;
    }

    [Fact]
    public async Task EjecutarConsultaPaginadaAsync_ConConsultaVacia_DeberiaRetornarListaVaciaYCeroTotal()
    {
        var fabrica = CrearFabricaContextoInMemory();
        var mockLogger = new Mock<ILoggerPort>();
        var solicitud = new LiquidacionTotalesCabeceraConsultaRequest(FechaHastaValida, FechaDesdeValida);

        var resultado = await LiquidacionPagosMensualesDesgloseRepositorioEjecucion.EjecutarConsultaPaginadaAsync(
            fabrica,
            mockLogger.Object,
            MensajeErrorPrueba,
            solicitud,
            pagina: 1,
            tamanoPagina: 25,
            LiquidacionPagosMensualesDesgloseConsultaComun.ConstruirConsultaAgregadaPrimerPago,
            LiquidacionPagosMensualesDesgloseConsultaComun.OrdenarResultadoDesglose,
            CancellationToken.None);

        Assert.NotNull(resultado.Datos);
        Assert.Empty(resultado.Datos);
        Assert.Equal(0, resultado.TotalRegistros);
        mockLogger.Verify(
            l => l.Error(It.IsAny<string>(), It.IsAny<Exception>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarConsultaPaginadaAsync_ConFabricaQueLanza_DeberiaRegistrarErrorYLanzarErrorOperacionException()
    {
        var mockFabrica = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        var excepcion = new InvalidOperationException("fallo de conexión");
        mockFabrica
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var mockLogger = new Mock<ILoggerPort>();
        var solicitud = new LiquidacionTotalesCabeceraConsultaRequest(FechaHastaValida, FechaDesdeValida);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            LiquidacionPagosMensualesDesgloseRepositorioEjecucion.EjecutarConsultaPaginadaAsync(
                mockFabrica.Object,
                mockLogger.Object,
                MensajeErrorPrueba,
                solicitud,
                1,
                10,
                LiquidacionPagosMensualesDesgloseConsultaComun.ConstruirConsultaAgregadaPrimerPago,
                LiquidacionPagosMensualesDesgloseConsultaComun.OrdenarResultadoDesglose,
                CancellationToken.None));

        Assert.Equal(MensajeErrorPrueba, ex.Message);
        Assert.Equal(excepcion, ex.InnerException);
        mockLogger.Verify(l => l.Error(MensajeErrorPrueba, excepcion), Times.Once);
    }

    [Fact]
    public async Task EjecutarConsultaExportarAsync_ConConsultaVacia_DeberiaRetornarListaVacia()
    {
        var fabrica = CrearFabricaContextoInMemory();
        var mockLogger = new Mock<ILoggerPort>();
        var exportar = new LiquidacionTotalesCabeceraExportarRequest(FechaHastaValida, FechaDesdeValida);

        var datos = await LiquidacionPagosMensualesDesgloseRepositorioEjecucion.EjecutarConsultaExportarAsync(
            fabrica,
            mockLogger.Object,
            MensajeErrorPrueba,
            exportar,
            LiquidacionPagosMensualesDesgloseConsultaComun.ConstruirConsultaAgregadaSegundoPago,
            LiquidacionPagosMensualesDesgloseConsultaComun.OrdenarResultadoDesglose,
            CancellationToken.None);

        Assert.NotNull(datos);
        Assert.Empty(datos);
        mockLogger.Verify(
            l => l.Error(It.IsAny<string>(), It.IsAny<Exception>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarConsultaExportarAsync_ConFabricaQueLanza_DeberiaRegistrarErrorYLanzarErrorOperacionException()
    {
        var mockFabrica = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        var excepcion = new InvalidOperationException("fallo exportación");
        mockFabrica
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var mockLogger = new Mock<ILoggerPort>();
        var exportar = new LiquidacionTotalesCabeceraExportarRequest(FechaHastaValida, FechaDesdeValida);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            LiquidacionPagosMensualesDesgloseRepositorioEjecucion.EjecutarConsultaExportarAsync(
                mockFabrica.Object,
                mockLogger.Object,
                MensajeErrorPrueba,
                exportar,
                LiquidacionPagosMensualesDesgloseConsultaComun.ConstruirConsultaAgregadaSegundoPago,
                LiquidacionPagosMensualesDesgloseConsultaComun.OrdenarResultadoDesglose,
                CancellationToken.None));

        Assert.Equal(MensajeErrorPrueba, ex.Message);
        Assert.Equal(excepcion, ex.InnerException);
        mockLogger.Verify(l => l.Error(MensajeErrorPrueba, excepcion), Times.Once);
    }
}
