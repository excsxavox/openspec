namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;

/// <summary>
/// Request para consultar clientes con filtros y paginación opcional
/// </summary>
public record ConsultarClientesRequest(
    Guid? IdPersona = null,
    Guid? IdCatGenero = null,
    Guid? IdCatEstadoCivil = null,
    Guid? IdCatProvinciaResidencia = null,
    Guid? IdCatCiudadResidencia = null);
