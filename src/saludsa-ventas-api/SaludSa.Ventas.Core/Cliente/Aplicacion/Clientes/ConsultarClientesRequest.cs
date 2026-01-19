namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;

/// <summary>
/// Request para consultar clientes con filtros y paginación opcional
/// </summary>
public record ConsultarClientesRequest(
    Guid? IdInterviniente = null,
    string? IdCatGenero = null,
    string? IdCatEstadoCivil = null,
    string? IdCatProvinciaResidencia = null,
    string? IdCatCiudadResidencia = null);
