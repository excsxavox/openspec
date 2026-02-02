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

    /// <summary>
    /// Constructor del cliente gRPC
    /// </summary>
    /// <param name="cliente">Cliente gRPC para comunicación con el servicio de menú</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public ClienteGrpcMenu(
        MenuGrpc.MenuGrpcClient cliente,
        ILogger<ClienteGrpcMenu> logger)
    {
        _cliente = cliente;
        _logger = logger;
    }

    /// <summary>
    /// Obtiene una lista de componentes de menú por sus IDs desde el servicio externo vía gRPC
    /// </summary>
    /// <param name="idsComponentes">Lista de IDs de los componentes a obtener</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de Value Objects de ComponenteMenuVO</returns>
    /// <exception cref="InvalidOperationException">Si hay un error en la comunicación gRPC</exception>
    public async Task<List<ComponenteMenuVO>> ObtenerComponentesPorIdsAsync(
        List<Guid> idsComponentes,
        CancellationToken cancellationToken = default)
    {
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

            return componentes;
        }
        catch (RpcException ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al comunicarse con menu-api vía gRPC: {Mensaje}", mensaje);
            }
            throw new InvalidOperationException(
                "Error al obtener componentes del servicio de menú", ex);
        }
    }
}

