using Grpc.Core;
using Microsoft.Extensions.Logging;
using SaludSa.Menu.Api.Grpc;
using SaludSa.Menu.Core.Puertos.Entrada;

namespace SaludSa.Menu.Api.Grpc;

/// <summary>
/// Servicio gRPC para operaciones de componentes de UI
/// </summary>
public class MenuServicioGrpc : MenuGrpc.MenuGrpcBase
{
    private readonly IObtenerComponentesServicio _obtenerComponentesServicio;
    private readonly IPermisoServicio _permisoServicio;
    private readonly IComponenteUiPermisoServicio _componenteUiPermisoServicio;
    private readonly ILogger<MenuServicioGrpc> _logger;

    /// <summary>
    /// Constructor del servicio gRPC
    /// </summary>
    /// <param name="obtenerComponentesServicio">Servicio para obtener componentes</param>
    /// <param name="permisoServicio">Servicio para operaciones con permisos</param>
    /// <param name="componenteUiPermisoServicio">Servicio para operaciones con permisos de componentes</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public MenuServicioGrpc(
        IObtenerComponentesServicio obtenerComponentesServicio,
        IPermisoServicio permisoServicio,
        IComponenteUiPermisoServicio componenteUiPermisoServicio,
        ILogger<MenuServicioGrpc> logger)
    {
        _obtenerComponentesServicio = obtenerComponentesServicio;
        _permisoServicio = permisoServicio;
        _componenteUiPermisoServicio = componenteUiPermisoServicio;
        _logger = logger;
    }

    /// <summary>
    /// Obtiene componentes de UI por sus IDs
    /// </summary>
    /// <param name="request">Solicitud con los IDs de componentes</param>
    /// <param name="context">Contexto de la llamada gRPC</param>
    /// <returns>Respuesta con los componentes encontrados</returns>
    /// <exception cref="RpcException">Si hay un error al obtener los componentes</exception>
    public override async Task<ObtenerComponentesRespuesta> ObtenerComponentes(
        ObtenerComponentesSolicitud request,
        ServerCallContext context)
    {
        try
        {
            // Parsear GUIDs
            var ids = request.Ids
                .Select(id => Guid.Parse(id))
                .ToList();

            // Delegar al servicio de aplicación
            var componentes = await _obtenerComponentesServicio.ObtenerComponentesAsync(
                ids,
                context.CancellationToken);

            // Mapear a gRPC
            var response = new ObtenerComponentesRespuesta();
            foreach (var c in componentes)
            {
                response.Componentes.Add(new ComponenteUIGrpc
                {
                    Id = c.Id.ToString(),
                    Codigo = c.Codigo,
                    Nombre = c.Nombre,
                    Icono = c.Icono,
                    Ruta = c.Ruta,
                    Orden = c.Orden,
                    EsVisible = c.EsVisible,
                    Activo = c.Activo,
                    IdPadre = c.IdPadre?.ToString() ?? string.Empty
                });
            }

            return response;
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener componentes");
            }
            throw new RpcException(new Status(StatusCode.Internal, "Error al obtener componentes"));
        }
    }

    /// <summary>
    /// Obtiene permisos por sus IDs
    /// </summary>
    /// <param name="request">Solicitud con los IDs de permisos</param>
    /// <param name="context">Contexto de la llamada gRPC</param>
    /// <returns>Respuesta con los permisos encontrados</returns>
    /// <exception cref="RpcException">Si hay un error al obtener los permisos</exception>
    public override async Task<ObtenerPermisosPorIdsRespuesta> ObtenerPermisosPorIds(
        ObtenerPermisosPorIdsSolicitud request,
        ServerCallContext context)
    {
        try
        {
            // Parsear GUIDs
            var ids = request.Ids
                .Select(id => Guid.Parse(id))
                .ToList();

            // Delegar al servicio de aplicación
            var permisos = await _permisoServicio.ObtenerPorIdsAsync(ids, context.CancellationToken);

            // Mapear a gRPC
            var response = new ObtenerPermisosPorIdsRespuesta();
            foreach (var p in permisos)
            {
                response.Permisos.Add(new PermisoGrpc
                {
                    IdPermiso = p.IdPermiso.ToString(),
                    CodigoRecurso = p.CodigoRecurso,
                    NombreRecurso = p.NombreRecurso,
                    CodigoAccion = p.CodigoAccion,
                    NombreAccion = p.NombreAccion,
                    Api = p.API ?? string.Empty,
                    DescripcionPermiso = p.DescripcionPermiso ?? string.Empty,
                    Activo = p.Activo
                });
            }

            return response;
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener permisos");
            }
            throw new RpcException(new Status(StatusCode.Internal, "Error al obtener permisos"));
        }
    }

    /// <summary>
    /// Obtiene los permisos de un componente UI
    /// </summary>
    /// <param name="request">Solicitud con el ID del componente</param>
    /// <param name="context">Contexto de la llamada gRPC</param>
    /// <returns>Respuesta con los permisos del componente</returns>
    /// <exception cref="RpcException">Si hay un error al obtener los permisos</exception>
    public override async Task<ObtenerPermisosPorComponenteRespuesta> ObtenerPermisosPorComponente(
        ObtenerPermisosPorComponenteSolicitud request,
        ServerCallContext context)
    {
        try
        {
            var idComponenteUI = Guid.Parse(request.IdComponente);

            // Delegar al servicio de aplicación
            var permisos = await _componenteUiPermisoServicio.ObtenerPermisosPorComponenteAsync(
                idComponenteUI, 
                context.CancellationToken);

            // Mapear a gRPC
            var response = new ObtenerPermisosPorComponenteRespuesta();
            foreach (var cp in permisos)
            {
                var permisoGrpc = new ComponenteUiPermisoGrpc
                {
                    IdComponenteUiPermiso = cp.IdComponenteUiPermiso.ToString(),
                    IdComponenteUi = cp.IdComponenteUI.ToString(),
                    IdPermiso = cp.IdPermiso.ToString(),
                    Permitido = cp.Permitido,
                    Activo = cp.Activo
                };

                if (cp.Permiso != null)
                {
                    permisoGrpc.Permiso = new PermisoGrpc
                    {
                        IdPermiso = cp.Permiso.IdPermiso.ToString(),
                        CodigoRecurso = cp.Permiso.CodigoRecurso,
                        NombreRecurso = cp.Permiso.NombreRecurso,
                        CodigoAccion = cp.Permiso.CodigoAccion,
                        NombreAccion = cp.Permiso.NombreAccion,
                        Api = cp.Permiso.API ?? string.Empty,
                        DescripcionPermiso = cp.Permiso.DescripcionPermiso ?? string.Empty,
                        Activo = cp.Permiso.Activo
                    };
                }

                response.Permisos.Add(permisoGrpc);
            }

            return response;
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener permisos del componente");
            }
            throw new RpcException(new Status(StatusCode.Internal, "Error al obtener permisos del componente"));
        }
    }
}

