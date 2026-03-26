using System.Text.Json;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

namespace SaludSa.ConexionExterna.Core.PruebasUnitarias.Aplicacion.Contratos;

/// <summary>
/// Pruebas unitarias para los DTOs y contratos de Affinity (cobertura de tipos).
/// </summary>
public class AffinityContratosPruebasUnitarias
{
    [Fact]
    public void DependienteAffinityDto_DeberiaInicializarPropiedadesPorDefecto()
    {
        var dto = new DependienteAffinityDto
        {
            Dependent_id = 1,
            Identification = "123",
            Names = "Juan",
            Surnames = "Perez"
        };
        Assert.Equal(1, dto.Dependent_id);
        Assert.Equal("123", dto.Identification);
        Assert.Equal("Juan", dto.Names);
        Assert.Equal("Perez", dto.Surnames);
    }

    [Fact]
    public void DependientesAffinityRespuesta_DeberiaInicializarStatusYData()
    {
        var respuesta = new DependientesAffinityRespuesta { Status = true, Data = [] };
        Assert.True(respuesta.Status);
        Assert.NotNull(respuesta.Data);
        Assert.Empty(respuesta.Data);
    }

    [Fact]
    public void ErrorInfoDto_DeberiaInicializarMessage()
    {
        var dto = new ErrorInfoDto { Message = "Error" };
        Assert.Equal("Error", dto.Message);
    }

    [Fact]
    public void ObtenerProductosRequerimientoResultado_DeberiaInicializarPropiedades()
    {
        var resultado = new ObtenerProductosRequerimientoResultado
        {
            Exito = true,
            Mensaje = "OK",
            Productos = []
        };
        Assert.True(resultado.Exito);
        Assert.Equal("OK", resultado.Mensaje);
        Assert.NotNull(resultado.Productos);
    }

    [Fact]
    public void ProductoRequerimientoItemDto_DeberiaInicializarPropiedades()
    {
        var dto = new ProductoRequerimientoItemDto
        {
            Plan = "Plan A",
            ClientId = 10,
            StartDate = "2024-01-01",
            EndDate = "2024-12-31",
            ContractId = 1,
            CertificateNumber = "CERT-001"
        };
        Assert.Equal("Plan A", dto.Plan);
        Assert.Equal(10, dto.ClientId);
        Assert.Equal(1, dto.ContractId);
        Assert.Equal("CERT-001", dto.CertificateNumber);
    }

    [Fact]
    public void GenerarRequerimientoAffinityRequest_DeberiaInicializarPropiedades()
    {
        var request = new GenerarRequerimientoAffinityRequest
        {
            CompanyId = 1,
            Identification = "123",
            ClientId = 2,
            TypeRequirementId = 1,
            ContractId = 3
        };
        Assert.Equal(1, request.CompanyId);
        Assert.Equal("123", request.Identification);
        Assert.Equal(2, request.ClientId);
        Assert.Equal(3, request.ContractId);
    }

    [Fact]
    public void GenerarRequerimientoAffinityRespuesta_DeberiaInicializarStatusYData()
    {
        var respuesta = new GenerarRequerimientoAffinityRespuesta
        {
            Status = true,
            Data = new GenerarRequerimientoAffinityDto { RequirementFlowEventId = 42 }
        };
        Assert.True(respuesta.Status);
        Assert.NotNull(respuesta.Data);
        Assert.Equal(42, respuesta.Data!.RequirementFlowEventId);
    }

    [Fact]
    public void ApiRespuestaAffinityDto_DeberiaInicializarPropiedades()
    {
        var respuesta = new ApiRespuestaAffinityDto<List<DependienteAffinityDto>>
        {
            Status = true,
            Data = [],
            Error = null,
            Message = "OK"
        };
        Assert.True(respuesta.Status);
        Assert.NotNull(respuesta.Data);
        Assert.Empty(respuesta.Data);
        Assert.Null(respuesta.Error);
        Assert.Equal("OK", respuesta.Message);
    }

    [Fact]
    public void ApiRespuestaAffinityPascalDto_DeberiaInicializarPropiedades()
    {
        var data = new PagosInstalmentosAffinityDto { Total = 100, TotalPaid = 50, TotalCreditNote = 0, Installments = [] };
        var respuesta = new PagosInstalmentosAffinityRespuesta { Status = true, Data = data, Error = null, Message = null };
        Assert.True(respuesta.Status);
        Assert.NotNull(respuesta.Data);
        Assert.Equal(100, respuesta.Data!.Total);
        Assert.Equal(50, respuesta.Data.TotalPaid);
    }

    [Fact]
    public void ApiRespuestaCustomerSupportDto_DeberiaInicializarPropiedades()
    {
        var respuesta = new CancelacionesCustomerSupportRespuesta
        {
            Status = true,
            Data = [],
            Error = null,
            Message = "OK"
        };
        Assert.True(respuesta.Status);
        Assert.NotNull(respuesta.Data);
        Assert.Empty(respuesta.Data);
    }

    [Fact]
    public void ApiRespuestaCustomerSupportConAtributosDto_DeberiaInicializarPropiedades()
    {
        var respuesta = new IncidentesCustomerSupportRespuesta
        {
            Status = true,
            Data = [],
            Error = null,
            Message = null
        };
        Assert.True(respuesta.Status);
        Assert.NotNull(respuesta.Data);
    }

    [Fact]
    public void WelcomeCampaignCustomerSupportRespuesta_DeberiaInicializarRegistros()
    {
        var respuesta = new WelcomeCampaignCustomerSupportRespuesta
        {
            Status = true,
            Data = [],
            Registros = [new WelcomeCampaignCustomerSupportDto { Title = "Campaign", CompanyName = "Test", PlanName = "Plan", Operator = "Op", EntryDate = "2024-01-01", Observation = "" }],
            Error = null,
            Message = null
        };
        Assert.True(respuesta.Status);
        Assert.NotNull(respuesta.Registros);
        Assert.Single(respuesta.Registros);
        Assert.Equal("Campaign", respuesta.Registros![0].Title);
    }

    [Fact]
    public void PagosInstalmentosAffinityDto_DeserializaTotalSinJsonPropertyName()
    {
        var json = """{"Total":99.5,"Total_paid":10,"total_credit_note":1,"Installments":[]}""";
        var d = JsonSerializer.Deserialize<PagosInstalmentosAffinityDto>(json);
        Assert.NotNull(d);
        Assert.Equal(99.5m, d.Total);
        Assert.Equal(10m, d.TotalPaid);
        Assert.Empty(d.Installments);
    }
}
