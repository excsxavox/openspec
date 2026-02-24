using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

namespace SaludSa.ConexionExterna.Core.PruebasUnitarias.Aplicacion.Contratos;

/// <summary>
/// Pruebas unitarias para los DTOs y records de <see cref="AffinityContratos"/> (Affinity y CustomerSupport).
/// </summary>
public class AffinityContratosPruebasUnitarias
{
    [Fact]
    public void DependienteAffinityDto_Instanciacion_DeberiaConservarPropiedades()
    {
        var dto = new DependienteAffinityDto
        {
            Dependent_id = 1,
            Identification = "1234567890",
            Identification_type = "CEDULA",
            Names = "Juan",
            Surnames = "Perez",
            Birthdate = "1990-01-15",
            Relationship = "Hijo/a",
            Gender = "M",
            Age = 25
        };
        Assert.Equal(1, dto.Dependent_id);
        Assert.Equal("1234567890", dto.Identification);
        Assert.Equal("Juan", dto.Names);
        Assert.Equal("Perez", dto.Surnames);
        Assert.Equal(25, dto.Age);
    }

    [Fact]
    public void DependientesAffinityRespuesta_ConStatusYData_DeberiaReflejarValores()
    {
        var data = new List<DependienteAffinityDto> { new() { Dependent_id = 1, Names = "A" } };
        var respuesta = new DependientesAffinityRespuesta
        {
            Status = true,
            Data = data,
            Error = null,
            Message = "OK"
        };
        Assert.True(respuesta.Status);
        Assert.NotNull(respuesta.Data);
        Assert.Single(respuesta.Data);
        Assert.Equal("OK", respuesta.Message);
    }

    [Fact]
    public void InstalmentoAffinityDto_Instanciacion_DeberiaConservarPropiedades()
    {
        var dto = new InstalmentoAffinityDto
        {
            PaymentInstallmentId = 10,
            ContractId = 5,
            PaymentInstallmentNumber = 1,
            DateToPay = "2025-03-01",
            InstallmentAmount = 100.50m,
            InstallmentStatusName = "Pendiente"
        };
        Assert.Equal(10, dto.PaymentInstallmentId);
        Assert.Equal(5, dto.ContractId);
        Assert.Equal(100.50m, dto.InstallmentAmount);
    }

    [Fact]
    public void ErrorInfoDto_ConMensaje_DeberiaConservarValor()
    {
        var dto = new ErrorInfoDto { Message = "Error de validación" };
        Assert.Equal("Error de validación", dto.Message);
    }

    [Fact]
    public void CancelacionCustomerSupportDto_Instanciacion_DeberiaConservarPropiedades()
    {
        var dto = new CancelacionCustomerSupportDto
        {
            Title = "Cancelación prueba",
            CompanyId = 1,
            PlanId = 2,
            CompanyName = "Empresa",
            PlanName = "Plan Básico",
            EventDate = "2025-02-01",
            Reason = "Solicitud del cliente",
            User = "admin"
        };
        Assert.Equal("Cancelación prueba", dto.Title);
        Assert.Equal(1, dto.CompanyId);
        Assert.Equal("Empresa", dto.CompanyName);
    }

    [Fact]
    public void IncidenteCustomerSupportDto_Instanciacion_DeberiaConservarPropiedades()
    {
        var dto = new IncidenteCustomerSupportDto
        {
            Title = "Incidente test",
            Status = "Abierto",
            IncidentNumber = 100,
            CompanyId = 1,
            PlanId = 2
        };
        Assert.Equal("Incidente test", dto.Title);
        Assert.Equal(100, dto.IncidentNumber);
    }

    [Fact]
    public void ErrorCustomerSupportDto_Instanciacion_DeberiaConservarPropiedades()
    {
        var dto = new ErrorCustomerSupportDto
        {
            Code = 500,
            Title = "Error",
            Message = "Error interno",
            DebugMessage = "Detalle"
        };
        Assert.Equal(500, dto.Code);
        Assert.Equal("Error interno", dto.Message);
    }
}
