using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Perfil.Api.Grpc;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de dominio para obtener información de perfiles de usuarios
/// </summary>
public class ServicioPerfilUsuario : IServicioPerfilUsuario
{
    private readonly IClientePerfilGrpc _clientePerfilGrpc;
    private readonly ILogger<ServicioPerfilUsuario> _logger;

    public ServicioPerfilUsuario(
        IClientePerfilGrpc clientePerfilGrpc,
        ILogger<ServicioPerfilUsuario> logger)
    {
        _clientePerfilGrpc = clientePerfilGrpc;
        _logger = logger;
    }

    public async Task<string?> ObtenerNombrePerfilAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var perfil = await _clientePerfilGrpc.ObtenerPerfilActivoPorUsuarioAsync(
                idUsuario,
                cancellationToken);

            return perfil?.NombrePerfil;
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener nombre de perfil para usuario: {IdUsuario}", idUsuario);
            }
            return null;
        }
    }

    public async Task<bool> VerificarPerfilActivoAsync(
        Guid idPerfil,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var (existe, activo) = await _clientePerfilGrpc.VerificarPerfilAsync(
                idPerfil,
                cancellationToken);

            return existe && activo;
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al verificar perfil: {IdPerfil}", idPerfil);
            }
            return false;
        }
    }

    public async Task<PerfilDto?> ObtenerPerfilPorIdAsync(
        Guid idPerfil,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var perfilGrpc = await _clientePerfilGrpc.ObtenerPerfilPorIdAsync(idPerfil, cancellationToken);
            
            if (perfilGrpc == null)
                return null;

            if (!Guid.TryParse(perfilGrpc.IdPerfil, out var idPerfilGuid) ||
                !Guid.TryParse(perfilGrpc.IdCompania, out var idCompaniaGuid))
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("Error al parsear GUIDs del perfil: {IdPerfil}", idPerfil);
                }
                return null;
            }

            return new PerfilDto(
                idPerfilGuid,
                perfilGrpc.CodigoPerfil,
                perfilGrpc.NombrePerfil,
                perfilGrpc.DescripcionPerfil,
                idCompaniaGuid,
                perfilGrpc.Activo
            );
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener perfil por ID: {IdPerfil}", idPerfil);
            }
            return null;
        }
    }

    public async Task<Guid?> ObtenerIdPerfilAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var perfil = await _clientePerfilGrpc.ObtenerPerfilActivoPorUsuarioAsync(idUsuario, cancellationToken);
            
            if (perfil == null)
                return null;

            if (Guid.TryParse(perfil.IdPerfil, out var idPerfilGuid))
            {
                return idPerfilGuid;
            }

            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("Error al parsear IdPerfil del usuario: {IdUsuario}", idUsuario);
            }
            return null;
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener ID de perfil para usuario: {IdUsuario}", idUsuario);
            }
            return null;
        }
    }

    public async Task AsignarPerfilAUsuarioAsync(
        Guid idUsuario,
        Guid idPerfil,
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var respuesta = await _clientePerfilGrpc.AsignarPerfilAUsuarioAsync(
                idUsuario,
                idPerfil,
                idCompania,
                cancellationToken);

            if (!respuesta.Exito)
            {
                var mensaje = respuesta.Mensaje;
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("Error al asignar perfil: {Mensaje}", mensaje);
                }
                throw new InvalidOperationException($"Error al asignar perfil: {mensaje}");
            }
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al asignar perfil {IdPerfil} al usuario {IdUsuario}", idPerfil, idUsuario);
            }
            throw;
        }
    }

    public async Task ActualizarPerfilUsuarioAsync(
        Guid idUsuario,
        Guid idPerfil,
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var respuesta = await _clientePerfilGrpc.ActualizarPerfilUsuarioAsync(
                idUsuario,
                idPerfil,
                idCompania,
                cancellationToken);

            if (!respuesta.Exito)
            {
                var mensaje = respuesta.Mensaje;
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("Error al actualizar perfil: {Mensaje}", mensaje);
                }
                throw new InvalidOperationException($"Error al actualizar perfil: {mensaje}");
            }
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al actualizar perfil {IdPerfil} del usuario {IdUsuario}", idPerfil, idUsuario);
            }
            throw;
        }
    }

    public async Task<List<PerfilDto>> ObtenerPerfilesPorCompaniaAsync(
        Guid? idCompania,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var respuesta = await _clientePerfilGrpc.ObtenerPerfilesPorCompaniaAsync(idCompania, cancellationToken);

            if (!respuesta.Exito)
            {
                if (_logger.IsEnabled(LogLevel.Error))
                {
                    _logger.LogError("Error al obtener perfiles por compañía: {Mensaje}", respuesta.Mensaje);
                }
                return new List<PerfilDto>();
            }

            var perfiles = new List<PerfilDto>();
            foreach (var perfilGrpc in respuesta.Perfiles)
            {
                if (Guid.TryParse(perfilGrpc.IdPerfil, out var idPerfilGuid) &&
                    Guid.TryParse(perfilGrpc.IdCompania, out var idCompaniaGuid))
                {
                    perfiles.Add(new PerfilDto(
                        idPerfilGuid,
                        perfilGrpc.CodigoPerfil,
                        perfilGrpc.NombrePerfil,
                        perfilGrpc.DescripcionPerfil,
                        idCompaniaGuid,
                        perfilGrpc.Activo
                    ));
                }
            }

            return perfiles;
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener perfiles por compañía: {IdCompania}", idCompania);
            }
            return new List<PerfilDto>();
        }
    }

    public async Task<List<Guid>> ObtenerUsuariosPorPerfilesAsync(
        List<Guid> idPerfiles,
        Guid idCompania,  // MANDATORY
        CancellationToken cancellationToken = default)
    {
        return await _clientePerfilGrpc.ObtenerUsuariosPorPerfilesAsync(
            idPerfiles, 
            idCompania,  // Pass through
            cancellationToken);
    }

    public async Task<Dictionary<Guid, PerfilDto?>> ObtenerPerfilesActivosPorUsuariosAsync(
        List<Guid> idsUsuarios,
        Guid idCompania,  // MANDATORY
        CancellationToken cancellationToken = default)
    {
        try
        {
            var perfilesGrpc = await _clientePerfilGrpc.ObtenerPerfilesActivosPorUsuariosAsync(
                idsUsuarios, 
                idCompania,  // Pass through
                cancellationToken);
            
            var resultado = new Dictionary<Guid, PerfilDto?>();
            
            foreach (var kvp in perfilesGrpc)
            {
                if (kvp.Value != null)
                {
                    if (Guid.TryParse(kvp.Value.IdPerfil, out var idPerfilGuid) &&
                        Guid.TryParse(kvp.Value.IdCompania, out var idCompaniaGuid))
                    {
                        resultado[kvp.Key] = new PerfilDto(
                            idPerfilGuid,
                            kvp.Value.CodigoPerfil,
                            kvp.Value.NombrePerfil,
                            kvp.Value.DescripcionPerfil,
                            idCompaniaGuid,
                            kvp.Value.Activo
                        );
                    }
                    else
                    {
                        resultado[kvp.Key] = null;
                    }
                }
                else
                {
                    resultado[kvp.Key] = null;
                }
            }
            
            return resultado;
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener perfiles activos por usuarios");
            }
            return new Dictionary<Guid, PerfilDto?>();
        }
    }
}

