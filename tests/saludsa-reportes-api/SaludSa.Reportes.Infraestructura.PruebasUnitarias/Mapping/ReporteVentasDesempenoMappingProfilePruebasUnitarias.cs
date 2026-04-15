using AutoMapper;
using Reportes.Infraestructura.Mapping;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Mapping;

/// <summary>
/// Pruebas unitarias para <see cref="ReporteVentasDesempenoMappingProfile"/>.
/// </summary>
public class ReporteVentasDesempenoMappingProfilePruebasUnitarias
{
    [Fact]
    public void Configuracion_DeberiaSerValida()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<ReporteVentasDesempenoMappingProfile>());
        config.AssertConfigurationIsValid();
    }
}
