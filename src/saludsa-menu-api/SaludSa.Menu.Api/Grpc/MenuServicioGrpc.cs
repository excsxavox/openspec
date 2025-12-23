using Grpc.Core;
using Microsoft.EntityFrameworkCore;
using SaludSa.Menu.Api.Grpc;
using SaludSa.Menu.Infraestructura.Persistencia;

namespace SaludSa.Menu.Api.Grpc;

/// <summary>
/// Servicio gRPC para operaciones de componentes de UI
/// </summary>
public class MenuServicioGrpc : MenuGrpc.MenuGrpcBase
{
    private readonly MenuContextoDb _contexto;
    private readonly ILogger<MenuServicioGrpc> _logger;

    public MenuServicioGrpc(
        MenuContextoDb contexto,
        ILogger<MenuServicioGrpc> logger)
    {
        _contexto = contexto;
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

            // Consultar componentes
            var componentes = await _contexto.ComponentesUI
                .Where(c => ids.Contains(c.IdComponenteUI))
                .OrderBy(c => c.Orden)
                .ToListAsync(context.CancellationToken);

            _logger.LogInformation("Encontrados {Count} componentes", componentes.Count);

            // Mapear a gRPC
            var response = new ObtenerComponentesRespuesta();
            foreach (var c in componentes)
            {
                response.Componentes.Add(new ComponenteUIGrpc
                {
                    Id = c.IdComponenteUI.ToString(),
                    Codigo = c.CodigoComponente,
                    Nombre = c.NombreComponente,
                    Icono = c.Icono ?? string.Empty,
                    Ruta = c.Ruta ?? string.Empty,
                    Orden = c.Orden,
                    EsVisible = c.EsVisible,
                    Activo = c.Activo,
                    IdPadre = c.IdComponentePadre?.ToString() ?? string.Empty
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

