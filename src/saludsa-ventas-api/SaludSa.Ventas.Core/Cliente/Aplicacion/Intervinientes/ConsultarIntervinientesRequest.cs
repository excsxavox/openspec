namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;

/// <summary>
/// Request para consultar intervinientes con filtros y paginación opcional
/// (Renombrado de Persona para mejor entendimiento de negocio)
/// </summary>
public record ConsultarIntervinientesRequest(
    string? NumeroIdentificacion = null,
    string? Nombres = null,
    string? Apellidos = null,
    string? IdCatTipoIdentificacion = null,
    string? IdCatProvincia = null,
    string? IdCatCiudad = null);
