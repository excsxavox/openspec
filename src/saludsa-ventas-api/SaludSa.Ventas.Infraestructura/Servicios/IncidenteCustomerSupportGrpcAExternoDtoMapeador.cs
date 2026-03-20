using SaludSa.Compartido.Grpc.ConexionExterna;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Mapea mensajes gRPC de incidentes CustomerSupport al DTO expuesto por HTTP.
/// Evita serializar tipos <see cref="IncidenteCustomerSupportDto"/> de protobuf en la ficha call center
/// (donde <c>incidentNumber</c> podía emitirse como entero 0 por desajuste de contrato o serialización).
/// </summary>
internal static class IncidenteCustomerSupportGrpcAExternoDtoMapeador
{
    /// <summary>
    /// Convierte un incidente gRPC al DTO de dominio usado en las respuestas JSON de Ventas API.
    /// </summary>
    public static IncidenteExternoDto AExternoDto(IncidenteCustomerSupportDto incidente)
    {
        return new IncidenteExternoDto
        {
            Title = incidente.Title ?? string.Empty,
            Status = incidente.Status ?? string.Empty,
            NotificationDate = incidente.NotificationDate ?? string.Empty,
            IncidentDate = incidente.IncidentDate ?? string.Empty,
            IncidentNumber = incidente.IncidentNumber ?? string.Empty,
            CompanyId = incidente.CompanyId,
            CompanyName = incidente.CompanyName ?? string.Empty,
            PlanId = incidente.PlanId,
            PlanName = incidente.PlanName ?? string.Empty,
            Observation = incidente.Observation ?? string.Empty,
            Operator = incidente.OperatorName ?? string.Empty,
            EntryDate = incidente.EntryDate ?? string.Empty
        };
    }

    /// <summary>
    /// Mapea la lista de incidentes gRPC a DTOs de API.
    /// </summary>
    public static List<IncidenteExternoDto> AListaExternoDto(IEnumerable<IncidenteCustomerSupportDto> incidentes) =>
        incidentes.Select(AExternoDto).ToList();
}
