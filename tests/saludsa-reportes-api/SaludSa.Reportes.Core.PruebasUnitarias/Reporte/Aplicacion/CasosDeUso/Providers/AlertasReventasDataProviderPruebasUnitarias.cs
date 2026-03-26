using Microsoft.Extensions.Logging;
using Moq;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.CasosDeUso.Providers;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Pruebas unitarias para <see cref="AlertasReventasDataProvider"/>.
/// </summary>
public class AlertasReventasDataProviderPruebasUnitarias
{
    [Fact]
    public void Constructor_ConCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new AlertasReventasDataProvider(null!));

        Assert.Equal("consultarCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void NombreReporte_DeberiaSerReporteDeAlertasReventas()
    {
        var mockRepo = new Mock<IAlertasRepositorio>();
        var mockLogger = new Mock<ILogger<ConsultarAlertasReventasCasoDeUso>>();
        var casoDeUso = new ConsultarAlertasReventasCasoDeUso(mockRepo.Object, mockLogger.Object);
        var provider = new AlertasReventasDataProvider(casoDeUso);

        Assert.Equal("REPORTE DE ALERTAS - RE-VENTAS", provider.NombreReporte);
    }
}
