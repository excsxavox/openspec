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

    [Fact]
    public void ProductoRequerimientoAffinityDto_InstanciarConPropiedades_DeberiaConservarValores()
    {
        var dto = new ProductoRequerimientoAffinityDto
        {
            ProductId = 10,
            ProductName = "Plan Basico",
            ProductGroupId = 1,
            ProductGroupName = "Grupo A",
            PlanId = 5,
            PlanName = "Plan Basico",
            ClientId = 100,
            ContractId = 200,
            CertificateNumber = "CERT-001",
            StateContractName = "Activo",
            StartDate = "2024-01-01",
            EndDate = "2025-12-31"
        };

        Assert.Equal(10, dto.ProductId);
        Assert.Equal("Plan Basico", dto.ProductName);
        Assert.Equal(1, dto.ProductGroupId);
        Assert.Equal("Grupo A", dto.ProductGroupName);
        Assert.Equal(5, dto.PlanId);
        Assert.Equal("Plan Basico", dto.PlanName);
        Assert.Equal(100, dto.ClientId);
        Assert.Equal(200, dto.ContractId);
        Assert.Equal("CERT-001", dto.CertificateNumber);
        Assert.Equal("Activo", dto.StateContractName);
        Assert.Equal("2024-01-01", dto.StartDate);
        Assert.Equal("2025-12-31", dto.EndDate);
    }

    [Fact]
    public void ProductoRequerimientoItemDto_InstanciarConPropiedades_DeberiaConservarValores()
    {
        var dto = new ProductoRequerimientoItemDto
        {
            ProductId = 1,
            ProductName = "Producto Test",
            ProductGroupId = 2,
            ProductGroupName = "Grupo Test",
            PlanId = 3,
            PlanName = "Plan Test",
            ClientId = 1,
            StartDate = "2024-01-01",
            EndDate = "2025-12-31",
            ContractId = 2,
            CertificateNumber = "CERT-002",
            StateContractName = "Vigente"
        };

        Assert.Equal(1, dto.ProductId);
        Assert.Equal("Producto Test", dto.ProductName);
        Assert.Equal(2, dto.ProductGroupId);
        Assert.Equal("Grupo Test", dto.ProductGroupName);
        Assert.Equal(3, dto.PlanId);
        Assert.Equal("Plan Test", dto.PlanName);
        Assert.Equal(1, dto.ClientId);
        Assert.Equal("2024-01-01", dto.StartDate);
        Assert.Equal("2025-12-31", dto.EndDate);
        Assert.Equal(2, dto.ContractId);
        Assert.Equal("CERT-002", dto.CertificateNumber);
        Assert.Equal("Vigente", dto.StateContractName);
    }

    [Fact]
    public void ObtenerProductosRequerimientoResultado_InstanciarConExitoYProductos_DeberiaConservarValores()
    {
        var productos = new List<ProductoRequerimientoItemDto>();
        var resultado = new ObtenerProductosRequerimientoResultado { Exito = true, Mensaje = "OK", Productos = productos };

        Assert.True(resultado.Exito);
        Assert.Equal("OK", resultado.Mensaje);
        Assert.NotNull(resultado.Productos);
        Assert.Empty(resultado.Productos);
    }

    [Fact]
    public void GenerarRequerimientoAffinityRequest_InstanciarConPropiedades_DeberiaConservarValores()
    {
        var request = new GenerarRequerimientoAffinityRequest
        {
            CompanyId = 1,
            Identification = "1234567890",
            ClientId = 10,
            TypeRequirementId = 2,
            RequesterTypeId = "21",
            ContractId = 100,
            RelationshipRequester = "Titular",
            RequesterName = "Solicitante",
            ContactPhone = "0999999999",
            Observation = "Observación de prueba"
        };

        Assert.Equal(1, request.CompanyId);
        Assert.Equal("1234567890", request.Identification);
        Assert.Equal(10, request.ClientId);
        Assert.Equal(2, request.TypeRequirementId);
        Assert.Equal("21", request.RequesterTypeId);
        Assert.Equal(100, request.ContractId);
        Assert.Equal("Titular", request.RelationshipRequester);
        Assert.Equal("Solicitante", request.RequesterName);
        Assert.Equal("0999999999", request.ContactPhone);
        Assert.Equal("Observación de prueba", request.Observation);
    }

    [Fact]
    public void GenerarRequerimientoAffinityDto_InstanciarConId_DeberiaConservarValor()
    {
        var dto = new GenerarRequerimientoAffinityDto { RequirementFlowEventId = 42 };

        Assert.Equal(42, dto.RequirementFlowEventId);
    }

    [Fact]
    public void GenerarRequerimientoAffinityRespuesta_InstanciarConStatusYData_DeberiaConservarValores()
    {
        var data = new GenerarRequerimientoAffinityDto { RequirementFlowEventId = 1 };
        var respuesta = new GenerarRequerimientoAffinityRespuesta { Status = true, Data = data };

        Assert.True(respuesta.Status);
        Assert.NotNull(respuesta.Data);
        Assert.Equal(1, respuesta.Data.RequirementFlowEventId);
    }

    [Fact]
    public void ErrorInfoDto_InstanciarConMensaje_DeberiaConservarValor()
    {
        var dto = new ErrorInfoDto { Message = "Error de prueba" };

        Assert.Equal("Error de prueba", dto.Message);
    }

    [Fact]
    public void ErrorInfoDto_InstanciarConTodasLasPropiedades_DeberiaConservarValores()
    {
        var dto = new ErrorInfoDto
        {
            Code = 404,
            Title = "No encontrado",
            Message = "Recurso no encontrado",
            DebugMessage = "Detalle de depuración"
        };

        Assert.Equal(404, dto.Code);
        Assert.Equal("No encontrado", dto.Title);
        Assert.Equal("Recurso no encontrado", dto.Message);
        Assert.Equal("Detalle de depuración", dto.DebugMessage);
    }

    #endregion

    #region InstalmentoAffinityDto

    [Fact]
    public void InstalmentoAffinityDto_InstanciarConPropiedades_DeberiaConservarValores()
    {
        var dto = new InstalmentoAffinityDto
        {
            PaymentInstallmentId = 1,
            ContractId = 100,
            PaymentInstallmentNumber = 2,
            DateToPay = "2024-06-01",
            CreatedDate = "2024-01-01",
            DatePaid = "2024-05-30",
            InstallmentAmount = 50.5m,
            InstallmentStatusName = "Pagado"
        };

        Assert.Equal(1, dto.PaymentInstallmentId);
        Assert.Equal(100, dto.ContractId);
        Assert.Equal(2, dto.PaymentInstallmentNumber);
        Assert.Equal("2024-06-01", dto.DateToPay);
        Assert.Equal("2024-01-01", dto.CreatedDate);
        Assert.Equal("2024-05-30", dto.DatePaid);
        Assert.Equal(50.5m, dto.InstallmentAmount);
        Assert.Equal("Pagado", dto.InstallmentStatusName);
    }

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

    [Fact]
    public void ProductosRequerimientoAffinityRespuesta_InstanciarConStatusDataErrorYMessage_DeberiaConservarValores()
    {
        var data = new List<ProductoRequerimientoAffinityDto>
        {
            new() { ProductId = 1, ProductName = "Plan A" }
        };
        var error = new ErrorInfoDto { Code = 0 };
        var respuesta = new ProductosRequerimientoAffinityRespuesta
        {
            Status = true,
            Data = data,
            Error = error,
            Message = "OK"
        };

        Assert.True(respuesta.Status);
        Assert.NotNull(respuesta.Data);
        Assert.Single(respuesta.Data);
        Assert.Equal(1, respuesta.Data![0].ProductId);
        Assert.NotNull(respuesta.Error);
        Assert.Equal(0, respuesta.Error.Code);
        Assert.Equal("OK", respuesta.Message);
    }

    [Fact]
    public void PagosInstalmentosAffinityDto_InstanciarConListaInstallments_DeberiaConservarValores()
    {
        var instalmentos = new List<InstalmentoAffinityDto>
        {
            new() { PaymentInstallmentId = 1, InstallmentAmount = 25m }
        };
        var dto = new PagosInstalmentosAffinityDto
        {
            Total = 100m,
            TotalPaid = 50m,
            TotalCreditNote = 10m,
            Installments = instalmentos
        };

        Assert.Equal(100m, dto.Total);
        Assert.Equal(50m, dto.TotalPaid);
        Assert.Equal(10m, dto.TotalCreditNote);
        Assert.NotNull(dto.Installments);
        Assert.Single(dto.Installments);
        Assert.Equal(1, dto.Installments[0].PaymentInstallmentId);
        Assert.Equal(25m, dto.Installments[0].InstallmentAmount);
    }

    [Fact]
    public void DependientesAffinityRespuesta_InstanciarConErrorYMessage_DeberiaConservarValores()
    {
        var respuesta = new DependientesAffinityRespuesta
        {
            Status = false,
            Data = null,
            Error = new ErrorInfoDto { Message = "Error" },
            Message = "Fallo en la operación"
        };

        Assert.False(respuesta.Status);
        Assert.Null(respuesta.Data);
        Assert.NotNull(respuesta.Error);
        Assert.Equal("Error", respuesta.Error.Message);
        Assert.Equal("Fallo en la operación", respuesta.Message);
    }

    #region CustomerSupport - Cancelaciones

    [Fact]
    public void CancelacionCustomerSupportDto_InstanciarConPropiedades_DeberiaConservarValores()
    {
        var dto = new CancelacionCustomerSupportDto
        {
            Title = "Cancelación plan",
            CompanyId = 1,
            PlanId = 2,
            CompanyName = "Compañía Test",
            PlanName = "Plan Básico",
            EventDate = "2024-02-15T10:00:00",
            Reason = "Solicitud del cliente",
            User = "usuario@test.com"
        };

        Assert.Equal("Cancelación plan", dto.Title);
        Assert.Equal(1, dto.CompanyId);
        Assert.Equal(2, dto.PlanId);
        Assert.Equal("Compañía Test", dto.CompanyName);
        Assert.Equal("Plan Básico", dto.PlanName);
        Assert.Equal("2024-02-15T10:00:00", dto.EventDate);
        Assert.Equal("Solicitud del cliente", dto.Reason);
        Assert.Equal("usuario@test.com", dto.User);
    }

    [Fact]
    public void CancelacionesCustomerSupportRespuesta_InstanciarConStatusDataErrorYMessage_DeberiaConservarValores()
    {
        var data = new List<CancelacionCustomerSupportDto>
        {
            new() { Title = "Cancelación 1", CompanyId = 1 }
        };
        var respuesta = new CancelacionesCustomerSupportRespuesta
        {
            Status = true,
            Data = data,
            Error = null,
            Message = "OK"
        };

        Assert.True(respuesta.Status);
        Assert.NotNull(respuesta.Data);
        Assert.Single(respuesta.Data);
        Assert.Equal("Cancelación 1", respuesta.Data[0].Title);
        Assert.Null(respuesta.Error);
        Assert.Equal("OK", respuesta.Message);
    }

    [Fact]
    public void ErrorCustomerSupportDto_InstanciarConTodasLasPropiedades_DeberiaConservarValores()
    {
        var dto = new ErrorCustomerSupportDto
        {
            Code = 500,
            Title = "Error interno",
            Message = "Error del servidor",
            DebugMessage = "Stack trace"
        };

        Assert.Equal(500, dto.Code);
        Assert.Equal("Error interno", dto.Title);
        Assert.Equal("Error del servidor", dto.Message);
        Assert.Equal("Stack trace", dto.DebugMessage);
    }

    #endregion
}
