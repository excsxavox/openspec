using Microsoft.Extensions.Logging;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;

namespace SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline.Handlers;

/// <summary>
/// Handler que valida el state OAuth desde Redis
/// </summary>
public class ValidarStateHandler : CallbackHandler
{
    private readonly IServicioEstadoOAuth _servicioEstadoOAuth;
    private readonly ILogger<ValidarStateHandler> _logger;

    /// <summary>
    /// Constructor del handler
    /// </summary>
    /// <param name="servicioEstadoOAuth">Servicio para gestionar estado OAuth en Redis</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public ValidarStateHandler(
        IServicioEstadoOAuth servicioEstadoOAuth,
        ILogger<ValidarStateHandler> logger)
    {
        _servicioEstadoOAuth = servicioEstadoOAuth;
        _logger = logger;
    }

    /// <summary>
    /// Valida el state OAuth desde Redis y lo elimina (operación atómica para prevenir replay attacks)
    /// </summary>
    /// <param name="contexto">Contexto compartido del callback OAuth</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    protected override async Task EjecutarAsync(CallbackContexto contexto, CancellationToken cancellationToken)
    {
        try
        {
            // Obtener y eliminar sesión de Redis (operación atómica)
            var sesion = await _servicioEstadoOAuth.ObtenerYEliminarEstadoAsync(
                contexto.Solicitud.State, 
                cancellationToken);

            if (sesion == null)
            {
                var state = contexto.Solicitud.State;
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("State inválido o expirado: {State}", state);
                }
                contexto.AgregarError("State inválido o expirado. Intente nuevamente.");
                return;
            }

            contexto.SesionOAuth = sesion;
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al validar state OAuth: {Mensaje}", mensaje);
            }
            contexto.AgregarError("Error al validar state. Intente nuevamente.");
        }
    }
}
