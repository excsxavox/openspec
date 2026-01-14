namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;

/// <summary>
/// Response con lista de intervinientes (puede ser paginada o no)
/// (Renombrado de Persona para mejor entendimiento de negocio)
/// </summary>
public record ConsultarIntervinientesResponse(
    List<IntervinienteDto> Intervinientes);
