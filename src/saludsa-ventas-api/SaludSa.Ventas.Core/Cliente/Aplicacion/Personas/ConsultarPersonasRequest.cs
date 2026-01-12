namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;

/// <summary>
/// Request para consultar personas con filtros y paginación opcional
/// </summary>
public record ConsultarPersonasRequest(
    string? NumeroIdentificacion = null,
    string? Nombres = null,
    string? Apellidos = null,
    Guid? IdCatTipoIdentificacion = null,
    Guid? IdCatProvincia = null,
    Guid? IdCatCiudad = null);
