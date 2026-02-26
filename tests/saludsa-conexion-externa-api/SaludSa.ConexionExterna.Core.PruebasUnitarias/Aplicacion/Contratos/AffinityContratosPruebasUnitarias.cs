using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

namespace SaludSa.ConexionExterna.Core.PruebasUnitarias.Aplicacion.Contratos;

/// <summary>
/// Pruebas unitarias para los DTOs y records de <see cref="AffinityContratos"/> (AffinityContratos.cs).
/// Verifica que los contratos se puedan instanciar y que las propiedades conserven los valores asignados.
/// </summary>
public class AffinityContratosPruebasUnitarias
{
    [Fact]
    public void DependienteAffinityDto_InstanciarConPropiedades_DeberiaConservarValores()
    {
        var dto = new DependienteAffinityDto
        {
            Dependent_id = 1,
            Identification = "1234567890",
            Names = "Juan",
            Surnames = "Perez",
            Relationship = "Hijo",
            Gender = "M",
            Age = 10
        };

        Assert.Equal(1, dto.Dependent_id);
        Assert.Equal("1234567890", dto.Identification);
        Assert.Equal("Juan", dto.Names);
        Assert.Equal("Perez", dto.Surnames);
        Assert.Equal("Hijo", dto.Relationship);
        Assert.Equal("M", dto.Gender);
        Assert.Equal(10, dto.Age);
    }

    [Fact]
    public void DependientesAffinityRespuesta_InstanciarConStatusYData_DeberiaConservarValores()
    {
        var data = new List<DependienteAffinityDto> { new() { Dependent_id = 1, Names = "A" } };
        var respuesta = new DependientesAffinityRespuesta { Status = true, Data = data };

        Assert.True(respuesta.Status);
        Assert.NotNull(respuesta.Data);
        Assert.Single(respuesta.Data);
        Assert.Equal(1, respuesta.Data[0].Dependent_id);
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
            StateContractName = "Activo"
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
            ContractId = 2,
            CertificateNumber = "CERT-002",
            StateContractName = "Vigente"
        };

        Assert.Equal(1, dto.ProductId);
        Assert.Equal("Producto Test", dto.ProductName);
        Assert.Equal(3, dto.PlanId);
        Assert.Equal("Plan Test", dto.PlanName);
        Assert.Equal(1, dto.ClientId);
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
            ContactPhone = "0999999999"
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
    public void InstalmentoAffinityDto_InstanciarConPropiedades_DeberiaConservarValores()
    {
        var dto = new InstalmentoAffinityDto
        {
            PaymentInstallmentId = 1,
            ContractId = 100,
            PaymentInstallmentNumber = 2,
            InstallmentAmount = 50.5m
        };

        Assert.Equal(1, dto.PaymentInstallmentId);
        Assert.Equal(100, dto.ContractId);
        Assert.Equal(2, dto.PaymentInstallmentNumber);
        Assert.Equal(50.5m, dto.InstallmentAmount);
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
