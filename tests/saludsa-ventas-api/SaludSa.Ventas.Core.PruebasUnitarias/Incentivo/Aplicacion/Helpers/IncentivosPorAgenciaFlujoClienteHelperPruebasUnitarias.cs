using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Pruebas para <see cref="IncentivosPorAgenciaFlujoClienteHelper"/>.
/// </summary>
public class IncentivosPorAgenciaFlujoClienteHelperPruebasUnitarias
{
    [Theory]
    [InlineData("9", true)]
    [InlineData(" 9 ", true)]
    [InlineData("8", false)]
    [InlineData("42", false)]
    public void EsFlujoTablaInternacionalIdAffinityNueve_ConIdAffinity_DeberiaEvaluar(string idAffinity, bool esperadoInternacional)
    {
        var solicitud = new ConsultarIncentivosPorAgenciaSolicitudDto
        {
            IdAffinity = idAffinity,
            IdTenant = Guid.NewGuid().ToString()
        };

        Assert.Equal(esperadoInternacional, IncentivosPorAgenciaFlujoClienteHelper.EsFlujoTablaInternacionalIdAffinityNueve(solicitud));
    }

    [Fact]
    public void EsFlujoTablaInternacionalIdAffinityNueve_SinIdAffinity_ConIdTenantNumerico_DeberiaUsarTenant()
    {
        var solicitud = new ConsultarIncentivosPorAgenciaSolicitudDto { IdTenant = "9", IdAffinity = null };
        Assert.True(IncentivosPorAgenciaFlujoClienteHelper.EsFlujoTablaInternacionalIdAffinityNueve(solicitud));

        solicitud.IdTenant = "10";
        Assert.False(IncentivosPorAgenciaFlujoClienteHelper.EsFlujoTablaInternacionalIdAffinityNueve(solicitud));
    }

    [Fact]
    public void EsFlujoTablaInternacionalIdAffinityNueve_SoloGuidTenant_DeberiaAsumirInternacional()
    {
        var solicitud = new ConsultarIncentivosPorAgenciaSolicitudDto
        {
            IdTenant = Guid.NewGuid().ToString(),
            IdAffinity = null
        };

        Assert.True(IncentivosPorAgenciaFlujoClienteHelper.EsFlujoTablaInternacionalIdAffinityNueve(solicitud));
    }
}
