using Microsoft.Extensions.Logging;
using Moq;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.CasosDeUso.Providers;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Pruebas unitarias para <see cref="AlertasCancelacionesVendedorDataProvider"/>.
/// </summary>
public class AlertasCancelacionesVendedorDataProviderPruebasUnitarias
{
    [Fact]
    public void Constructor_ConCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new AlertasCancelacionesVendedorDataProvider(null!));

        Assert.Equal("consultarCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void NombreReporte_DeberiaSerReporteDeAlertasCancelacionesPorVendedor()
    {
        var mockRepo = new Mock<IAlertasRepositorio>();
        var mockLogger = new Mock<ILogger<ConsultarAlertasCancelacionesVendedorCasoDeUso>>();
        var casoDeUso = new ConsultarAlertasCancelacionesVendedorCasoDeUso(mockRepo.Object, mockLogger.Object);
        var provider = new AlertasCancelacionesVendedorDataProvider(casoDeUso);

        Assert.Equal("REPORTE DE ALERTAS - CANCELACIONES POR VENDEDOR", provider.NombreReporte);
    }
}
