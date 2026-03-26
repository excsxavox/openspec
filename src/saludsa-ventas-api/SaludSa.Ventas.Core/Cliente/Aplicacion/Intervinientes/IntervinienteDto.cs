namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;

/// <summary>
/// DTO de interviniente para respuestas
/// (Renombrado de Persona para mejor entendimiento de negocio)
/// </summary>
public record IntervinienteDto(
    Guid IdIntervinientes,
    Guid IdCompania,
    string IdCatTipoIdentificacion,
    string? NumeroIdentificacion,  // Nullable para permitir empresas
    string? Nombres,  // Nullable para permitir empresas
    string? Apellidos,  // Nullable para permitir empresas
    string? RazonSocial,  // Para empresas
    string? NombreComercial,  // Para empresas
    string? GiroNegocio,  // Para empresas
    string IdCatProvincia,
    string IdCatCiudad,
    string Direccion,
    string Telefono,
    string? Celular,
    string CorreoElectronico,
    DateTime? FechaFallecimiento,
    bool Activo,
    DateTime? FechaCreacion,
    DateTime? FechaModificacion,
    string? UsuarioCreacion,
    string? UsuarioModificacion);
