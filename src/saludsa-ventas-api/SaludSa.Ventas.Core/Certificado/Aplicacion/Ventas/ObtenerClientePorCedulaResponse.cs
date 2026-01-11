using SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Response con toda la información del cliente obtenida por cédula
/// </summary>
public record ObtenerClientePorCedulaResponse(
    PersonaCompletaDto ClienteCompleto,
    string Mensaje);
