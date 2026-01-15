using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging;
using SaludSa.Seguridad.Core.ProteccionDatos.Dominio.Servicios;

namespace SaludSa.Seguridad.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de protección de datos usando ASP.NET Core Data Protection
/// </summary>
public class ServicioProteccionDatos : IServicioProteccionDatos
{
    private readonly IDataProtectionProvider _dataProtectionProvider;
    private readonly ILogger<ServicioProteccionDatos> _logger;

    public ServicioProteccionDatos(
        IDataProtectionProvider dataProtectionProvider,
        ILogger<ServicioProteccionDatos> logger)
    {
        _dataProtectionProvider = dataProtectionProvider ?? throw new ArgumentNullException(nameof(dataProtectionProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public string Encriptar(string datoPlano, string proposito)
    {
        if (string.IsNullOrWhiteSpace(datoPlano))
            throw new ArgumentException("El dato plano no puede ser nulo o vacío", nameof(datoPlano));

        if (string.IsNullOrWhiteSpace(proposito))
            throw new ArgumentException("El propósito es requerido", nameof(proposito));

        try
        {
            var protector = _dataProtectionProvider.CreateProtector(proposito);
            var datoEncriptado = protector.Protect(datoPlano);
            
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Dato encriptado exitosamente con propósito: {Proposito}", proposito);
            }
            return datoEncriptado;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al encriptar dato con propósito: {Proposito}", proposito);
            throw new InvalidOperationException($"Error al encriptar dato con propósito '{proposito}'. Ver excepción interna para más detalles.", ex);
        }
    }

    public string Desencriptar(string datoEncriptado, string proposito)
    {
        if (string.IsNullOrWhiteSpace(datoEncriptado))
            throw new ArgumentException("El dato encriptado no puede ser nulo o vacío", nameof(datoEncriptado));

        if (string.IsNullOrWhiteSpace(proposito))
            throw new ArgumentException("El propósito es requerido", nameof(proposito));

        try
        {
            var protector = _dataProtectionProvider.CreateProtector(proposito);
            var datoPlano = protector.Unprotect(datoEncriptado);
            
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Dato desencriptado exitosamente con propósito: {Proposito}", proposito);
            }
            return datoPlano;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al desencriptar dato con propósito: {Proposito}", proposito);
            throw new InvalidOperationException($"Error al desencriptar dato con propósito '{proposito}'. Ver excepción interna para más detalles.", ex);
        }
    }

    public string Enmascarar(string dato, int caracteresVisibles = 4)
    {
        if (string.IsNullOrWhiteSpace(dato))
            return string.Empty;

        if (dato.Length <= caracteresVisibles)
            return new string('*', dato.Length);

        var visibles = dato.Substring(0, caracteresVisibles);
        var enmascarados = new string('*', dato.Length - caracteresVisibles);
        
        return visibles + enmascarados;
    }
}