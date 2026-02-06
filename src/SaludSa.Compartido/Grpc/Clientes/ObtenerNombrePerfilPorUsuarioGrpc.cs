using Grpc.Core;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Grpc.Perfil;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Implementación que obtiene el nombre del perfil activo del usuario vía gRPC al servicio de Perfil.
/// Equivalente a ObtenerNombrePerfilAsync(idUsuario) usando ObtenerPerfilActivoPorUsuario.
/// </summary>
public class ObtenerNombrePerfilPorUsuarioGrpc : IObtenerNombrePerfilPorUsuario
{
    private readonly PerfilGrpc.PerfilGrpcClient _client;
    private readonly ILogger<ObtenerNombrePerfilPorUsuarioGrpc> _logger;

    public ObtenerNombrePerfilPorUsuarioGrpc(
        PerfilGrpc.PerfilGrpcClient client,
        ILogger<ObtenerNombrePerfilPorUsuarioGrpc> logger)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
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
            if (_logger.IsEnabled(LogLevel.Debug))
                _logger.LogDebug(ex, "No se encontró perfil activo para usuario: {IdUsuario}", idUsuario);
            return null;
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
                _logger.LogWarning(ex, "Error al obtener nombre de perfil para usuario {IdUsuario} vía gRPC. Se registrará auditoría sin perfil.", idUsuario);
            return null;
        }
    }
}
