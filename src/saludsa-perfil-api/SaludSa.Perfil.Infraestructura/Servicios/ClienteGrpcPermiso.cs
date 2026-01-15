using Grpc.Core;
using Microsoft.Extensions.Logging;
using SaludSa.Menu.Api.Grpc;
using SaludSa.Perfil.Core.Puertos;

namespace SaludSa.Perfil.Infraestructura.Servicios;

/// <summary>
/// Adaptador gRPC que implementa el puerto IServicioPermisoExterno
/// </summary>
public class ClienteGrpcPermiso : IServicioPermisoExterno
{
    private readonly MenuGrpc.MenuGrpcClient _cliente;
    private readonly ILogger<ClienteGrpcPermiso> _logger;

    public ClienteGrpcPermiso(
        MenuGrpc.MenuGrpcClient cliente,
        ILogger<ClienteGrpcPermiso> logger)
    {
        _cliente = cliente;
        _logger = logger;
    }

    public async Task<List<PermisoExternoVO>> ObtenerPermisosPorIdsAsync(
        List<Guid> idsPermisos,
        CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            var count = idsPermisos.Count;
            _logger.LogInformation("Solicitando {Count} permisos vía gRPC", count);
        }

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

            if (_logger.IsEnabled(LogLevel.Information))
            {
                var count = permisos.Count;
                _logger.LogInformation("Recibidos {Count} permisos desde menu-api", count);
            }

            return permisos;
        }
        catch (RpcException ex)
        {
            var status = ex.Status;
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error gRPC al obtener permisos: {Status}", status);
            }
            throw new InvalidOperationException($"Error al obtener permisos desde Menu API: {mensaje}", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al obtener permisos");
            throw;
        }
    }

    public async Task<List<ComponenteUiPermisoExternoVO>> ObtenerPermisosPorComponenteAsync(
        Guid idComponenteUI,
        CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Solicitando permisos del componente UI {IdComponenteUI} vía gRPC", idComponenteUI);
        }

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

            if (_logger.IsEnabled(LogLevel.Information))
            {
                var count = permisos.Count;
                _logger.LogInformation("Recibidos {Count} permisos del componente desde menu-api", count);
            }

            return permisos;
        }
        catch (RpcException ex)
        {
            var status = ex.Status;
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error gRPC al obtener permisos del componente: {Status}", status);
            }
            throw new InvalidOperationException($"Error al obtener permisos del componente desde Menu API: {mensaje}", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al obtener permisos del componente");
            throw;
        }
    }
}

