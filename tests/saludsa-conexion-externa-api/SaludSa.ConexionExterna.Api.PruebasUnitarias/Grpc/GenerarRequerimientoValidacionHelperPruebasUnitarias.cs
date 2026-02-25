using SaludSa.ConexionExterna.Api.Grpc;

namespace SaludSa.ConexionExterna.Api.PruebasUnitarias.Grpc;

/// <summary>
/// Pruebas unitarias para <see cref="GenerarRequerimientoValidacionHelper"/>.
/// </summary>
public class GenerarRequerimientoValidacionHelperPruebasUnitarias
{
    private static object CrearRequestValido()
    {
        var nombreCompletoTipo = "SaludSa.Compartido.Grpc.ConexionExterna.GenerarRequerimientoRequest";
        var tipoSolicitud = typeof(ConexionExternaServicioGrpc).Assembly.GetType(nombreCompletoTipo);
        Assert.NotNull(tipoSolicitud);

        var solicitud = Activator.CreateInstance(tipoSolicitud);
        Assert.NotNull(solicitud);

        var tipo = tipoSolicitud;
        tipo.GetProperty("CompanyId")?.SetValue(solicitud, "9");
        tipo.GetProperty("Identificacion")?.SetValue(solicitud, "1306753698");
        tipo.GetProperty("ClientId")?.SetValue(solicitud, "123");
        tipo.GetProperty("TypeRequirementId")?.SetValue(solicitud, "1");
        tipo.GetProperty("RequesterTypeId")?.SetValue(solicitud, "2");
        tipo.GetProperty("ContractId")?.SetValue(solicitud, "456");
        tipo.GetProperty("RelationshipRequester")?.SetValue(solicitud, "Titular");
        tipo.GetProperty("RequesterName")?.SetValue(solicitud, "Juan Pérez");
        tipo.GetProperty("ContactPhone")?.SetValue(solicitud, "0999999999");
        tipo.GetProperty("Observation")?.SetValue(solicitud, "Observación opcional");

        return solicitud;
    }

    private static object CrearRequestConValor(string nombrePropiedad, string? valor)
    {
        var request = CrearRequestValido();
        var tipo = request.GetType();
        var propiedad = tipo.GetProperty(nombrePropiedad);
        if (propiedad != null)
        {
            // Los tipos generados por Protobuf no permiten asignar null en propiedades string.
            // Para simular "null" en pruebas de validación, se usa cadena vacía.
            propiedad.SetValue(request, valor ?? string.Empty);
        }
        return request;
    }

    #region ValidarCamposRequeridos

    [Fact]
    public void ValidarCamposRequeridos_ConTodosLosCamposValidos_DeberiaRetornarListaVacia()
    {
        // Arrange
        dynamic request = CrearRequestValido();

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarCamposRequeridos(request);

        // Assert
        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public void ValidarCamposRequeridos_ConCompanyIdVacio_DeberiaRetornarError()
    {
        // Arrange
        dynamic request = CrearRequestConValor("CompanyId", "");

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarCamposRequeridos(request);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Contains("company_id", resultado[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValidarCamposRequeridos_ConCompanyIdNull_DeberiaRetornarError()
    {
        // Arrange
        dynamic request = CrearRequestConValor("CompanyId", null);

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarCamposRequeridos(request);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Contains("company_id", resultado[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValidarCamposRequeridos_ConIdentificacionVacia_DeberiaRetornarError()
    {
        // Arrange
        dynamic request = CrearRequestConValor("Identificacion", "");

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarCamposRequeridos(request);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Contains("identificacion", resultado[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValidarCamposRequeridos_ConIdentificacionNull_DeberiaRetornarError()
    {
        // Arrange
        dynamic request = CrearRequestConValor("Identificacion", null);

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarCamposRequeridos(request);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Contains("identificacion", resultado[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValidarCamposRequeridos_ConClientIdVacio_DeberiaRetornarError()
    {
        // Arrange
        dynamic request = CrearRequestConValor("ClientId", "");

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarCamposRequeridos(request);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Contains("client_id", resultado[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValidarCamposRequeridos_ConClientIdNull_DeberiaRetornarError()
    {
        // Arrange
        dynamic request = CrearRequestConValor("ClientId", null);

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarCamposRequeridos(request);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Contains("client_id", resultado[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValidarCamposRequeridos_ConTypeRequirementIdVacio_DeberiaRetornarError()
    {
        // Arrange
        dynamic request = CrearRequestConValor("TypeRequirementId", "");

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarCamposRequeridos(request);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Contains("type_requirement_id", resultado[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValidarCamposRequeridos_ConTypeRequirementIdNull_DeberiaRetornarError()
    {
        // Arrange
        dynamic request = CrearRequestConValor("TypeRequirementId", null);

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarCamposRequeridos(request);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Contains("type_requirement_id", resultado[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValidarCamposRequeridos_ConRequesterTypeIdVacio_DeberiaRetornarError()
    {
        // Arrange
        dynamic request = CrearRequestConValor("RequesterTypeId", "");

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarCamposRequeridos(request);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Contains("requester_type_id", resultado[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValidarCamposRequeridos_ConRequesterTypeIdNull_DeberiaRetornarError()
    {
        // Arrange
        dynamic request = CrearRequestConValor("RequesterTypeId", null);

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarCamposRequeridos(request);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Contains("requester_type_id", resultado[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValidarCamposRequeridos_ConContractIdVacio_DeberiaRetornarError()
    {
        // Arrange
        dynamic request = CrearRequestConValor("ContractId", "");

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarCamposRequeridos(request);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Contains("contract_id", resultado[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValidarCamposRequeridos_ConContractIdNull_DeberiaRetornarError()
    {
        // Arrange
        dynamic request = CrearRequestConValor("ContractId", null);

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarCamposRequeridos(request);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Contains("contract_id", resultado[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValidarCamposRequeridos_ConRelationshipRequesterVacio_DeberiaRetornarError()
    {
        // Arrange
        dynamic request = CrearRequestConValor("RelationshipRequester", "");

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarCamposRequeridos(request);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Contains("relationship_requester", resultado[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValidarCamposRequeridos_ConRelationshipRequesterNull_DeberiaRetornarError()
    {
        // Arrange
        dynamic request = CrearRequestConValor("RelationshipRequester", null);

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarCamposRequeridos(request);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Contains("relationship_requester", resultado[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValidarCamposRequeridos_ConRequesterNameVacio_DeberiaRetornarError()
    {
        // Arrange
        dynamic request = CrearRequestConValor("RequesterName", "");

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarCamposRequeridos(request);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Contains("requester_name", resultado[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValidarCamposRequeridos_ConRequesterNameNull_DeberiaRetornarError()
    {
        // Arrange
        dynamic request = CrearRequestConValor("RequesterName", null);

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarCamposRequeridos(request);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Contains("requester_name", resultado[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValidarCamposRequeridos_ConContactPhoneVacio_DeberiaRetornarError()
    {
        // Arrange
        dynamic request = CrearRequestConValor("ContactPhone", "");

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarCamposRequeridos(request);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Contains("contact_phone", resultado[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValidarCamposRequeridos_ConContactPhoneNull_DeberiaRetornarError()
    {
        // Arrange
        dynamic request = CrearRequestConValor("ContactPhone", null);

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarCamposRequeridos(request);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Contains("contact_phone", resultado[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValidarCamposRequeridos_ConObservationOpcional_DeberiaPermitirVacio()
    {
        // Arrange
        dynamic request = CrearRequestConValor("Observation", "");

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarCamposRequeridos(request);

        // Assert
        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public void ValidarCamposRequeridos_ConMultiplesCamposVacios_DeberiaRetornarMultiplesErrores()
    {
        // Arrange
        var request = CrearRequestValido();
        var tipo = request.GetType();
        tipo.GetProperty("CompanyId")?.SetValue(request, "");
        tipo.GetProperty("Identificacion")?.SetValue(request, "");
        tipo.GetProperty("ClientId")?.SetValue(request, "");

        // Act
        dynamic requestDynamic = request;
        var resultado = GenerarRequerimientoValidacionHelper.ValidarCamposRequeridos(requestDynamic);

        // Assert
        Assert.NotNull(resultado);
        var erroresList = (List<string>)resultado;
        Assert.Equal(3, erroresList.Count);
        Assert.Contains(erroresList, e => e.Contains("company_id", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(erroresList, e => e.Contains("identificacion", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(erroresList, e => e.Contains("client_id", StringComparison.OrdinalIgnoreCase));
    }

    #endregion

    #region ValidarYConvertirIds

    [Fact]
    public void ValidarYConvertirIds_ConTodosLosIdsValidos_DeberiaRetornarListaVacia()
    {
        // Arrange
        dynamic request = CrearRequestValido();

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarYConvertirIds(
            request,
            out int companyId,
            out int clientId,
            out int typeRequirementId,
            out int requesterTypeId,
            out int contractId);

        // Assert
        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        Assert.Equal(9, companyId);
        Assert.Equal(123, clientId);
        Assert.Equal(1, typeRequirementId);
        Assert.Equal(2, requesterTypeId);
        Assert.Equal(456, contractId);
    }

    [Fact]
    public void ValidarYConvertirIds_ConCompanyIdInvalido_DeberiaRetornarError()
    {
        // Arrange
        dynamic request = CrearRequestConValor("CompanyId", "abc");

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarYConvertirIds(
            request,
            out int companyId,
            out int clientId,
            out int typeRequirementId,
            out int requesterTypeId,
            out int contractId);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Contains("company_id", resultado[0], StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, companyId);
    }

    [Fact]
    public void ValidarYConvertirIds_ConCompanyIdNoNumerico_DeberiaRetornarError()
    {
        // Arrange
        dynamic request = CrearRequestConValor("CompanyId", "no-numero");

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarYConvertirIds(
            request,
            out int companyId,
            out int clientId,
            out int typeRequirementId,
            out int requesterTypeId,
            out int contractId);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Contains("company_id", resultado[0], StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, companyId);
    }

    [Fact]
    public void ValidarYConvertirIds_ConCompanyIdCero_DeberiaRetornarError()
    {
        // Arrange
        dynamic request = CrearRequestConValor("CompanyId", "0");

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarYConvertirIds(
            request,
            out int companyId,
            out int clientId,
            out int typeRequirementId,
            out int requesterTypeId,
            out int contractId);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Contains("company_id", resultado[0], StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, companyId);
    }

    [Fact]
    public void ValidarYConvertirIds_ConCompanyIdNegativo_DeberiaRetornarError()
    {
        // Arrange
        dynamic request = CrearRequestConValor("CompanyId", "-5");

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarYConvertirIds(
            request,
            out int companyId,
            out int clientId,
            out int typeRequirementId,
            out int requesterTypeId,
            out int contractId);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Contains("company_id", resultado[0], StringComparison.OrdinalIgnoreCase);
        Assert.Equal(-5, companyId);
    }

    [Fact]
    public void ValidarYConvertirIds_ConClientIdInvalido_DeberiaRetornarError()
    {
        // Arrange
        dynamic request = CrearRequestConValor("ClientId", "invalid");

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarYConvertirIds(
            request,
            out int companyId,
            out int clientId,
            out int typeRequirementId,
            out int requesterTypeId,
            out int contractId);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Contains("client_id", resultado[0], StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, clientId);
    }

    [Fact]
    public void ValidarYConvertirIds_ConClientIdNoNumerico_DeberiaRetornarError()
    {
        // Arrange
        dynamic request = CrearRequestConValor("ClientId", "abc123");

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarYConvertirIds(
            request,
            out int companyId,
            out int clientId,
            out int typeRequirementId,
            out int requesterTypeId,
            out int contractId);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Contains("client_id", resultado[0], StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, clientId);
    }

    [Fact]
    public void ValidarYConvertirIds_ConClientIdCero_DeberiaRetornarError()
    {
        // Arrange
        dynamic request = CrearRequestConValor("ClientId", "0");

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarYConvertirIds(
            request,
            out int companyId,
            out int clientId,
            out int typeRequirementId,
            out int requesterTypeId,
            out int contractId);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Contains("client_id", resultado[0], StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, clientId);
    }

    [Fact]
    public void ValidarYConvertirIds_ConTypeRequirementIdInvalido_DeberiaRetornarError()
    {
        // Arrange
        dynamic request = CrearRequestConValor("TypeRequirementId", "x");

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarYConvertirIds(
            request,
            out int companyId,
            out int clientId,
            out int typeRequirementId,
            out int requesterTypeId,
            out int contractId);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Contains("type_requirement_id", resultado[0], StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, typeRequirementId);
    }

    [Fact]
    public void ValidarYConvertirIds_ConRequesterTypeIdInvalido_DeberiaRetornarError()
    {
        // Arrange
        dynamic request = CrearRequestConValor("RequesterTypeId", "invalid");

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarYConvertirIds(
            request,
            out int companyId,
            out int clientId,
            out int typeRequirementId,
            out int requesterTypeId,
            out int contractId);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Contains("requester_type_id", resultado[0], StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, requesterTypeId);
    }

    [Fact]
    public void ValidarYConvertirIds_ConContractIdInvalido_DeberiaRetornarError()
    {
        // Arrange
        dynamic request = CrearRequestConValor("ContractId", "not-a-number");

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarYConvertirIds(
            request,
            out int companyId,
            out int clientId,
            out int typeRequirementId,
            out int requesterTypeId,
            out int contractId);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Contains("contract_id", resultado[0], StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, contractId);
    }

    [Fact]
    public void ValidarYConvertirIds_ConMultiplesIdsInvalidos_DeberiaRetornarMultiplesErrores()
    {
        // Arrange
        var request = CrearRequestValido();
        var tipo = request.GetType();
        tipo.GetProperty("CompanyId")?.SetValue(request, "abc");
        tipo.GetProperty("ClientId")?.SetValue(request, "0");
        tipo.GetProperty("TypeRequirementId")?.SetValue(request, "-1");
        tipo.GetProperty("ContractId")?.SetValue(request, "xyz");

        // Act
        dynamic requestDynamic = request;
        var resultado = GenerarRequerimientoValidacionHelper.ValidarYConvertirIds(
            requestDynamic,
            out int companyId,
            out int clientId,
            out int typeRequirementId,
            out int requesterTypeId,
            out int contractId);

        // Assert
        Assert.NotNull(resultado);
        var erroresList = (List<string>)resultado;
        Assert.Equal(4, erroresList.Count);
        Assert.Contains(erroresList, e => e.Contains("company_id", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(erroresList, e => e.Contains("client_id", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(erroresList, e => e.Contains("type_requirement_id", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(erroresList, e => e.Contains("contract_id", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ValidarYConvertirIds_ConIdsValidos_DeberiaConvertirCorrectamente()
    {
        // Arrange
        var request = CrearRequestValido();
        var tipo = request.GetType();
        tipo.GetProperty("CompanyId")?.SetValue(request, "100");
        tipo.GetProperty("ClientId")?.SetValue(request, "200");
        tipo.GetProperty("TypeRequirementId")?.SetValue(request, "5");
        tipo.GetProperty("RequesterTypeId")?.SetValue(request, "10");
        tipo.GetProperty("ContractId")?.SetValue(request, "300");

        // Act
        dynamic requestDynamic = request;
        var resultado = GenerarRequerimientoValidacionHelper.ValidarYConvertirIds(
            requestDynamic,
            out int companyId,
            out int clientId,
            out int typeRequirementId,
            out int requesterTypeId,
            out int contractId);

        // Assert
        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        Assert.Equal(100, companyId);
        Assert.Equal(200, clientId);
        Assert.Equal(5, typeRequirementId);
        Assert.Equal(10, requesterTypeId);
        Assert.Equal(300, contractId);
    }

    #endregion

    #region ValidarTodo

    [Fact]
    public void ValidarTodo_ConRequestValido_DeberiaRetornarListaVacia()
    {
        // Arrange
        dynamic request = CrearRequestValido();

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarTodo(
            request,
            out int companyId,
            out int clientId,
            out int typeRequirementId,
            out int requesterTypeId,
            out int contractId);

        // Assert
        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        Assert.Equal(9, companyId);
        Assert.Equal(123, clientId);
        Assert.Equal(1, typeRequirementId);
        Assert.Equal(2, requesterTypeId);
        Assert.Equal(456, contractId);
    }

    [Fact]
    public void ValidarTodo_ConCamposRequeridosVacios_DeberiaRetornarErroresSinConvertirIds()
    {
        // Arrange
        var request = CrearRequestValido();
        var tipo = request.GetType();
        tipo.GetProperty("CompanyId")?.SetValue(request, "");
        tipo.GetProperty("Identificacion")?.SetValue(request, "");

        // Act
        dynamic requestDynamic = request;
        var resultado = GenerarRequerimientoValidacionHelper.ValidarTodo(
            requestDynamic,
            out int companyId,
            out int clientId,
            out int typeRequirementId,
            out int requesterTypeId,
            out int contractId);

        // Assert
        Assert.NotNull(resultado);
        var erroresList = (List<string>)resultado;
        Assert.Equal(2, erroresList.Count);
        Assert.Contains(erroresList, e => e.Contains("company_id", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(erroresList, e => e.Contains("identificacion", StringComparison.OrdinalIgnoreCase));
        // Los IDs deben estar en 0 porque no se intentó convertir
        Assert.Equal(0, companyId);
        Assert.Equal(0, clientId);
        Assert.Equal(0, typeRequirementId);
        Assert.Equal(0, requesterTypeId);
        Assert.Equal(0, contractId);
    }

    [Fact]
    public void ValidarTodo_ConCamposRequeridosValidosPeroIdsInvalidos_DeberiaRetornarErroresDeConversion()
    {
        // Arrange
        var request = CrearRequestValido();
        var tipo = request.GetType();
        tipo.GetProperty("CompanyId")?.SetValue(request, "abc");
        tipo.GetProperty("ClientId")?.SetValue(request, "0");
        tipo.GetProperty("ContractId")?.SetValue(request, "xyz");

        // Act
        dynamic requestDynamic = request;
        var resultado = GenerarRequerimientoValidacionHelper.ValidarTodo(
            requestDynamic,
            out int companyId,
            out int clientId,
            out int typeRequirementId,
            out int requesterTypeId,
            out int contractId);

        // Assert
        Assert.NotNull(resultado);
        var erroresList = (List<string>)resultado;
        Assert.Equal(3, erroresList.Count);
        Assert.Contains(erroresList, e => e.Contains("company_id", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(erroresList, e => e.Contains("client_id", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(erroresList, e => e.Contains("contract_id", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ValidarTodo_ConRequestCompletamenteValido_DeberiaRetornarListaVaciaYConvertirIds()
    {
        // Arrange
        dynamic request = CrearRequestValido();

        // Act
        var resultado = GenerarRequerimientoValidacionHelper.ValidarTodo(
            request,
            out int companyId,
            out int clientId,
            out int typeRequirementId,
            out int requesterTypeId,
            out int contractId);

        // Assert
        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        Assert.Equal(9, companyId);
        Assert.Equal(123, clientId);
        Assert.Equal(1, typeRequirementId);
        Assert.Equal(2, requesterTypeId);
        Assert.Equal(456, contractId);
    }

    #endregion
}
