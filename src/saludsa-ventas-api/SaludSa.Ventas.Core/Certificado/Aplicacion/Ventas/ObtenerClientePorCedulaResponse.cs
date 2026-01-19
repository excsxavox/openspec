using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Response con toda la información del cliente obtenida por cédula
/// (Renombrado de Persona para mejor entendimiento de negocio)
/// </summary>
public record ObtenerClientePorCedulaResponse(
    IntervinienteCompletaDto ClienteCompleto,
    string Mensaje);
