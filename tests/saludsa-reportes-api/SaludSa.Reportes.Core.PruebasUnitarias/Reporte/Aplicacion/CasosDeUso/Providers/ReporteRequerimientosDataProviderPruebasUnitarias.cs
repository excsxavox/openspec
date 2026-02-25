using Moq;
using Reportes.Aplicacion.CasosDeUso.Providers;
using Reportes.Aplicacion.CasosUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Pruebas unitarias para <see cref="ReporteRequerimientosDataProvider"/>.
/// </summary>
public class ReporteRequerimientosDataProviderPruebasUnitarias
{
    [Fact]
    public void Constructor_ConCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReporteRequerimientosDataProvider(null!));

        Assert.Equal("consultarRequerimientosCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void NombreReporte_DeberiaSerReporteDeRequerimientos()
    {
        var mockRepo = new Mock<IRequerimientosRepositorio>();
        var casoDeUso = new ConsultarRequerimientosCasoDeUso(mockRepo.Object);
        var provider = new ReporteRequerimientosDataProvider(casoDeUso);

        Assert.Equal("REPORTE DE REQUERIMIENTOS", provider.NombreReporte);
    }
}
