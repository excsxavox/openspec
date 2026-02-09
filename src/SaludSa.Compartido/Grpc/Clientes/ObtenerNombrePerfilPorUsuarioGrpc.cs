using Grpc.Core;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Grpc.Perfil;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Implementación que obtiene el nombre del perfil activo del usuario vía gRPC al servicio de Perfil.
/// Equivalente a ObtenerNombrePerfilAsync(idUsuario) usando ObtenerPerfilActivoPorUsuario.
/// </summary>
public class ObtenerNombrePerfilPorUsuarioGrpc : IObtenerNombrePerfilPorUsuario
{
    private const string ClaveIdUsuario = "IdUsuario";

    private readonly PerfilGrpc.PerfilGrpcClient _client;
    private readonly ILoggerPort _loggerEventGrid;

    public ObtenerNombrePerfilPorUsuarioGrpc(
        PerfilGrpc.PerfilGrpcClient client,
        ILoggerPort loggerEventGrid)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<string?> ObtenerNombrePerfilAsync(Guid idUsuario, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ObtenerPerfilActivoPorUsuarioSolicitud
            {
                IdUsuario = idUsuario.ToString()
            };

            var respuesta = await _client.ObtenerPerfilActivoPorUsuarioAsync(request, cancellationToken: cancellationToken);

            return respuesta?.NombrePerfil;
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            _loggerEventGrid.Debug("No se encontró perfil activo para usuario", new Dictionary<string, string> { { ClaveIdUsuario, idUsuario.ToString() } });
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener nombre de perfil para usuario vía gRPC. Se registrará auditoría sin perfil.", ex, new Dictionary<string, string> { { ClaveIdUsuario, idUsuario.ToString() } });
            return null;
        }
    }
}
