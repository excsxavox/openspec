namespace SaludSa.ConexionExterna.Api.Grpc;

/// <summary>
/// Helper para validar requests de generación de requerimiento desde gRPC
/// Centraliza la lógica de validación y reduce duplicación de código
/// Nota: Este helper está en el proyecto Api para usar los tipos generados localmente del proto
/// </summary>
public static class GenerarRequerimientoValidacionHelper
{
    /// <summary>
    /// Valida todos los campos requeridos del request gRPC
    /// </summary>
    /// <param name="request">Request gRPC a validar</param>
    /// <returns>Lista de mensajes de error. Si está vacía, la validación pasó.</returns>
    public static List<string> ValidarCamposRequeridos(dynamic request)
    {
        var errores = new List<string>();

        if (string.IsNullOrWhiteSpace(request.CompanyId))
        {
            errores.Add("El company_id es requerido");
        }

        if (string.IsNullOrWhiteSpace(request.Identificacion))
        {
            errores.Add("La identificacion es requerida");
        }

        if (string.IsNullOrWhiteSpace(request.ClientId))
        {
            errores.Add("El client_id es requerido");
        }

        if (string.IsNullOrWhiteSpace(request.TypeRequirementId))
        {
            errores.Add("El type_requirement_id es requerido");
        }

        if (string.IsNullOrWhiteSpace(request.RequesterTypeId))
        {
            errores.Add("El requester_type_id es requerido");
        }

        if (string.IsNullOrWhiteSpace(request.ContractId))
        {
            errores.Add("El contract_id es requerido");
        }

        if (string.IsNullOrWhiteSpace(request.RelationshipRequester))
        {
            errores.Add("El relationship_requester es requerido");
        }

        if (string.IsNullOrWhiteSpace(request.RequesterName))
        {
            errores.Add("El requester_name es requerido");
        }

        if (string.IsNullOrWhiteSpace(request.ContactPhone))
        {
            errores.Add("El contact_phone es requerido");
        }

        // observation es opcional - no se valida

        return errores;
    }

    /// <summary>
    /// Valida y convierte los campos de tipo ID (string) a int
    /// </summary>
    /// <param name="request">Request gRPC a validar</param>
    /// <param name="companyId">ID de compañía convertido (salida)</param>
    /// <param name="clientId">ID de cliente convertido (salida)</param>
    /// <param name="typeRequirementId">ID de tipo de requerimiento convertido (salida)</param>
    /// <param name="requesterTypeId">ID de tipo de solicitante convertido (salida)</param>
    /// <param name="contractId">ID de contrato convertido (salida)</param>
    /// <returns>Lista de mensajes de error. Si está vacía, la conversión fue exitosa.</returns>
    public static List<string> ValidarYConvertirIds(
        dynamic request,
        out int companyId,
        out int clientId,
        out int typeRequirementId,
        out int requesterTypeId,
        out int contractId)
    {
        var errores = new List<string>();
        companyId = 0;
        clientId = 0;
        typeRequirementId = 0;
        requesterTypeId = 0;
        contractId = 0;

        if (!int.TryParse(request.CompanyId, out companyId) || companyId <= 0)
        {
            errores.Add("El company_id debe ser un número entero válido mayor que cero");
        }

        if (!int.TryParse(request.ClientId, out clientId) || clientId <= 0)
        {
            errores.Add("El client_id debe ser un número entero válido mayor que cero");
        }

        if (!int.TryParse(request.TypeRequirementId, out typeRequirementId) || typeRequirementId <= 0)
        {
            errores.Add("El type_requirement_id debe ser un número entero válido mayor que cero");
        }

        if (!int.TryParse(request.RequesterTypeId, out requesterTypeId) || requesterTypeId <= 0)
        {
            errores.Add("El requester_type_id debe ser un número entero válido mayor que cero");
        }

        if (!int.TryParse(request.ContractId, out contractId) || contractId <= 0)
        {
            errores.Add("El contract_id debe ser un número entero válido mayor que cero");
        }

        return errores;
    }

    /// <summary>
    /// Valida todos los campos y convierte los IDs en una sola operación
    /// </summary>
    /// <param name="request">Request gRPC a validar</param>
    /// <param name="companyId">ID de compañía convertido (salida)</param>
    /// <param name="clientId">ID de cliente convertido (salida)</param>
    /// <param name="typeRequirementId">ID de tipo de requerimiento convertido (salida)</param>
    /// <param name="requesterTypeId">ID de tipo de solicitante convertido (salida)</param>
    /// <param name="contractId">ID de contrato convertido (salida)</param>
    /// <returns>Lista de mensajes de error. Si está vacía, la validación pasó.</returns>
    public static List<string> ValidarTodo(
        dynamic request,
        out int companyId,
        out int clientId,
        out int typeRequirementId,
        out int requesterTypeId,
        out int contractId)
    {
        var errores = new List<string>();

        // Validar campos requeridos
        errores.AddRange(ValidarCamposRequeridos(request));

        // Si hay errores en campos requeridos, no intentar convertir IDs
        if (errores.Count > 0)
        {
            companyId = 0;
            clientId = 0;
            typeRequirementId = 0;
            requesterTypeId = 0;
            contractId = 0;
            return errores;
        }

        // Validar y convertir IDs
        errores.AddRange(ValidarYConvertirIds(
            request,
            out companyId,
            out clientId,
            out typeRequirementId,
            out requesterTypeId,
            out contractId));

        return errores;
    }
}
