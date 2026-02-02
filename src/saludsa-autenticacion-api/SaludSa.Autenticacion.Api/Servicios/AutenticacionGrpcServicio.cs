using Grpc.Core;
using Microsoft.Extensions.Logging;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Repositorios;
// Usar tipos generados localmente para evitar conflictos con SaludSa.Compartido
#pragma warning disable CS0436
using AutenticacionGrpcLocal = SaludSa.Autenticacion.Api.Grpc.AutenticacionGrpc;
using ValidarSesionRespuestaLocal = SaludSa.Autenticacion.Api.Grpc.ValidarSesionRespuesta;
using ValidarSesionSolicitudLocal = SaludSa.Autenticacion.Api.Grpc.ValidarSesionSolicitud;
#pragma warning restore CS0436

namespace SaludSa.Autenticacion.Api.Servicios;

/// <summary>
/// Implementación del servicio gRPC de Autenticación
/// </summary>
public class AutenticacionGrpcServicio : AutenticacionGrpcLocal.AutenticacionGrpcBase
{
    private readonly ISesionRepositorio _sesionRepositorio;
    private readonly ILogger<AutenticacionGrpcServicio> _logger;

    /// <summary>
    /// Constructor del servicio gRPC
    /// </summary>
    /// <param name="sesionRepositorio">Repositorio para acceso a sesiones</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public AutenticacionGrpcServicio(
        ISesionRepositorio sesionRepositorio,
        ILogger<AutenticacionGrpcServicio> logger)
    {
        _sesionRepositorio = sesionRepositorio;
        _logger = logger;
    }

    /// <summary>
    /// Valida si un usuario tiene una sesión activa en la base de datos
    /// </summary>
    public override async Task<ValidarSesionRespuestaLocal> ValidarSesionActiva(
        ValidarSesionSolicitudLocal request,
        ServerCallContext context)
    {
        try
        {
            if (!Guid.TryParse(request.IdUsuario, out var idUsuario))
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("ID de usuario inválido recibido en ValidarSesionActiva: {IdUsuario}", request.IdUsuario);
                }
                return new ValidarSesionRespuestaLocal
                {
                    TieneSesionActiva = false,
                    Mensaje = "ID de usuario inválido"
                };
            }

            // Si viene IdSesion, validar ESA sesión específica
            if (!string.IsNullOrWhiteSpace(request.IdSesion) && Guid.TryParse(request.IdSesion, out var idSesion))
            {
                var sesion = await _sesionRepositorio.ObtenerSesionPorIdAsync(
                    idSesion,
                    context.CancellationToken);

                // Validar que la sesión exista, pertenezca al usuario, y esté activa
                var tieneSesionActiva = sesion != null && 
                                       sesion.IdUsuario == idUsuario && 
                                       sesion.EstaActiva;

                return new ValidarSesionRespuestaLocal
                {
                    TieneSesionActiva = tieneSesionActiva,
                    Mensaje = tieneSesionActiva
                        ? "Sesión activa encontrada"
                        : "Sesión cerrada o inválida"
                };
            }

            // Si NO viene IdSesion, validar si tiene CUALQUIER sesión activa (backward compatibility)
            var sesionActiva = await _sesionRepositorio.ObtenerSesionActivaPorUsuarioAsync(
                idUsuario,
                context.CancellationToken);

            var tieneSesion = sesionActiva != null;

            return new ValidarSesionRespuestaLocal
            {
                TieneSesionActiva = tieneSesion,
                Mensaje = tieneSesion
                    ? "Sesión activa encontrada"
                    : "No se encontró sesión activa"
            };
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al validar sesión para usuario: {IdUsuario}", request.IdUsuario);
            }
            throw new RpcException(new Status(StatusCode.Internal, "Error al validar sesión"));
        }
    }
}

