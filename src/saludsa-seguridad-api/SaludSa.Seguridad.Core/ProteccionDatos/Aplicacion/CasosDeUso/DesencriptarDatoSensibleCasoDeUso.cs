using Microsoft.Extensions.Logging;
using SaludSa.Seguridad.Core.ProteccionDatos.Aplicacion.Puertos;
using SaludSa.Seguridad.Core.ProteccionDatos.Dominio.Servicios;

namespace SaludSa.Seguridad.Core.ProteccionDatos.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para desencriptar datos sensibles
/// </summary>
public class DesencriptarDatoSensibleCasoDeUso : IDesencriptarDatoSensibleCasoDeUso
{
    private readonly IServicioProteccionDatos _servicioProteccionDatos;
    private readonly ILogger<DesencriptarDatoSensibleCasoDeUso> _logger;

    public DesencriptarDatoSensibleCasoDeUso(
        IServicioProteccionDatos servicioProteccionDatos,
        ILogger<DesencriptarDatoSensibleCasoDeUso> logger)
    {
        _servicioProteccionDatos = servicioProteccionDatos ?? throw new ArgumentNullException(nameof(servicioProteccionDatos));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public Task<string> EjecutarAsync(string datoEncriptado, string proposito)
    {
        if (string.IsNullOrWhiteSpace(datoEncriptado))
            throw new ArgumentException("El dato encriptado es requerido", nameof(datoEncriptado));

        if (string.IsNullOrWhiteSpace(proposito))
            throw new ArgumentException("El propósito es requerido", nameof(proposito));

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Desencriptando dato con propósito: {Proposito}", proposito);
        }
        
        var datoPlano = _servicioProteccionDatos.Desencriptar(datoEncriptado, proposito);
        
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Dato desencriptado exitosamente con propósito: {Proposito}", proposito);
        }
        
        return Task.FromResult(datoPlano);
    }
}