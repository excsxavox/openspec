using Grpc.Core;
using SaludSa.Autenticacion.Api.Grpc;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Repositorios;

namespace SaludSa.Autenticacion.Api.Servicios;

/// <summary>
/// Implementación del servicio gRPC de Autenticación
/// </summary>
public class AutenticacionGrpcServicio : AutenticacionGrpc.AutenticacionGrpcBase
{
    private readonly ISesionRepositorio _sesionRepositorio;
    private readonly ILogger<AutenticacionGrpcServicio> _logger;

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
    public override async Task<ValidarSesionRespuesta> ValidarSesionActiva(
        ValidarSesionSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (!Guid.TryParse(request.IdUsuario, out var idUsuario))
            {
                _logger.LogWarning("ID de usuario inválido recibido en ValidarSesionActiva: {IdUsuario}", request.IdUsuario);
                return new ValidarSesionRespuesta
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

                _logger.LogDebug(
                    "Validación de sesión específica {IdSesion} para usuario {IdUsuario}: {TieneSesion}",
                    idSesion,
                    idUsuario,
                    tieneSesionActiva);

                return new ValidarSesionRespuesta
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

            _logger.LogDebug(
                "Validación de sesión para usuario {IdUsuario}: {TieneSesion}",
                idUsuario,
                tieneSesion);

            return new ValidarSesionRespuesta
            {
                TieneSesionActiva = tieneSesion,
                Mensaje = tieneSesion
                    ? "Sesión activa encontrada"
                    : "No se encontró sesión activa"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al validar sesión para usuario: {IdUsuario}", request.IdUsuario);
            throw new RpcException(new Status(StatusCode.Internal, "Error al validar sesión"));
        }
    }
}

