namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;

/// <summary>
/// Request para consultar personas completas con filtros y paginación opcional
/// </summary>
public record ConsultarPersonasCompletasRequest(
    Guid IdCompania,  // Requerido
    Guid? IdPersonas = null,
    Guid? IdClientes = null,  // Buscar por ID de cliente
    string? NumeroIdentificacion = null,  // Buscar por número de identificación
    string? Nombres = null,
    string? Apellidos = null,
    string? IdCatTipoIdentificacion = null,
    string? IdCatProvincia = null,
    string? IdCatCiudad = null);
