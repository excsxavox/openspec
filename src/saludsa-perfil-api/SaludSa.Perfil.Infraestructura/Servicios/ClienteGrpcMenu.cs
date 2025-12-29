using Grpc.Core;
using Microsoft.Extensions.Logging;
using SaludSa.Menu.Api.Grpc;
using SaludSa.Perfil.Core.Dominio.ValueObjects;
using SaludSa.Perfil.Core.Puertos;

namespace SaludSa.Perfil.Infraestructura.Servicios;

/// <summary>
/// Adaptador gRPC que implementa el puerto IServicioMenuExterno
/// </summary>
public class ClienteGrpcMenu : IServicioMenuExterno
{
    private readonly MenuGrpc.MenuGrpcClient _cliente;
    private readonly ILogger<ClienteGrpcMenu> _logger;

    public ClienteGrpcMenu(
        MenuGrpc.MenuGrpcClient cliente,
        ILogger<ClienteGrpcMenu> logger)
    {
        _cliente = cliente;
        _logger = logger;
    }

    public async Task<List<ComponenteMenuVO>> ObtenerComponentesPorIdsAsync(
        List<Guid> idsComponentes,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Solicitando {Count} componentes vía gRPC", idsComponentes.Count);

        try
        {
            var request = new ObtenerComponentesSolicitud();
            request.Ids.AddRange(idsComponentes.Select(id => id.ToString()));

            var response = await _cliente.ObtenerComponentesAsync(
                request,
                cancellationToken: cancellationToken);

            var componentes = response.Componentes
                .Select(c => new ComponenteMenuVO(
                    Guid.Parse(c.Id),
                    c.Codigo,
                    c.Nombre,
                    string.IsNullOrEmpty(c.Icono) ? null : c.Icono,
                    string.IsNullOrEmpty(c.Ruta) ? null : c.Ruta,
                    c.Orden,
                    c.EsVisible,
                    c.Activo,
                    string.IsNullOrEmpty(c.IdPadre) ? null : Guid.Parse(c.IdPadre)
                ))
                .ToList();

            _logger.LogInformation("Recibidos {Count} componentes desde menu-api", componentes.Count);

            return componentes;
        }
        catch (RpcException ex)
        {
            _logger.LogError(ex, "Error al comunicarse con menu-api vía gRPC");
            throw new InvalidOperationException(
                "Error al obtener componentes del servicio de menú", ex);
        }
    }
}

