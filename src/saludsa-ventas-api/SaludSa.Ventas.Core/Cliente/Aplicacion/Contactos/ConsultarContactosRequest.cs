namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;

/// <summary>
/// Request para consultar contactos con filtros y paginación opcional
/// </summary>
public record ConsultarContactosRequest(
    string? Identificacion = null,
    string? Nombres = null,
    string? Apellidos = null);
