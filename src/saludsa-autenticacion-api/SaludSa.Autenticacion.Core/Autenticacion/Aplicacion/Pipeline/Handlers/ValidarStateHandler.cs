using Microsoft.Extensions.Logging;
using SaludSa.Autenticacion.Nucleo.Autenticacion.Dominio.Servicios;

namespace SaludSa.Autenticacion.Nucleo.Autenticacion.Aplicacion.Pipeline.Handlers;

/// <summary>
/// Handler que valida el state OAuth desde Redis
/// </summary>
public class ValidarStateHandler : CallbackHandler
{
    private readonly IServicioEstadoOAuth _servicioEstadoOAuth;
    private readonly ILogger<ValidarStateHandler> _logger;

    public ValidarStateHandler(
        IServicioEstadoOAuth servicioEstadoOAuth,
        ILogger<ValidarStateHandler> logger)
    {
        _servicioEstadoOAuth = servicioEstadoOAuth;
        _logger = logger;
    }

    protected override async Task EjecutarAsync(CallbackContexto contexto, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Validando state OAuth: {State}", contexto.Solicitud.State);

        try
        {
            // Obtener y eliminar sesión de Redis (operación atómica)
            var sesion = await _servicioEstadoOAuth.ObtenerYEliminarEstadoAsync(
                contexto.Solicitud.State, 
                cancellationToken);

            if (sesion == null)
            {
                _logger.LogWarning("State inválido o expirado: {State}", contexto.Solicitud.State);
                contexto.AgregarError("State inválido o expirado. Intente nuevamente.");
                return;
            }

            contexto.SesionOAuth = sesion;
            _logger.LogInformation("State validado correctamente. Usuario: {IdUsuario}, Tipo: {Tipo}", 
                sesion.IdUsuario, sesion.Tipo);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al validar state OAuth");
            contexto.AgregarError("Error al validar state. Intente nuevamente.");
        }
    }
}
