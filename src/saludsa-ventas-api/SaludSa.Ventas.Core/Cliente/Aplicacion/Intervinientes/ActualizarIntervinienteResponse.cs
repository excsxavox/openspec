namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;

/// <summary>
/// Response al actualizar un interviniente
/// (Renombrado de Persona para mejor entendimiento de negocio)
/// </summary>
public record ActualizarIntervinienteResponse(
    Guid IdIntervinientes,
    string NumeroIdentificacion,
    string Nombres,
    string Apellidos,
    DateTime FechaModificacion);
