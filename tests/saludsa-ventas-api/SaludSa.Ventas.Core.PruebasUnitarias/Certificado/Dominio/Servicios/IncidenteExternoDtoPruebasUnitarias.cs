using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using Xunit;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Dominio.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="IncidenteExternoDto"/> (definido en IServicioIncidentesCustomerSupport.cs).
/// </summary>
public class IncidenteExternoDtoPruebasUnitarias
{
    [Fact]
    public void IncidenteExternoDto_ConValoresPorDefecto_DeberiaTenerStringsVacios()
    {
        var dto = new IncidenteExternoDto();

        Assert.Equal(string.Empty, dto.Title);
        Assert.Equal(string.Empty, dto.Status);
    }

    [Fact]
    public void IncidenteExternoDto_ConValoresCompletos_DeberiaReflejarPropiedades()
    {
        var dto = new IncidenteExternoDto
        {
            Title = "Incidente reclamo",
            Status = "Abierto",
            NotificationDate = "2025-01-10T08:00:00Z"
        };

        Assert.Equal("Incidente reclamo", dto.Title);
        Assert.Equal("Abierto", dto.Status);
        Assert.Equal("2025-01-10T08:00:00Z", dto.NotificationDate);
    }
}
