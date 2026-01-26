namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;

/// <summary>
/// Request para buscar clientes por nombres/apellidos y número de identificación (búsqueda LIKE)
/// </summary>
public record BuscarClientesRequest(
    Guid IdCompania,  // Obligatorio
    string? NombresApellidos = null,  // Búsqueda LIKE en Nombres + Apellidos del Interviniente relacionado
    string? NumeroIdentificacion = null);  // Búsqueda LIKE en NumeroIdentificacion del Interviniente relacionado
