using Grpc.Net.Client;
using SaludSa.Perfil.Api.Grpc;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Infraestructura.Servicios;

/// <summary>
/// Cliente gRPC para el servicio de Perfiles
/// </summary>
public interface IClientePerfilGrpc
{
    /// <summary>
    /// Obtiene un perfil por su ID
    /// </summary>
    Task<PerfilRespuestaGrpc?> ObtenerPerfilPorIdAsync(Guid idPerfil, CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifica si un perfil existe y está activo
    /// </summary>
    Task<(bool Existe, bool Activo)> VerificarPerfilAsync(Guid idPerfil, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el perfil activo de un usuario
    /// </summary>
    Task<PerfilRespuestaGrpc?> ObtenerPerfilActivoPorUsuarioAsync(Guid idUsuario, CancellationToken cancellationToken = default);
}

/// <summary>
/// Implementación del cliente gRPC para el servicio de Perfiles
/// </summary>
public class ClientePerfilGrpc : IClientePerfilGrpc
{
    private readonly PerfilGrpc.PerfilGrpcClient _client;
    private readonly ILogger<ClientePerfilGrpc> _logger;

    public ClientePerfilGrpc(
        PerfilGrpc.PerfilGrpcClient client,
        ILogger<ClientePerfilGrpc> logger)
    {
        _client = client;
        _logger = logger;
    }

    public async Task<PerfilRespuestaGrpc?> ObtenerPerfilPorIdAsync(
        Guid idPerfil,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Obteniendo perfil por ID vía gRPC: {IdPerfil}", idPerfil);

            var request = new ObtenerPerfilPorIdSolicitud
            {
                IdPerfil = idPerfil.ToString()
            };

            var respuesta = await _client.ObtenerPorIdAsync(request, cancellationToken: cancellationToken);

            _logger.LogInformation("Perfil obtenido exitosamente: {CodigoPerfil}", respuesta.CodigoPerfil);

            return respuesta;
        }
        catch (Grpc.Core.RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.NotFound)
        {
            _logger.LogWarning("Perfil no encontrado: {IdPerfil}", idPerfil);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener perfil por ID vía gRPC: {IdPerfil}", idPerfil);
            throw;
        }
    }

    public async Task<(bool Existe, bool Activo)> VerificarPerfilAsync(
        Guid idPerfil,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Verificando existencia de perfil vía gRPC: {IdPerfil}", idPerfil);

            var request = new ExistePerfilSolicitud
            {
                IdPerfil = idPerfil.ToString()
            };

            var respuesta = await _client.ExisteYActivoAsync(request, cancellationToken: cancellationToken);

            return (respuesta.Existe, respuesta.Activo);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al verificar perfil vía gRPC: {IdPerfil}", idPerfil);
            return (false, false);
        }
    }

    public async Task<PerfilRespuestaGrpc?> ObtenerPerfilActivoPorUsuarioAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Obteniendo perfil activo por usuario vía gRPC: {IdUsuario}", idUsuario);

            var request = new ObtenerPerfilActivoPorUsuarioSolicitud
            {
                IdUsuario = idUsuario.ToString()
            };

            var respuesta = await _client.ObtenerPerfilActivoPorUsuarioAsync(request, cancellationToken: cancellationToken);

            _logger.LogInformation("Perfil activo obtenido exitosamente: {CodigoPerfil}", respuesta.CodigoPerfil);

            return respuesta;
        }
        catch (Grpc.Core.RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.NotFound)
        {
            _logger.LogWarning("No se encontró perfil activo para usuario: {IdUsuario}", idUsuario);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener perfil activo por usuario vía gRPC: {IdUsuario}", idUsuario);
            throw;
        }
    }
}

