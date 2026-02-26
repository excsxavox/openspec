using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using Xunit;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Dominio.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ControlCalidadExternoDto"/> (definido en IServicioControlCalidadCustomerSupport.cs).
/// </summary>
public class ControlCalidadExternoDtoPruebasUnitarias
{
    [Fact]
    public void ControlCalidadExternoDto_ConValoresPorDefecto_DeberiaTenerStringsVacios()
    {
        var dto = new ControlCalidadExternoDto();

        Assert.Equal(string.Empty, dto.Title);
        Assert.Equal(0, dto.CompanyId);
        Assert.Equal(0, dto.PlanId);
    }

    [Fact]
    public void ControlCalidadExternoDto_ConValoresCompletos_DeberiaReflejarPropiedades()
    {
        var dto = new ControlCalidadExternoDto
        {
            Title = "Control calidad",
            CompanyId = 9,
            PlanId = 200,
            PlanName = "Plan básico"
        };

        Assert.Equal("Control calidad", dto.Title);
        Assert.Equal(9, dto.CompanyId);
        Assert.Equal(200, dto.PlanId);
        Assert.Equal("Plan básico", dto.PlanName);
    }
}
