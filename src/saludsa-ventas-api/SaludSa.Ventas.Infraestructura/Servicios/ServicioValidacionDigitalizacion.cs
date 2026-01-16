using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Digitalizacion.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de validación de digitalización
/// </summary>
public class ServicioValidacionDigitalizacion : IServicioValidacionDigitalizacion
{
    private readonly ILogger<ServicioValidacionDigitalizacion> _logger;

    public ServicioValidacionDigitalizacion(
        ILogger<ServicioValidacionDigitalizacion> logger)
    {
        _logger = logger;
    }

    public async Task<(bool EsValido, string Mensaje)> ValidarModuloHabilitadoAsync(
        long idSponsor,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (_logger.IsEnabled(LogLevel.Information))
                _logger.LogInformation("Validando modulo de digitalizacion para sponsor {IdSponsor}", idSponsor);

            // La implementación actual permite todos los sponsors
            if (_logger.IsEnabled(LogLevel.Information))
                _logger.LogInformation("Modulo de digitalizacion habilitado para sponsor {IdSponsor}", idSponsor);
            return (true, "Módulo de digitalización habilitado");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al validar modulo de digitalizacion para sponsor {IdSponsor}", idSponsor);
            return (false, "Error al validar el módulo de digitalización");
        }
    }

    public async Task<(bool EsValido, string Mensaje)> ValidarPerfilUsuarioAsync(
        Guid idUsuario,
        long idSponsor,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // La implementación actual permite todos los usuarios autenticados
            return (true, "Perfil autorizado");
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
                _logger.LogError(ex, "Error al validar perfil de usuario {IdUsuario} para sponsor {IdSponsor}", idUsuario, idSponsor);
            return (false, "Error al validar el perfil del usuario");
        }
    }
}

