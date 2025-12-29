using Grpc.Core;
using SaludSa.Perfil.Api.Grpc;
using SaludSa.Perfil.Core.Aplicacion.CasosDeUso;
using SaludSa.Perfil.Core.Puertos;
using Microsoft.Extensions.Logging;
using SaludSa.Perfil.Core.Dominio.Entidades;

namespace SaludSa.Perfil.Api.Grpc;

/// <summary>
/// Implementación del servicio gRPC de Perfiles
/// </summary>
public class PerfilServicioGrpc : PerfilGrpc.PerfilGrpcBase
{
    private readonly ObtenerPerfilPorIdCasoDeUso _obtenerPerfilPorIdCasoDeUso;
    private readonly IRepositorioPerfil _repositorioPerfil;
    private readonly IRepositorioUsuarioPerfil _repositorioUsuarioPerfil;
    private readonly ILogger<PerfilServicioGrpc> _logger;

    public PerfilServicioGrpc(
        ObtenerPerfilPorIdCasoDeUso obtenerPerfilPorIdCasoDeUso,
        IRepositorioPerfil repositorioPerfil,
        IRepositorioUsuarioPerfil repositorioUsuarioPerfil,
        ILogger<PerfilServicioGrpc> logger)
    {
        _obtenerPerfilPorIdCasoDeUso = obtenerPerfilPorIdCasoDeUso;
        _repositorioPerfil = repositorioPerfil;
        _repositorioUsuarioPerfil = repositorioUsuarioPerfil;
        _logger = logger;
    }

    public override async Task<PerfilRespuestaGrpc> ObtenerPorId(
        ObtenerPerfilPorIdSolicitud request,
        ServerCallContext context)
    {
        _logger.LogInformation("Solicitud gRPC: ObtenerPerfilPorId con ID: {IdPerfil}", request.IdPerfil);

        try
        {
            if (!Guid.TryParse(request.IdPerfil, out var idPerfil))
            {
                _logger.LogWarning("ID de perfil inválido: {IdPerfil}", request.IdPerfil);
                throw new RpcException(new Status(StatusCode.InvalidArgument, "ID de perfil inválido"));
            }

            var perfil = await _repositorioPerfil.ObtenerPorIdAsync(idPerfil, context.CancellationToken);

            if (perfil == null)
            {
                _logger.LogWarning("Perfil no encontrado: {IdPerfil}", idPerfil);
                throw new RpcException(new Status(StatusCode.NotFound, $"Perfil con ID {idPerfil} no encontrado"));
            }

            return new PerfilRespuestaGrpc
            {
                IdPerfil = perfil.IdPerfil.ToString(),
                CodigoPerfil = perfil.CodigoPerfil,
                NombrePerfil = perfil.NombrePerfil,
                DescripcionPerfil = perfil.DescripcionPerfil ?? string.Empty,
                IdCompania = perfil.IdCompania.ToString(),
                Activo = perfil.Activo
            };
        }
        catch (RpcException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener perfil por ID");
            throw new RpcException(new Status(StatusCode.Internal, $"Error interno: {ex.Message}"));
        }
    }

    public override async Task<ExistePerfilRespuesta> ExisteYActivo(
        ExistePerfilSolicitud request,
        ServerCallContext context)
    {
        _logger.LogInformation("Solicitud gRPC: ExisteYActivo con ID: {IdPerfil}", request.IdPerfil);

        try
        {
            if (!Guid.TryParse(request.IdPerfil, out var idPerfil))
            {
                _logger.LogWarning("ID de perfil inválido: {IdPerfil}", request.IdPerfil);
                return new ExistePerfilRespuesta
                {
                    Existe = false,
                    Activo = false
                };
            }

            var perfil = await _repositorioPerfil.ObtenerPorIdAsync(idPerfil, context.CancellationToken);

            return new ExistePerfilRespuesta
            {
                Existe = perfil != null,
                Activo = perfil?.Activo ?? false
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al verificar existencia de perfil");
            return new ExistePerfilRespuesta
            {
                Existe = false,
                Activo = false
            };
        }
    }

    public override async Task<PerfilRespuestaGrpc> ObtenerPerfilActivoPorUsuario(
        ObtenerPerfilActivoPorUsuarioSolicitud request,
        ServerCallContext context)
    {
        _logger.LogInformation("Solicitud gRPC: ObtenerPerfilActivoPorUsuario con ID: {IdUsuario}", request.IdUsuario);

        try
        {
            if (!Guid.TryParse(request.IdUsuario, out var idUsuario))
            {
                _logger.LogWarning("ID de usuario inválido: {IdUsuario}", request.IdUsuario);
                throw new RpcException(new Status(StatusCode.InvalidArgument, "ID de usuario inválido"));
            }

            var perfilUsuario = await _repositorioUsuarioPerfil.ObtenerPerfilActivoPorUsuarioAsync(
                idUsuario,
                context.CancellationToken);

            if (perfilUsuario == null)
            {
                _logger.LogWarning("No se encontró perfil activo para usuario: {IdUsuario}", idUsuario);
                throw new RpcException(new Status(StatusCode.NotFound, $"No se encontró perfil activo para el usuario {idUsuario}"));
            }

            var perfil = await _repositorioPerfil.ObtenerPorIdAsync(perfilUsuario.IdPerfil, context.CancellationToken);

            if (perfil == null)
            {
                _logger.LogWarning("Perfil no encontrado: {IdPerfil}", perfilUsuario.IdPerfil);
                throw new RpcException(new Status(StatusCode.NotFound, $"Perfil con ID {perfilUsuario.IdPerfil} no encontrado"));
            }

            return new PerfilRespuestaGrpc
            {
                IdPerfil = perfil.IdPerfil.ToString(),
                CodigoPerfil = perfil.CodigoPerfil,
                NombrePerfil = perfil.NombrePerfil,
                DescripcionPerfil = perfil.DescripcionPerfil ?? string.Empty,
                IdCompania = perfil.IdCompania.ToString(),
                Activo = perfil.Activo
            };
        }
        catch (RpcException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener perfil activo por usuario");
            throw new RpcException(new Status(StatusCode.Internal, $"Error interno: {ex.Message}"));
        }
    }
}

