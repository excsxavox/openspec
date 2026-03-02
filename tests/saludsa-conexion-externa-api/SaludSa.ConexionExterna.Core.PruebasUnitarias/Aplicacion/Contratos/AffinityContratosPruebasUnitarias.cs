using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

namespace SaludSa.ConexionExterna.Core.PruebasUnitarias.Aplicacion.Contratos;

/// <summary>
/// Pruebas unitarias para los DTOs y contratos de Affinity (AffinityContratos.cs).
/// Verifica inicialización y propiedades de los records.
/// </summary>
public class AffinityContratosPruebasUnitarias
{
    #region DependienteAffinityDto

    [Fact]
    public void DependienteAffinityDto_ConValores_DeberiaInicializarPropiedades()
    {
        // Age es un valor que viene de la API (no se calcula desde Birthdate).
        var dto = new DependienteAffinityDto
        {
            Dependent_id = 1,
            Identification = "1234567890",
            Identification_type = "CED",
            Names = "Juan",
            Surnames = "Pérez",
            Birthdate = "1990-01-15",
            Relationship = "Hijo/a",
            Gender = "M",
            Age = 10
        };

        Assert.Equal(1, dto.Dependent_id);
        Assert.Equal("1234567890", dto.Identification);
        Assert.Equal("CED", dto.Identification_type);
        Assert.Equal("Juan", dto.Names);
        Assert.Equal("Pérez", dto.Surnames);
        Assert.Equal("1990-01-15", dto.Birthdate);
        Assert.Equal("Hijo/a", dto.Relationship);
        Assert.Equal("M", dto.Gender);
        Assert.Equal(10, dto.Age);
    }

    #endregion

    #region DependientesAffinityRespuesta

    [Fact]
    public void DependientesAffinityRespuesta_ConDatos_DeberiaInicializarPropiedades()
    {
        var dependientes = new List<DependienteAffinityDto> { new() { Dependent_id = 1, Names = "A" } };
        var respuesta = new DependientesAffinityRespuesta
        {
            Status = true,
            Data = dependientes,
            Message = "OK"
        };

        Assert.True(respuesta.Status);
        Assert.NotNull(respuesta.Data);
        Assert.Single(respuesta.Data);
        Assert.Equal("OK", respuesta.Message);
    }

    #endregion

    #region InstalmentoAffinityDto

    [Fact]
    public void InstalmentoAffinityDto_ConValores_DeberiaInicializarPropiedades()
    {
        var dto = new InstalmentoAffinityDto
        {
            PaymentInstallmentId = 10,
            ContractId = 5,
            PaymentInstallmentNumber = 1,
            DateToPay = "2025-03-01",
            CreatedDate = "2025-01-01",
            DatePaid = null,
            InstallmentAmount = 100.50m,
            InstallmentStatusName = "Pendiente"
        };

        Assert.Equal(10, dto.PaymentInstallmentId);
        Assert.Equal(5, dto.ContractId);
        Assert.Equal(1, dto.PaymentInstallmentNumber);
        Assert.Equal("2025-03-01", dto.DateToPay);
        Assert.Equal(100.50m, dto.InstallmentAmount);
        Assert.Equal("Pendiente", dto.InstallmentStatusName);
    }

    #endregion

    #region PagosInstalmentosAffinityDto / PagosInstalmentosAffinityRespuesta

    [Fact]
    public void PagosInstalmentosAffinityDto_ConListaVacia_DeberiaInicializarInstallments()
    {
        var dto = new PagosInstalmentosAffinityDto
        {
            Total = 500m,
            TotalPaid = 200m,
            TotalCreditNote = 0m,
            Installments = new List<InstalmentoAffinityDto>()
        };

        Assert.Equal(500m, dto.Total);
        Assert.Equal(200m, dto.TotalPaid);
        Assert.Equal(0m, dto.TotalCreditNote);
        Assert.NotNull(dto.Installments);
        Assert.Empty(dto.Installments);
    }

    [Fact]
    public void PagosInstalmentosAffinityRespuesta_ConStatusFalse_DeberiaReflejarError()
    {
        var respuesta = new PagosInstalmentosAffinityRespuesta
        {
            Status = false,
            Data = null,
            Error = new ErrorInfoDto { Message = "Error" },
            Message = "Falló"
        };

        Assert.False(respuesta.Status);
        Assert.Null(respuesta.Data);
        Assert.NotNull(respuesta.Error);
        Assert.Equal("Error", respuesta.Error.Message);
    }

    #endregion

    #region ErrorInfoDto

    [Fact]
    public void ErrorInfoDto_ConMensaje_DeberiaInicializar()
    {
        var dto = new ErrorInfoDto { Message = "Mensaje de error" };
        Assert.Equal("Mensaje de error", dto.Message);
    }

    #endregion

    #region CancelacionCustomerSupportDto / CancelacionesCustomerSupportRespuesta

    [Fact]
    public void CancelacionCustomerSupportDto_ConJsonPropertyName_DeberiaInicializar()
    {
        var dto = new CancelacionCustomerSupportDto
        {
            Title = "Cancelación",
            CompanyId = 1,
            PlanId = 2,
            CompanyName = "Empresa",
            PlanName = "Plan A",
            EventDate = "2025-02-01",
            Reason = "Solicitud",
            User = "admin"
        };

        Assert.Equal(1, dto.CompanyId);
        Assert.Equal(2, dto.PlanId);
        Assert.Equal("Empresa", dto.CompanyName);
    }

    #endregion

    #region IncidenteCustomerSupportDto / ErrorCustomerSupportDto

    [Fact]
    public void IncidenteCustomerSupportDto_ConValores_DeberiaInicializar()
    {
        var dto = new IncidenteCustomerSupportDto
        {
            Title = "Incidente 1",
            Status = "Abierto",
            NotificationDate = "2025-02-01",
            IncidentDate = "2025-02-01",
            IncidentNumber = 100,
            CompanyId = 1,
            CompanyName = "Empresa",
            PlanId = 2,
            PlanName = "Plan A",
            Observation = "Obs",
            Operator = "op1",
            EntryDate = "2025-02-01"
        };

        Assert.Equal(100, dto.IncidentNumber);
        Assert.Equal("Abierto", dto.Status);
    }

    [Fact]
    public void ErrorCustomerSupportDto_ConCodigoYTitulo_DeberiaInicializar()
    {
        var dto = new ErrorCustomerSupportDto
        {
            Code = 400,
            Title = "Bad Request",
            Message = "Mensaje",
            DebugMessage = "Debug"
        };

        Assert.Equal(400, dto.Code);
        Assert.Equal("Bad Request", dto.Title);
    }

    #endregion

    #region ControlCalidadCustomerSupportDto / CitaCustomerSupportDto

    [Fact]
    public void ControlCalidadCustomerSupportDto_ConListasVacias_DeberiaInicializarHandlingsYDetail()
    {
        var dto = new ControlCalidadCustomerSupportDto
        {
            Title = "Control",
            CompanyId = 1,
            CompanyName = "Empresa",
            PlanId = 2,
            PlanName = "Plan A",
            Operator = "op1",
            EntryDate = "2025-02-01",
            Observation = "Obs",
            Handlings = new List<ControlCalidadHandlingDto>(),
            Detail = new List<ControlCalidadDetailDto>(),
            Survey = new List<ControlCalidadSurveyDto>()
        };

        Assert.NotNull(dto.Handlings);
        Assert.NotNull(dto.Detail);
        Assert.NotNull(dto.Survey);
        Assert.Empty(dto.Handlings);
    }

    [Fact]
    public void CitaCustomerSupportDto_ConValores_DeberiaInicializar()
    {
        var dto = new CitaCustomerSupportDto
        {
            Title = "Cita",
            PatientName = "Paciente",
            RelationshipPatient = "Titular",
            CompanyId = 1,
            PlanId = 2,
            CompanyName = "Empresa",
            PlanName = "Plan A",
            AppointmentDate = "2025-02-15",
            SpecialtyName = "Medicina",
            City = "Quito",
            Clinic = "Clínica 1",
            Doctor = "Dr. X",
            User = "user1",
            EventDate = "2025-02-15",
            SpecialtyType = "General",
            Status = "Confirmada",
            PromotionBenefitName = "Beneficio"
        };

        Assert.Equal("Paciente", dto.PatientName);
        Assert.Equal("Confirmada", dto.Status);
    }

    #endregion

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
