using Grpc.Core;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Menu.Api.Grpc;
using SaludSa.Perfil.Core.Puertos;

namespace SaludSa.Perfil.Infraestructura.Servicios;

/// <summary>
/// Adaptador gRPC que implementa el puerto IServicioPermisoExterno
/// </summary>
public class ClienteGrpcPermiso : IServicioPermisoExterno
{
    private readonly MenuGrpc.MenuGrpcClient _cliente;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del cliente gRPC
    /// </summary>
    /// <param name="cliente">Cliente gRPC para comunicación con el servicio de menú</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    public ClienteGrpcPermiso(
        MenuGrpc.MenuGrpcClient cliente,
        ILoggerPort loggerEventGrid)
    {
        _cliente = cliente;
        _loggerEventGrid = loggerEventGrid;
    }

    /// <summary>
    /// Obtiene permisos por sus IDs desde el servicio externo vía gRPC
    /// </summary>
    /// <param name="idsPermisos">Lista de IDs de permisos a obtener</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de Value Objects de permisos externos</returns>
    public async Task<List<PermisoExternoVO>> ObtenerPermisosPorIdsAsync(
        List<Guid> idsPermisos,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ObtenerPermisosPorIdsSolicitud();
            request.Ids.AddRange(idsPermisos.Select(id => id.ToString()));

            var response = await _cliente.ObtenerPermisosPorIdsAsync(
                request,
                cancellationToken: cancellationToken);

            var permisos = response.Permisos
                .Select(p => new PermisoExternoVO(
                    Guid.Parse(p.IdPermiso),
                    p.CodigoRecurso,
                    p.NombreRecurso,
                    p.CodigoAccion,
                    p.NombreAccion,
                    string.IsNullOrEmpty(p.Api) ? null : p.Api,
                    string.IsNullOrEmpty(p.DescripcionPermiso) ? null : p.DescripcionPermiso,
                    p.Activo
                ))
                .ToList();

            return permisos;
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error($"Error gRPC al obtener permisos: {ex.Status}", ex);
            return new List<PermisoExternoVO>();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error inesperado al obtener permisos", ex);
            return new List<PermisoExternoVO>();
        }
    }

    /// <summary>
    /// Obtiene los permisos de un componente UI desde el servicio externo vía gRPC
    /// </summary>
    /// <param name="idComponenteUI">ID del componente UI</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de relaciones ComponenteUI-Permiso</returns>
    public async Task<List<ComponenteUiPermisoExternoVO>> ObtenerPermisosPorComponenteAsync(
        Guid idComponenteUI,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ObtenerPermisosPorComponenteSolicitud
            {
                IdComponente = idComponenteUI.ToString()
            };

            var response = await _cliente.ObtenerPermisosPorComponenteAsync(
                request,
                cancellationToken: cancellationToken);

            var permisos = response.Permisos
                .Select(cp =>
                {
                    if (cp.Permiso == null)
                    {
                        throw new InvalidOperationException("El permiso no puede ser nulo en la respuesta gRPC");
                    }

                    var api = string.IsNullOrEmpty(cp.Permiso.Api) ? null : cp.Permiso.Api;
                    var descripcionPermiso = string.IsNullOrEmpty(cp.Permiso.DescripcionPermiso) ? null : cp.Permiso.DescripcionPermiso;

                    var permisoVO = new PermisoExternoVO(
                        Guid.Parse(cp.Permiso.IdPermiso),
                        cp.Permiso.CodigoRecurso,
                        cp.Permiso.NombreRecurso,
                        cp.Permiso.CodigoAccion,
                        cp.Permiso.NombreAccion,
                        api,
                        descripcionPermiso,
                        cp.Permiso.Activo);

                    return new ComponenteUiPermisoExternoVO(
                        Guid.Parse(cp.IdComponenteUiPermiso),
                        Guid.Parse(cp.IdComponenteUi),
                        Guid.Parse(cp.IdPermiso),
                        cp.Permitido,
                        cp.Activo,
                        permisoVO
                    );
                })
                .ToList();

            return permisos;
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error($"Error gRPC al obtener permisos del componente: {ex.Status}", ex);
            return new List<ComponenteUiPermisoExternoVO>();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error inesperado al obtener permisos del componente", ex);
            return new List<ComponenteUiPermisoExternoVO>();
        }
    }
}

