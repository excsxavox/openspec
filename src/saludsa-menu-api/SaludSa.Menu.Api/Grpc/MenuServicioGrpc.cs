using Grpc.Core;
using SaludSa.Menu.Api.Grpc;
using SaludSa.Menu.Core.Puertos.Entrada;

namespace SaludSa.Menu.Api.Grpc;

/// <summary>
/// Servicio gRPC para operaciones de componentes de UI
/// </summary>
public class MenuServicioGrpc : MenuGrpc.MenuGrpcBase
{
    private readonly IObtenerComponentesServicio _obtenerComponentesServicio;
    private readonly ILogger<MenuServicioGrpc> _logger;

    public MenuServicioGrpc(
        IObtenerComponentesServicio obtenerComponentesServicio,
        ILogger<MenuServicioGrpc> logger)
    {
        _obtenerComponentesServicio = obtenerComponentesServicio;
        _logger = logger;
    }

    public override async Task<ObtenerComponentesRespuesta> ObtenerComponentes(
        ObtenerComponentesSolicitud request,
        ServerCallContext context)
    {
        _logger.LogInformation("Obteniendo {Count} componentes vía gRPC", request.Ids.Count);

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
            _logger.LogError(ex, "Error al obtener componentes");
            throw new RpcException(new Status(StatusCode.Internal, "Error al obtener componentes"));
        }
    }
}

