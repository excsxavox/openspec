using Grpc.Core;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Grpc.Perfil;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Obtiene el nombre de un perfil por su ID vía gRPC (rpc ObtenerPorId).
/// </summary>
public class ObtenerNombrePerfilPorIdGrpc : IObtenerNombrePerfilPorId
{
    private const string ClaveIdPerfil = "IdPerfil";

    private readonly PerfilGrpc.PerfilGrpcClient _client;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el cliente que resuelve el nombre del perfil por ID.
    /// </summary>
    /// <param name="client">Cliente gRPC de Perfil</param>
    /// <param name="loggerEventGrid">Logger estructurado</param>
    public ObtenerNombrePerfilPorIdGrpc(
        PerfilGrpc.PerfilGrpcClient client,
        ILoggerPort loggerEventGrid)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<string?> ObtenerNombrePerfilAsync(Guid idPerfil, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ObtenerPerfilPorIdSolicitud
            {
                IdPerfil = idPerfil.ToString()
            };

            var respuesta = await _client.ObtenerPorIdAsync(
                request,
                cancellationToken: cancellationToken);

            return respuesta?.NombrePerfil;
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            _loggerEventGrid.Debug("No se encontró perfil por ID", new Dictionary<string, string> { { ClaveIdPerfil, idPerfil.ToString() } });
            return null;
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded || ex.StatusCode == StatusCode.Cancelled)
        {
            _loggerEventGrid.Debug("Timeout o cancelación al obtener perfil por ID", new Dictionary<string, string>
            {
                { ClaveIdPerfil, idPerfil.ToString() },
                { "StatusCode", ex.StatusCode.ToString() }
            });
            return null;
        }
        catch (OperationCanceledException)
        {
            _loggerEventGrid.Debug("Operación cancelada al obtener perfil por ID", new Dictionary<string, string> { { ClaveIdPerfil, idPerfil.ToString() } });
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener nombre de perfil por ID vía gRPC.", ex, new Dictionary<string, string>
            {
                { ClaveIdPerfil, idPerfil.ToString() },
                { "TipoExcepcion", ex.GetType().Name }
            });
            return null;
        }
    }
}
