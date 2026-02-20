using Grpc.Core;
using SaludSa.Compartido.Logging.Abstractions;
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
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del cliente gRPC
    /// </summary>
    /// <param name="cliente">Cliente gRPC para comunicación con el servicio de menú</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    public ClienteGrpcMenu(
        MenuGrpc.MenuGrpcClient cliente,
        ILoggerPort loggerEventGrid)
    {
        _cliente = cliente ?? throw new ArgumentNullException(nameof(cliente));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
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
            _loggerEventGrid.Error("Error al comunicarse con menu-api vía gRPC", ex);
            throw new InvalidOperationException(
                "Error al obtener componentes del servicio de menú", ex);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error inesperado al obtener componentes del servicio de menú", ex);
            throw new InvalidOperationException(
                "Error inesperado al obtener componentes del servicio de menú", ex);
        }
    }

    /// <summary>
    /// Obtiene un componente de menú por su código desde el servicio externo vía gRPC
    /// </summary>
    /// <param name="codigoComponente">Código del componente a obtener</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Value Object del ComponenteMenuVO encontrado, o null si no existe</returns>
    /// <exception cref="InvalidOperationException">Si hay un error en la comunicación gRPC</exception>
    public async Task<ComponenteMenuVO?> ObtenerComponentePorCodigoAsync(
        string codigoComponente,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ObtenerComponentePorCodigoSolicitud
            {
                Codigo = codigoComponente
            };

            var response = await _cliente.ObtenerComponentePorCodigoAsync(
                request,
                cancellationToken: cancellationToken);

            // Si no hay componente en la respuesta, retornar null
            if (response.Componente == null || string.IsNullOrEmpty(response.Componente.Id))
            {
                return null;
            }

            var componente = response.Componente;
            return new ComponenteMenuVO(
                Guid.Parse(componente.Id),
                componente.Codigo,
                componente.Nombre,
                string.IsNullOrEmpty(componente.Icono) ? null : componente.Icono,
                string.IsNullOrEmpty(componente.Ruta) ? null : componente.Ruta,
                componente.Orden,
                componente.EsVisible,
                componente.Activo,
                string.IsNullOrEmpty(componente.IdPadre) ? null : Guid.Parse(componente.IdPadre)
            );
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error("Error al comunicarse con menu-api vía gRPC para obtener componente por código", ex);
            throw new InvalidOperationException(
                "Error al obtener componente del servicio de menú por código", ex);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error inesperado al obtener componente del servicio de menú por código", ex);
            throw new InvalidOperationException(
                "Error inesperado al obtener componente del servicio de menú por código", ex);
        }
    }
}

