using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Perfil.Api.Grpc;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Usuarios.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de dominio para obtener información de perfiles de usuarios
/// </summary>
public class ServicioPerfilUsuario : IServicioPerfilUsuario
{
    private readonly IClientePerfilGrpc _clientePerfilGrpc;
    private readonly ILoggerPort _loggerEventGrid;

    public ServicioPerfilUsuario(
        IClientePerfilGrpc clientePerfilGrpc,
        ILoggerPort loggerEventGrid)
    {
        _clientePerfilGrpc = clientePerfilGrpc ?? throw new ArgumentNullException(nameof(clientePerfilGrpc));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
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
            _loggerEventGrid.Error("Error al obtener nombre de perfil para usuario", ex);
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
            _loggerEventGrid.Error("Error al verificar perfil", ex);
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
            _loggerEventGrid.Error("Error al obtener perfil por ID", ex);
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

            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener ID de perfil para usuario", ex);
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
                throw new InvalidOperationException($"Error al asignar perfil: {respuesta.Mensaje}");
            }
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al asignar perfil al usuario", ex);
            throw new ErrorOperacionException("Error al asignar perfil al usuario", ex);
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
                throw new InvalidOperationException($"Error al actualizar perfil: {respuesta.Mensaje}");
            }
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al actualizar perfil del usuario", ex);
            throw new ErrorOperacionException("Error al actualizar perfil del usuario", ex);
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
            _loggerEventGrid.Error("Error al obtener perfiles por compañía", ex);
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

    /// <summary>
    /// Obtiene los IDs de usuarios que tienen un perfil con el ComponenteUI indicado por código.
    /// </summary>
    public async Task<List<Guid>> ObtenerUsuariosPorCodigoComponenteUIAsync(
        Guid idCompania,
        string codigoComponenteUI,
        CancellationToken cancellationToken = default)
    {
        return await _clientePerfilGrpc.ObtenerUsuariosPorCodigoComponenteUIAsync(
            idCompania,
            codigoComponenteUI,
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
            _loggerEventGrid.Error("Error al obtener perfiles activos por usuarios", ex);
            return new Dictionary<Guid, PerfilDto?>();
        }
    }
}

