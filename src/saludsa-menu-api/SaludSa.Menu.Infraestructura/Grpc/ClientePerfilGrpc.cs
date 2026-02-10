using Grpc.Net.Client;
using SaludSa.Compartido.Grpc.Perfil;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Menu.Core.Puertos.Salida;

namespace SaludSa.Menu.Infraestructura.Grpc;

/// <summary>
/// Implementación del cliente gRPC de Perfil API
/// </summary>
public class ClientePerfilGrpc : IClientePerfilGrpc
{
    private readonly PerfilGrpc.PerfilGrpcClient _grpcClient;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Constructor del cliente gRPC
    /// </summary>
    /// <param name="grpcClient">Cliente gRPC generado desde protobuf</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public ClientePerfilGrpc(
        PerfilGrpc.PerfilGrpcClient grpcClient,
        ILoggerPort logger)
    {
        _grpcClient = grpcClient ?? throw new ArgumentNullException(nameof(grpcClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Obtiene los IDs de ComponentesUI asignados al perfil activo de un usuario
    /// </summary>
    public async Task<IEnumerable<Guid>> ObtenerComponentesUIUsuarioAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var solicitud = new ObtenerComponentesUIUsuarioSolicitud
            {
                IdUsuario = idUsuario.ToString()
            };

            var respuesta = await _grpcClient.ObtenerComponentesUIUsuarioAsync(
                solicitud,
                cancellationToken: cancellationToken);

            if (!respuesta.TienePerfil)
            {
                return Enumerable.Empty<Guid>();
            }

            var idComponentesUI = respuesta.IdComponentesUi
                .Where(id => Guid.TryParse(id, out _))
                .Select(id => Guid.Parse(id))
                .ToList();

            return idComponentesUI;
        }
        catch (Exception ex)
        {
            _logger.Error(
                $"Error al obtener ComponentesUI del usuario {idUsuario} desde Perfil API",
                ex);
            return Enumerable.Empty<Guid>();
        }
    }
}
