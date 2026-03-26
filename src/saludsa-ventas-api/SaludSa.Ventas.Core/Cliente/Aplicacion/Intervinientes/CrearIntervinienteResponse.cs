namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;

/// <summary>
/// Response al crear un interviniente
/// (Renombrado de Persona para mejor entendimiento de negocio)
/// </summary>
public record CrearIntervinienteResponse(
    Guid IdIntervinientes,
    string NumeroIdentificacion,
    string Nombres,
    string Apellidos,
    DateTime? FechaCreacion);
