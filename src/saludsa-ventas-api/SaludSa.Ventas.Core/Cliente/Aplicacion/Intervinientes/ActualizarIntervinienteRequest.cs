namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;

/// <summary>
/// Request para actualizar un interviniente existente
/// (Renombrado de Persona para mejor entendimiento de negocio)
/// </summary>
public record ActualizarIntervinienteRequest(
    Guid IdIntervinientes,
    string IdCatTipoIdentificacion,
    string IdCatProvincia,
    string IdCatCiudad,
    string Direccion,
    string Telefono,
    string CorreoElectronico,
    string? NumeroIdentificacion = null,  // Nullable para permitir empresas
    string? Nombres = null,  // Nullable para permitir empresas
    string? Apellidos = null,  // Nullable para permitir empresas
    string? RazonSocial = null,  // Para empresas
    string? NombreComercial = null,  // Para empresas
    string? GiroNegocio = null,  // Para empresas
    string? Celular = null);
