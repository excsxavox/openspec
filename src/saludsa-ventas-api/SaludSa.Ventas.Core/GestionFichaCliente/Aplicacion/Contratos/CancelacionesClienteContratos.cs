namespace SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

/// <summary>
/// Request para consultar cancelaciones de contrato de un cliente
/// </summary>
public record ConsultarCancelacionesClienteRequest(Guid IdCliente);

/// <summary>
/// Response con la lista de cancelaciones del cliente
/// </summary>
public record ConsultarCancelacionesClienteResponse(List<CancelacionClienteDto> Cancelaciones);

/// <summary>
/// DTO que representa una cancelación de contrato de un cliente
/// </summary>
public record CancelacionClienteDto(
    Guid Id,
    Guid IdCliente,
    string? NumeroPoliza,
    string? Motivo,
    DateTime? FechaCancelacion);
