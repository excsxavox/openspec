using Microsoft.Extensions.Logging;
using Moq;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.CasosDeUso.Providers;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Pruebas unitarias para <see cref="AlertasCancelacionesCuota01DataProvider"/>.
/// </summary>
public class AlertasCancelacionesCuota01DataProviderPruebasUnitarias
{
    [Fact]
    public void Constructor_ConCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new AlertasCancelacionesCuota01DataProvider(null!));

        Assert.Equal("consultarCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void NombreReporte_DeberiaSerReporteDeAlertasCancelacionesCuota01()
    {
        var mockRepo = new Mock<IAlertasRepositorio>();
        var mockLogger = new Mock<ILogger<ConsultarAlertasCancelacionesCuota01CasoDeUso>>();
        var casoDeUso = new ConsultarAlertasCancelacionesCuota01CasoDeUso(mockRepo.Object, mockLogger.Object);
        var provider = new AlertasCancelacionesCuota01DataProvider(casoDeUso);

        Assert.Equal("REPORTE DE ALERTAS - CANCELACIONES CUOTA 0 Y 1", provider.NombreReporte);
    }
}
