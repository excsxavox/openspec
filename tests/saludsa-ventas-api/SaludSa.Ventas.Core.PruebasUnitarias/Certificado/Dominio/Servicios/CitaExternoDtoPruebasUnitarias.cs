using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using Xunit;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Dominio.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="CitaExternoDto"/> (definido en IServicioCitasCustomerSupport.cs).
/// </summary>
public class CitaExternoDtoPruebasUnitarias
{
    [Fact]
    public void CitaExternoDto_ConValoresPorDefecto_DeberiaTenerStringsVacios()
    {
        var dto = new CitaExternoDto();

        Assert.Equal(string.Empty, dto.Title);
        Assert.Equal(string.Empty, dto.PatientName);
        Assert.Equal(0, dto.CompanyId);
        Assert.Equal(0, dto.PlanId);
    }

    [Fact]
    public void CitaExternoDto_ConValoresCompletos_DeberiaReflejarPropiedades()
    {
        var dto = new CitaExternoDto
        {
            Title = "Cita control",
            PatientName = "Juan Pérez",
            CompanyId = 1,
            PlanId = 100,
            AppointmentDate = "2025-01-15T10:00:00Z",
            Status = "Confirmada"
        };

        Assert.Equal("Cita control", dto.Title);
        Assert.Equal("Juan Pérez", dto.PatientName);
        Assert.Equal(1, dto.CompanyId);
        Assert.Equal(100, dto.PlanId);
        Assert.Equal("Confirmada", dto.Status);
    }
}
