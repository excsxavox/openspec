namespace SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

/// <summary>
/// Request para consultar siniestros de un cliente
/// </summary>
public record ConsultarSiniestrosClienteRequest(Guid IdCliente);

/// <summary>
/// Response con la lista de siniestros del cliente
/// </summary>
public record ConsultarSiniestrosClienteResponse(List<SiniestroClienteDto> Siniestros);

/// <summary>
/// DTO que representa un siniestro de un cliente
/// </summary>
public record SiniestroClienteDto(
    Guid Id,
    Guid IdCliente,
    string? NumeroSiniestro,
    string? Estado,
    DateTime? FechaReporte);
