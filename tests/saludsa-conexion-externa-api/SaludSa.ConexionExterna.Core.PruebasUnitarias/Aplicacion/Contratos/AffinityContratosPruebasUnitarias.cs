using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

namespace SaludSa.ConexionExterna.Core.PruebasUnitarias.Aplicacion.Contratos;

/// <summary>
/// Pruebas unitarias para los DTOs y records de Affinity (AffinityContratos).
/// Cubre la creación y propiedades de los contratos para cobertura de código nuevo.
/// </summary>
public class AffinityContratosPruebasUnitarias
{
    [Fact]
    public void DependienteAffinityDto_DeberiaReflejarPropiedadesInicializadas()
    {
        var dto = new DependienteAffinityDto
        {
            Dependent_id = 1,
            Identification = "1234567890",
            Identification_type = "C",
            Names = "Juan",
            Surnames = "Perez",
            Birthdate = "1990-01-15",
            Relationship = "Hijo/a",
            Gender = "M",
            Age = 34
        };

        Assert.Equal(1, dto.Dependent_id);
        Assert.Equal("1234567890", dto.Identification);
        Assert.Equal("Juan", dto.Names);
        Assert.Equal("Perez", dto.Surnames);
        Assert.Equal("Hijo/a", dto.Relationship);
        Assert.Equal(34, dto.Age);
    }

    [Fact]
    public void DependientesAffinityRespuesta_DeberiaReflejarStatusYData()
    {
        var respuesta = new DependientesAffinityRespuesta
        {
            Status = true,
            Data = [],
            Message = "OK"
        };

        Assert.True(respuesta.Status);
        Assert.NotNull(respuesta.Data);
        Assert.Empty(respuesta.Data);
        Assert.Equal("OK", respuesta.Message);
    }

    [Fact]
    public void InstalmentoAffinityDto_DeberiaReflejarPropiedadesDeCuota()
    {
        var dto = new InstalmentoAffinityDto
        {
            PaymentInstallmentId = 10,
            ContractId = 100,
            PaymentInstallmentNumber = 1,
            DateToPay = "2024-12-31",
            InstallmentAmount = 50.00m,
            InstallmentStatusName = "Pagado"
        };

        Assert.Equal(10, dto.PaymentInstallmentId);
        Assert.Equal(100, dto.ContractId);
        Assert.Equal(1, dto.PaymentInstallmentNumber);
        Assert.Equal(50.00m, dto.InstallmentAmount);
        Assert.Equal("Pagado", dto.InstallmentStatusName);
    }

    [Fact]
    public void PagosInstalmentosAffinityDto_DeberiaReflejarTotalesYLista()
    {
        var dto = new PagosInstalmentosAffinityDto
        {
            Total = 500m,
            TotalPaid = 200m,
            TotalCreditNote = 0m,
            Installments = []
        };

        Assert.Equal(500m, dto.Total);
        Assert.Equal(200m, dto.TotalPaid);
        Assert.NotNull(dto.Installments);
    }

    [Fact]
    public void ErrorInfoDto_DeberiaReflejarMensaje()
    {
        var dto = new ErrorInfoDto { Message = "Error de validación" };
        Assert.Equal("Error de validación", dto.Message);
    }

    [Fact]
    public void CancelacionCustomerSupportDto_DeberiaReflejarPropiedadesJson()
    {
        var dto = new CancelacionCustomerSupportDto
        {
            Title = "Cancelación Test",
            CompanyId = 1,
            PlanId = 2,
            CompanyName = "Compañía",
            PlanName = "Plan",
            EventDate = "2024-01-01",
            Reason = "Solicitud cliente",
            User = "admin"
        };

        Assert.Equal("Cancelación Test", dto.Title);
        Assert.Equal(1, dto.CompanyId);
        Assert.Equal(2, dto.PlanId);
        Assert.Equal("Compañía", dto.CompanyName);
        Assert.Equal("Plan", dto.PlanName);
    }

    [Fact]
    public void CancelacionesCustomerSupportRespuesta_DeberiaReflejarStatusYData()
    {
        var respuesta = new CancelacionesCustomerSupportRespuesta
        {
            Status = true,
            Data = [],
            Message = "OK"
        };

        Assert.True(respuesta.Status);
        Assert.NotNull(respuesta.Data);
    }

    [Fact]
    public void ErrorCustomerSupportDto_DeberiaReflejarCodigoYTitulo()
    {
        var dto = new ErrorCustomerSupportDto
        {
            Code = 400,
            Title = "Bad Request",
            Message = "Invalid input",
            DebugMessage = "Detail"
        };

        Assert.Equal(400, dto.Code);
        Assert.Equal("Bad Request", dto.Title);
        Assert.Equal("Invalid input", dto.Message);
    }

    [Fact]
    public void PagosInstalmentosAffinityRespuesta_DeberiaReflejarStatusDataErrorYMessage()
    {
        var respuesta = new PagosInstalmentosAffinityRespuesta
        {
            Status = true,
            Data = new PagosInstalmentosAffinityDto
            {
                Total = 100m,
                TotalPaid = 50m,
                TotalCreditNote = 0m,
                Installments = []
            },
            Error = null,
            Message = "OK"
        };

        Assert.True(respuesta.Status);
        Assert.NotNull(respuesta.Data);
        Assert.Equal(100m, respuesta.Data.Total);
        Assert.Equal(50m, respuesta.Data.TotalPaid);
        Assert.Null(respuesta.Error);
        Assert.Equal("OK", respuesta.Message);
    }
}
