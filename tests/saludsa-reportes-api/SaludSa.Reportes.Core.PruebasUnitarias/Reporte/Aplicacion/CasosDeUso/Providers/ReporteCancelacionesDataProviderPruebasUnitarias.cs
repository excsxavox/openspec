using Moq;
using Reportes.Aplicacion.CasosDeUso.Providers;
using Reportes.Aplicacion.CasosUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Pruebas unitarias para <see cref="ReporteCancelacionesDataProvider"/>.
/// </summary>
public class ReporteCancelacionesDataProviderPruebasUnitarias
{
    [Fact]
    public void Constructor_ConCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReporteCancelacionesDataProvider(null!));

        Assert.Equal("consultarCancelacionesCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void NombreReporte_DeberiaSerReporteDeCancelaciones()
    {
        var mockRepo = new Mock<ICancelacionRepositorio>();
        var mockLogger = new Mock<ILoggerPort>();
        var casoDeUso = new ConsultarCancelacionesCasoDeUso(mockRepo.Object, mockLogger.Object);
        var provider = new ReporteCancelacionesDataProvider(casoDeUso);

        Assert.Equal("REPORTE DE CANCELACIONES", provider.NombreReporte);
    }
}
