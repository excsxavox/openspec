using Microsoft.Extensions.Logging;
using SaludSa.Seguridad.Core.ProteccionDatos.Aplicacion.Puertos;
using SaludSa.Seguridad.Core.ProteccionDatos.Dominio.Servicios;

namespace SaludSa.Seguridad.Core.ProteccionDatos.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para encriptar datos sensibles
/// </summary>
public class EncriptarDatoSensibleCasoDeUso : IEncriptarDatoSensibleCasoDeUso
{
    private readonly IServicioProteccionDatos _servicioProteccionDatos;
    private readonly ILogger<EncriptarDatoSensibleCasoDeUso> _logger;

    public EncriptarDatoSensibleCasoDeUso(
        IServicioProteccionDatos servicioProteccionDatos,
        ILogger<EncriptarDatoSensibleCasoDeUso> logger)
    {
        _servicioProteccionDatos = servicioProteccionDatos ?? throw new ArgumentNullException(nameof(servicioProteccionDatos));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public Task<string> EjecutarAsync(string datoPlano, string proposito)
    {
        if (string.IsNullOrWhiteSpace(datoPlano))
            throw new ArgumentException("El dato plano es requerido", nameof(datoPlano));

        if (string.IsNullOrWhiteSpace(proposito))
            throw new ArgumentException("El propósito es requerido", nameof(proposito));

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Encriptando dato con propósito: {Proposito}", proposito);
        }
        
        var datoEncriptado = _servicioProteccionDatos.Encriptar(datoPlano, proposito);
        
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Dato encriptado exitosamente con propósito: {Proposito}", proposito);
        }
        
        return Task.FromResult(datoEncriptado);
    }
}