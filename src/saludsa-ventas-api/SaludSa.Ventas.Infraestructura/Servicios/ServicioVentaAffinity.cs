using Microsoft.Extensions.Logging;
using SaludSa.Ventas.Infraestructura.Clientes;
using SaludSa.Ventas.Nucleo.Venta.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de venta en Affinity
/// Usa el cliente HTTP para comunicarse con la API de Affinity
/// </summary>
public class ServicioVentaAffinity : IServicioVentaAffinity
{
    private readonly IAffinityApiCliente _affinityCliente;
    private readonly ILogger<ServicioVentaAffinity> _logger;

    // Los endpoints NO incluyen /api/ porque el BaseAddress ya lo tiene
    private const string EndpointRegistrarPersona = "sales/person";
    private const string EndpointRegistrarPropiedad = "sales/property";

    public ServicioVentaAffinity(
        IAffinityApiCliente affinityCliente,
        ILogger<ServicioVentaAffinity> logger)
    {
        _affinityCliente = affinityCliente;
        _logger = logger;
    }

    /// <summary>
    /// Registra una persona/venta en Affinity
    /// </summary>
    public async Task<(bool Exitoso, string? JsonRespuesta, string? MensajeError)> RegistrarPersonaAsync(
        string jsonBody,
        CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Llamando a Affinity para registrar persona: {Endpoint}", EndpointRegistrarPersona);
        }
        
        return await _affinityCliente.EnviarPostAsync(
            EndpointRegistrarPersona,
            jsonBody,
            cancellationToken);
    }

    /// <summary>
    /// Registra una propiedad/venta en Affinity
    /// </summary>
    public async Task<(bool Exitoso, string? JsonRespuesta, string? MensajeError)> RegistrarPropiedadAsync(
        string jsonBody,
        CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Llamando a Affinity para registrar propiedad: {Endpoint}", EndpointRegistrarPropiedad);
        }
        
        return await _affinityCliente.EnviarPostAsync(
            EndpointRegistrarPropiedad,
            jsonBody,
            cancellationToken);
    }
}

