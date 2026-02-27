namespace SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

/// <summary>
/// Request para consultar controles de calidad de un cliente
/// </summary>
public record ConsultarControlCalidadClienteRequest(Guid IdCliente);

/// <summary>
/// Response con la lista de controles de calidad del cliente
/// </summary>
public record ConsultarControlCalidadClienteResponse(List<ControlCalidadClienteDto> Controles);

/// <summary>
/// DTO que representa un control de calidad asociado a un cliente
/// </summary>
public record ControlCalidadClienteDto(
    Guid Id,
    Guid IdCliente,
    string? Descripcion,
    string? Estado,
    DateTime? FechaEvaluacion);
