using Grpc.Net.Client;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Aplicacion.DTOs;
using SaludSa.Compartido.Grpc.Permisos;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Cliente gRPC wrapper para el servicio de permisos
/// </summary>
public class PermisosGrpcClient : IServicioValidacionPermisos
{
    private readonly PermisosGrpc.PermisosGrpcClient _grpcClient;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Constructor del cliente gRPC
    /// </summary>
    /// <param name="grpcClient">Cliente gRPC generado desde protobuf</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public PermisosGrpcClient(
        PermisosGrpc.PermisosGrpcClient grpcClient,
        ILoggerPort logger)
    {
        _grpcClient = grpcClient ?? throw new ArgumentNullException(nameof(grpcClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Valida si un usuario tiene permiso para acceder a una ruta API específica
    /// </summary>
    public async Task<ResultadoValidacionPermiso> ValidarPermisoAsync(
        Guid idUsuario,
        string rutaApi,
        string metodoHttp,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var solicitud = new ValidarPermisoRequest
            {
                IdUsuario = idUsuario.ToString(),
                RutaApi = rutaApi,
                MetodoHttp = metodoHttp ?? "GET"
            };

            var respuesta = await _grpcClient.ValidarPermisoAsync(
                solicitud,
                cancellationToken: cancellationToken);

            var resultado = new ResultadoValidacionPermiso
            {
                Permitido = respuesta.Permitido,
                Mensaje = respuesta.Mensaje
            };

            if (respuesta.Permiso != null)
            {
                resultado.Permiso = new PermisoDto
                {
                    IdPermiso = Guid.Parse(respuesta.Permiso.IdPermiso),
                    CodigoRecurso = respuesta.Permiso.CodigoRecurso,
                    NombreRecurso = respuesta.Permiso.NombreRecurso,
                    CodigoAccion = respuesta.Permiso.CodigoAccion,
                    NombreAccion = respuesta.Permiso.NombreAccion,
                    API = respuesta.Permiso.Api,
                    DescripcionPermiso = respuesta.Permiso.DescripcionPermiso,
                    Activo = respuesta.Permiso.Activo,
                    SoloRequiereAutenticacion = respuesta.Permiso.SoloRequiereAutenticacion
                };
            }

            return resultado;
        }
        catch (Exception ex)
        {
            _logger.Error(
                $"Error al validar permiso vía gRPC para usuario {idUsuario} en ruta {rutaApi}",
                ex);
            
            return new ResultadoValidacionPermiso
            {
                Permitido = false,
                Permiso = null,
                Mensaje = "Error al validar permiso"
            };
        }
    }

    /// <summary>
    /// Obtiene todos los permisos de un usuario
    /// </summary>
    public async Task<IEnumerable<PermisoDto>> ObtenerPermisosUsuarioAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var solicitud = new ObtenerPermisosUsuarioRequest
            {
                IdUsuario = idUsuario.ToString()
            };

            var respuesta = await _grpcClient.ObtenerPermisosUsuarioAsync(
                solicitud,
                cancellationToken: cancellationToken);

            return respuesta.Permisos.Select(p => new PermisoDto
            {
                IdPermiso = Guid.Parse(p.IdPermiso),
                CodigoRecurso = p.CodigoRecurso,
                NombreRecurso = p.NombreRecurso,
                CodigoAccion = p.CodigoAccion,
                NombreAccion = p.NombreAccion,
                API = p.Api,
                DescripcionPermiso = p.DescripcionPermiso,
                Activo = p.Activo,
                SoloRequiereAutenticacion = p.SoloRequiereAutenticacion
            });
        }
        catch (Exception ex)
        {
            _logger.Error(
                $"Error al obtener permisos del usuario {idUsuario} vía gRPC",
                ex);
            
            return Enumerable.Empty<PermisoDto>();
        }
    }
}
