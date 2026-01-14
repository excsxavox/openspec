namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;

/// <summary>
/// Request para consultar intervinientes completos con filtros y paginación opcional
/// (Renombrado de Persona para mejor entendimiento de negocio)
/// </summary>
public record ConsultarIntervinientesCompletasRequest(
    Guid IdCompania,  // Requerido
    Guid? IdIntervinientes = null,
    Guid? IdClientes = null,  // Buscar por ID de cliente
    string? NumeroIdentificacion = null,  // Buscar por número de identificación
    string? Nombres = null,
    string? Apellidos = null,
    string? IdCatTipoIdentificacion = null,
    string? IdCatProvincia = null,
    string? IdCatCiudad = null);
