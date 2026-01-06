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

    public override async Task<ObtenerComponentesRespuesta> ObtenerComponentes(
        ObtenerComponentesSolicitud request,
        ServerCallContext context)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            var count = request.Ids.Count;
            _logger.LogInformation("Obteniendo {Count} componentes vía gRPC", count);
        }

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

    public override async Task<ObtenerPermisosPorIdsRespuesta> ObtenerPermisosPorIds(
        ObtenerPermisosPorIdsSolicitud request,
        ServerCallContext context)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            var count = request.Ids.Count;
            _logger.LogInformation("Obteniendo {Count} permisos vía gRPC", count);
        }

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

    public override async Task<ObtenerPermisosPorComponenteRespuesta> ObtenerPermisosPorComponente(
        ObtenerPermisosPorComponenteSolicitud request,
        ServerCallContext context)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Obteniendo permisos del componente UI {IdComponente} vía gRPC", request.IdComponente);
        }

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

