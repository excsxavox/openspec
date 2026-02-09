using Grpc.Core;
using Microsoft.Extensions.Logging;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Infraestructura.Autorizacion;
using System.Security.Claims;
// Usar tipos generados localmente para evitar conflictos con SaludSa.Compartido
#pragma warning disable CS0436
using AutenticacionGrpcLocal = SaludSa.Autenticacion.Api.Grpc.AutenticacionGrpc;
using ValidarSesionRespuestaLocal = SaludSa.Autenticacion.Api.Grpc.ValidarSesionRespuesta;
using ValidarSesionSolicitudLocal = SaludSa.Autenticacion.Api.Grpc.ValidarSesionSolicitud;
using ValidarAccesoRespuestaLocal = SaludSa.Autenticacion.Api.Grpc.ValidarAccesoRespuesta;
using ValidarAccesoSolicitudLocal = SaludSa.Autenticacion.Api.Grpc.ValidarAccesoSolicitud;
#pragma warning restore CS0436

namespace SaludSa.Autenticacion.Api.Servicios;

/// <summary>
/// Implementación del servicio gRPC de Autenticación
/// </summary>
public class AutenticacionGrpcServicio : AutenticacionGrpcLocal.AutenticacionGrpcBase
{
    private readonly ISesionRepositorio _sesionRepositorio;
    private readonly IServicioValidacionToken _servicioValidacionToken;
    private readonly IServicioValidacionPermisos _servicioValidacionPermisos;
    private readonly IServicioNormalizacionRutas _servicioNormalizacionRutas;
    private readonly ILogger<AutenticacionGrpcServicio> _logger;

    /// <summary>
    /// Constructor del servicio gRPC
    /// </summary>
    /// <param name="sesionRepositorio">Repositorio para acceso a sesiones</param>
    /// <param name="servicioValidacionToken">Servicio para validar tokens JWT</param>
    /// <param name="servicioValidacionPermisos">Servicio para validar permisos</param>
    /// <param name="servicioNormalizacionRutas">Servicio para normalizar rutas API</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public AutenticacionGrpcServicio(
        ISesionRepositorio sesionRepositorio,
        IServicioValidacionToken servicioValidacionToken,
        IServicioValidacionPermisos servicioValidacionPermisos,
        IServicioNormalizacionRutas servicioNormalizacionRutas,
        ILogger<AutenticacionGrpcServicio> logger)
    {
        _sesionRepositorio = sesionRepositorio;
        _servicioValidacionToken = servicioValidacionToken ?? throw new ArgumentNullException(nameof(servicioValidacionToken));
        _servicioValidacionPermisos = servicioValidacionPermisos ?? throw new ArgumentNullException(nameof(servicioValidacionPermisos));
        _servicioNormalizacionRutas = servicioNormalizacionRutas ?? throw new ArgumentNullException(nameof(servicioNormalizacionRutas));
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

    /// <summary>
    /// Valida token, sesión activa y permisos en una sola llamada
    /// </summary>
    public override async Task<ValidarAccesoRespuestaLocal> ValidarAcceso(
        ValidarAccesoSolicitudLocal request,
        ServerCallContext context)
    {
        try
        {
            // 1. Validar token JWT
            var principal = _servicioValidacionToken.ValidarToken(request.Token);
            if (principal == null)
            {
                return new ValidarAccesoRespuestaLocal
                {
                    Permitido = false,
                    Mensaje = "Token inválido o expirado",
                    CodigoError = "TOKEN_INVALIDO",
                    IdUsuario = string.Empty
                };
            }

            // 2. Extraer ID de usuario y sesión del token
            Guid idUsuario;
            Guid? idSesion = null;
            try
            {
                idUsuario = principal.ObtenerIdUsuario();
                idSesion = principal.ObtenerIdSesion();
            }
            catch (UnauthorizedAccessException)
            {
                return new ValidarAccesoRespuestaLocal
                {
                    Permitido = false,
                    Mensaje = "Token inválido: no contiene información de usuario",
                    CodigoError = "TOKEN_INVALIDO",
                    IdUsuario = string.Empty
                };
            }

            // 3. Validar sesión activa (SIEMPRE obligatorio)
            var tieneSesionActiva = false;
            if (idSesion.HasValue)
            {
                var sesion = await _sesionRepositorio.ObtenerSesionPorIdAsync(
                    idSesion.Value,
                    context.CancellationToken);
                tieneSesionActiva = sesion != null && 
                                   sesion.IdUsuario == idUsuario && 
                                   sesion.EstaActiva;
            }
            else
            {
                // Si no viene IdSesion, validar si tiene CUALQUIER sesión activa
                var sesionActiva = await _sesionRepositorio.ObtenerSesionActivaPorUsuarioAsync(
                    idUsuario,
                    context.CancellationToken);
                tieneSesionActiva = sesionActiva != null;
            }

            if (!tieneSesionActiva)
            {
                return new ValidarAccesoRespuestaLocal
                {
                    Permitido = false,
                    Mensaje = "Sesión cerrada o inválida",
                    CodigoError = "SESION_INACTIVA",
                    IdUsuario = idUsuario.ToString()
                };
            }

            // 4. Normalizar ruta antes de validar permisos
            var metodoHttp = request.MetodoHttp ?? "GET";
            var rutaNormalizada = _servicioNormalizacionRutas.NormalizarRuta(request.RutaApi, metodoHttp);

            // 5. Validar permisos llamando a Menu API con la ruta normalizada
            var resultadoPermisos = await _servicioValidacionPermisos.ValidarPermisoAsync(
                idUsuario,
                rutaNormalizada,
                metodoHttp,
                context.CancellationToken);

            if (!resultadoPermisos.Permitido)
            {
                return new ValidarAccesoRespuestaLocal
                {
                    Permitido = false,
                    Mensaje = resultadoPermisos.Mensaje ?? "No tiene permiso para acceder a esta ruta",
                    CodigoError = "PERMISO_DENEGADO",
                    IdUsuario = idUsuario.ToString()
                };
            }

            // 6. Todo válido
            return new ValidarAccesoRespuestaLocal
            {
                Permitido = true,
                Mensaje = "Acceso permitido",
                CodigoError = string.Empty,
                IdUsuario = idUsuario.ToString()
            };
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al validar acceso completo");
            }
            throw new RpcException(new Status(StatusCode.Internal, "Error al validar acceso"));
        }
    }
}

