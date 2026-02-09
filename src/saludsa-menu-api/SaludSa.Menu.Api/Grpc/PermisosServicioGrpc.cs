using Grpc.Core;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Menu.Api.Grpc;

/// <summary>
/// Servicio gRPC para validación de permisos
/// </summary>
/// <remarks>
/// Usa los tipos generados localmente para el servidor gRPC
/// </remarks>
public class PermisosServicioGrpc : global::SaludSa.Compartido.Grpc.Permisos.PermisosGrpc.PermisosGrpcBase
{
    private readonly IServicioValidacionPermisos _servicioValidacionPermisos;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Constructor del servicio gRPC
    /// </summary>
    /// <param name="servicioValidacionPermisos">Servicio de validación de permisos</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public PermisosServicioGrpc(
        IServicioValidacionPermisos servicioValidacionPermisos,
        ILoggerPort logger)
    {
        _servicioValidacionPermisos = servicioValidacionPermisos ?? throw new ArgumentNullException(nameof(servicioValidacionPermisos));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Valida si un usuario tiene permiso para acceder a una ruta API específica
    /// </summary>
    public override async Task<global::SaludSa.Compartido.Grpc.Permisos.ValidarPermisoResponse> ValidarPermiso(
        global::SaludSa.Compartido.Grpc.Permisos.ValidarPermisoRequest request,
        ServerCallContext context)
    {
        try
        {
            if (!Guid.TryParse(request.IdUsuario, out var idUsuario))
            {
                return new global::SaludSa.Compartido.Grpc.Permisos.ValidarPermisoResponse
                {
                    Permitido = false,
                    Mensaje = "ID de usuario inválido"
                };
            }

            if (string.IsNullOrWhiteSpace(request.RutaApi))
            {
                return new global::SaludSa.Compartido.Grpc.Permisos.ValidarPermisoResponse
                {
                    Permitido = false,
                    Mensaje = "Ruta API es requerida"
                };
            }

            var resultado = await _servicioValidacionPermisos.ValidarPermisoAsync(
                idUsuario,
                request.RutaApi,
                request.MetodoHttp ?? "GET",
                context.CancellationToken);

            var response = new global::SaludSa.Compartido.Grpc.Permisos.ValidarPermisoResponse
            {
                Permitido = resultado.Permitido,
                Mensaje = resultado.Mensaje ?? string.Empty
            };

            if (resultado.Permiso != null)
            {
                response.Permiso = new global::SaludSa.Compartido.Grpc.Permisos.PermisoGrpc
                {
                    IdPermiso = resultado.Permiso.IdPermiso.ToString(),
                    CodigoRecurso = resultado.Permiso.CodigoRecurso,
                    NombreRecurso = resultado.Permiso.NombreRecurso,
                    CodigoAccion = resultado.Permiso.CodigoAccion,
                    NombreAccion = resultado.Permiso.NombreAccion,
                    Api = resultado.Permiso.API ?? string.Empty,
                    DescripcionPermiso = resultado.Permiso.DescripcionPermiso ?? string.Empty,
                    Activo = resultado.Permiso.Activo,
                    SoloRequiereAutenticacion = resultado.Permiso.SoloRequiereAutenticacion
                };
            }

            return response;
        }
        catch (Exception ex)
        {
            _logger.Error(
                $"Error al validar permiso para usuario {request.IdUsuario} en ruta {request.RutaApi}",
                ex);
            return new global::SaludSa.Compartido.Grpc.Permisos.ValidarPermisoResponse
            {
                Permitido = false,
                Mensaje = "Error al validar permiso"
            };
        }
    }

    /// <summary>
    /// Obtiene todos los permisos de un usuario
    /// </summary>
    public override async Task<global::SaludSa.Compartido.Grpc.Permisos.ObtenerPermisosUsuarioResponse> ObtenerPermisosUsuario(
        global::SaludSa.Compartido.Grpc.Permisos.ObtenerPermisosUsuarioRequest request,
        ServerCallContext context)
    {
        try
        {
            if (!Guid.TryParse(request.IdUsuario, out var idUsuario))
            {
                return new global::SaludSa.Compartido.Grpc.Permisos.ObtenerPermisosUsuarioResponse();
            }

            var permisos = await _servicioValidacionPermisos.ObtenerPermisosUsuarioAsync(
                idUsuario,
                context.CancellationToken);

            var response = new global::SaludSa.Compartido.Grpc.Permisos.ObtenerPermisosUsuarioResponse();
            foreach (var permiso in permisos)
            {
                response.Permisos.Add(new global::SaludSa.Compartido.Grpc.Permisos.PermisoGrpc
                {
                    IdPermiso = permiso.IdPermiso.ToString(),
                    CodigoRecurso = permiso.CodigoRecurso,
                    NombreRecurso = permiso.NombreRecurso,
                    CodigoAccion = permiso.CodigoAccion,
                    NombreAccion = permiso.NombreAccion,
                    Api = permiso.API ?? string.Empty,
                    DescripcionPermiso = permiso.DescripcionPermiso ?? string.Empty,
                    Activo = permiso.Activo,
                    SoloRequiereAutenticacion = permiso.SoloRequiereAutenticacion
                });
            }

            return response;
        }
        catch (Exception ex)
        {
            _logger.Error(
                $"Error al obtener permisos del usuario {request.IdUsuario}",
                ex);
            return new global::SaludSa.Compartido.Grpc.Permisos.ObtenerPermisosUsuarioResponse();
        }
    }
}
