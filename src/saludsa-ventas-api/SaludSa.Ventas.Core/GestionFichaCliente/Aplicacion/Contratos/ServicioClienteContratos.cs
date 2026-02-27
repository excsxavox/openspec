namespace SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

/// <summary>
/// Request para consultar servicios al cliente.
/// Para consumir CustomerSupport getAssistanceServicesByClientCompany usar ClientIdentification y AssistanceCompanyId.
/// </summary>
public record ConsultarServicioClienteRequest(
    Guid? IdCliente = null,
    string? ClientIdentification = null,
    string? AssistanceCompanyId = null);

/// <summary>
/// DTO que representa un servicio al cliente (uso interno o consultas por idCliente).
/// </summary>
public record ServicioClienteDto(
    Guid Id,
    string? TipoServicio,
    string? Descripcion,
    string? Estado,
    DateTime? FechaRegistro);
