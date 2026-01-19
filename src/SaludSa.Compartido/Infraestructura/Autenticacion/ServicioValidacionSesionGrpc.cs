using Grpc.Core;
using Microsoft.Extensions.Logging;
using SaludSa.Autenticacion.Api.Grpc;
using SaludSa.Compartido.Aplicacion.Abstracciones;

namespace SaludSa.Compartido.Infraestructura.Autenticacion;

/// <summary>
/// Implementación de validación de sesión que consulta al microservicio de autenticación vía gRPC.
/// Usar este servicio en microservicios que NO manejan sesiones directamente.
/// </summary>
public class ServicioValidacionSesionGrpc : IServicioValidacionSesion
{
    private readonly AutenticacionGrpc.AutenticacionGrpcClient _grpcClient;
    private readonly ILogger<ServicioValidacionSesionGrpc> _logger;

    public ServicioValidacionSesionGrpc(
        AutenticacionGrpc.AutenticacionGrpcClient grpcClient,
        ILogger<ServicioValidacionSesionGrpc> logger)
    {
        _grpcClient = grpcClient;
        _logger = logger;
    }

    /// <summary>
    /// Consulta al microservicio de autenticación vía gRPC si el usuario tiene sesión activa.
    /// </summary>
    public async Task<bool> TieneSesionActivaAsync(Guid idUsuario, CancellationToken cancellationToken = default)
    {
        return await TieneSesionActivaAsync(idUsuario, null, cancellationToken);
    }

    /// <summary>
    /// Consulta al microservicio de autenticación vía gRPC si el usuario tiene sesión activa.
    /// </summary>
    /// <param name="idUsuario">ID del usuario</param>
    /// <param name="idSesion">ID de la sesión específica a validar (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    public async Task<bool> TieneSesionActivaAsync(Guid idUsuario, Guid? idSesion, CancellationToken cancellationToken = default)
    {
        try
        {
            var solicitud = new ValidarSesionSolicitud
            {
                IdUsuario = idUsuario.ToString(),
                IdSesion = idSesion?.ToString() ?? string.Empty
            };

            var respuesta = await _grpcClient.ValidarSesionActivaAsync(
                solicitud,
                cancellationToken: cancellationToken);

            if (_logger.IsEnabled(LogLevel.Debug))
            {
                var tieneSesion = respuesta.TieneSesionActiva;
                var mensaje = respuesta.Mensaje;
                var idSesionLog = idSesion;
                var idUsuarioLog = idUsuario;
                _logger.LogDebug(
                    "Validación de sesión {IdSesion} para usuario {IdUsuario}: {TieneSesion}. Mensaje: {Mensaje}",
                    idSesionLog,
                    idUsuarioLog,
                    tieneSesion,
                    mensaje);
            }

            return respuesta.TieneSesionActiva;
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.Unavailable)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex,
                    "Servicio de autenticación no disponible al validar sesión del usuario {IdUsuario}. Permitiendo acceso por defecto.",
                    idUsuario);
            }
            
            // Si el servicio de autenticación no está disponible, permitimos el acceso
            // para no bloquear completamente el sistema
            return true;
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex,
                    "Error al validar sesión vía gRPC para usuario {IdUsuario}. Permitiendo acceso por defecto.",
                    idUsuario);
            }
            
            // En caso de error, permitimos el acceso para no bloquear el sistema
            return true;
        }
    }
}

