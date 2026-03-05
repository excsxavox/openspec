using Grpc.Core;
using SaludSa.Compartido.Logging.Abstractions;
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
    private readonly IObtenerParametrizacionVentanaServicio _obtenerParametrizacionVentanaServicio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del servicio gRPC
    /// </summary>
    /// <param name="obtenerComponentesServicio">Servicio para obtener componentes</param>
    /// <param name="permisoServicio">Servicio para operaciones con permisos</param>
    /// <param name="componenteUiPermisoServicio">Servicio para operaciones con permisos de componentes</param>
    /// <param name="obtenerParametrizacionVentanaServicio">Servicio para obtener URL de parametrización de ventana</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    public MenuServicioGrpc(
        IObtenerComponentesServicio obtenerComponentesServicio,
        IPermisoServicio permisoServicio,
        IComponenteUiPermisoServicio componenteUiPermisoServicio,
        IObtenerParametrizacionVentanaServicio obtenerParametrizacionVentanaServicio,
        ILoggerPort loggerEventGrid)
    {
        _obtenerComponentesServicio = obtenerComponentesServicio;
        _permisoServicio = permisoServicio;
        _componenteUiPermisoServicio = componenteUiPermisoServicio;
        _obtenerParametrizacionVentanaServicio = obtenerParametrizacionVentanaServicio ?? throw new ArgumentNullException(nameof(obtenerParametrizacionVentanaServicio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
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
            _loggerEventGrid.Error("Error al obtener componentes", ex);
            throw new RpcException(new Status(StatusCode.Internal, "Error al obtener componentes"));
        }
    }

    /// <summary>
    /// Obtiene un componente de UI por su código
    /// </summary>
    /// <param name="request">Solicitud con el código del componente</param>
    /// <param name="context">Contexto de la llamada gRPC</param>
    /// <returns>Respuesta con el componente encontrado (vacío si no existe)</returns>
    /// <exception cref="RpcException">Si hay un error al obtener el componente</exception>
    public override async Task<ObtenerComponentePorCodigoRespuesta> ObtenerComponentePorCodigo(
        ObtenerComponentePorCodigoSolicitud request,
        ServerCallContext context)
    {
        try
        {
            // Delegar al servicio de aplicación
            var componente = await _obtenerComponentesServicio.ObtenerPorCodigoAsync(
                request.Codigo,
                context.CancellationToken);

            // Mapear a gRPC
            var response = new ObtenerComponentePorCodigoRespuesta();
            if (componente != null)
            {
                response.Componente = new ComponenteUIGrpc
                {
                    Id = componente.Id.ToString(),
                    Codigo = componente.Codigo,
                    Nombre = componente.Nombre,
                    Icono = componente.Icono,
                    Ruta = componente.Ruta,
                    Orden = componente.Orden,
                    EsVisible = componente.EsVisible,
                    Activo = componente.Activo,
                    IdPadre = componente.IdPadre?.ToString() ?? string.Empty
                };
            }

            return response;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener componente por código", ex);
            throw new RpcException(new Status(StatusCode.Internal, "Error al obtener componente por código"));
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
            _loggerEventGrid.Error("Error al obtener permisos", ex);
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
            _loggerEventGrid.Error("Error al obtener permisos del componente", ex);
            throw new RpcException(new Status(StatusCode.Internal, "Error al obtener permisos del componente"));
        }
    }

    /// <summary>
    /// Obtiene la URL del JSON de configuración para una parametrización de ventana (componente, compañía, código).
    /// </summary>
    /// <param name="request">Solicitud con id_componente, id_compania y codigo_configuracion.</param>
    /// <param name="context">Contexto de la llamada gRPC.</param>
    /// <returns>Respuesta con url_json (vacío si no existe parametrización activa).</returns>
    public override async Task<ObtenerParametrizacionVentanaRespuesta> ObtenerParametrizacionVentana(
        ObtenerParametrizacionVentanaSolicitud request,
        ServerCallContext context)
    {
        try
        {
            var idComponenteUI = Guid.Parse(request.IdComponente);
            var idCompania = Guid.Parse(request.IdCompania);
            var url = await _obtenerParametrizacionVentanaServicio.ObtenerUrlJsonAsync(
                idComponenteUI,
                idCompania,
                request.CodigoConfiguracion,
                context.CancellationToken).ConfigureAwait(false);

            return new ObtenerParametrizacionVentanaRespuesta
            {
                UrlJson = url ?? string.Empty
            };
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener parametrización de ventana", ex);
            throw new RpcException(new Status(StatusCode.Internal, "Error al obtener parametrización de ventana"));
        }
    }
}

