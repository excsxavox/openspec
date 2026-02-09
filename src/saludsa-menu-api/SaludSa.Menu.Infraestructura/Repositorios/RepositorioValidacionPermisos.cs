using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Menu.Core.Dominio.Entidades;
using SaludSa.Menu.Core.Puertos.Salida;
using SaludSa.Menu.Infraestructura.Persistencia;

namespace SaludSa.Menu.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio para validación de permisos
/// Consulta la cadena: UsuarioPerfil → Perfil → PerfilComponenteUI → ComponenteUI → ComponenteUiPermiso → Permiso
/// </summary>
public class RepositorioValidacionPermisos : IRepositorioValidacionPermisos
{
    private readonly MenuContextoDb _contexto;
    private readonly IClientePerfilGrpc _clientePerfilGrpc;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Constructor del repositorio
    /// </summary>
    /// <param name="contexto">Contexto de base de datos</param>
    /// <param name="clientePerfilGrpc">Cliente gRPC para consultar Perfil API</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public RepositorioValidacionPermisos(
        MenuContextoDb contexto,
        IClientePerfilGrpc clientePerfilGrpc,
        ILoggerPort logger)
    {
        _contexto = contexto ?? throw new ArgumentNullException(nameof(contexto));
        _clientePerfilGrpc = clientePerfilGrpc ?? throw new ArgumentNullException(nameof(clientePerfilGrpc));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Obtiene un permiso que coincide con la ruta API para los ComponentesUI del usuario
    /// </summary>
    public async Task<Permiso?> ObtenerPermisoPorRutaAsync(
        Guid idUsuario,
        string rutaApi,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // 1. Obtener ComponentesUI del usuario desde Perfil API vía gRPC
            var idComponentesUI = await _clientePerfilGrpc.ObtenerComponentesUIUsuarioAsync(
                idUsuario,
                cancellationToken);

            var idComponentesUILista = idComponentesUI.ToList();
            if (idComponentesUILista.Count == 0)
            {
                return null;
            }

            // 2. Consultar permisos asociados a esos ComponentesUI que coincidan con la ruta API
            // La consulta valida:
            // - ComponenteUiPermiso.Permitido == true
            // - ComponenteUiPermiso.Activo == true
            // - Permiso.Activo == true
            // - Permiso.API == rutaApi (comparación case-insensitive)
            var permiso = await _contexto.ComponenteUiPermisos
                .Include(cup => cup.Permiso)
                .Where(cup => idComponentesUILista.Contains(cup.IdComponenteUI)
                    && cup.Permitido
                    && cup.Activo
                    && cup.Permiso.Activo
                    && cup.Permiso.API != null
                    && cup.Permiso.API.Equals(rutaApi, StringComparison.OrdinalIgnoreCase))
                .Select(cup => cup.Permiso)
                .FirstOrDefaultAsync(cancellationToken);

            return permiso;
        }
        catch (Exception ex)
        {
            _logger.Error(
                $"Error al obtener permiso por ruta para usuario {idUsuario} en ruta {rutaApi}",
                ex);
            return null;
        }
    }

    /// <summary>
    /// Obtiene todos los permisos del usuario asociados a sus ComponentesUI
    /// </summary>
    public async Task<IEnumerable<Permiso>> ObtenerPermisosUsuarioAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // 1. Obtener ComponentesUI del usuario desde Perfil API vía gRPC
            var idComponentesUI = await _clientePerfilGrpc.ObtenerComponentesUIUsuarioAsync(
                idUsuario,
                cancellationToken);

            var idComponentesUILista = idComponentesUI.ToList();
            if (idComponentesUILista.Count == 0)
            {
                return Enumerable.Empty<Permiso>();
            }

            // 2. Consultar todos los permisos asociados a esos ComponentesUI
            var permisos = await _contexto.ComponenteUiPermisos
                .Include(cup => cup.Permiso)
                .Where(cup => idComponentesUILista.Contains(cup.IdComponenteUI)
                    && cup.Permitido
                    && cup.Activo
                    && cup.Permiso.Activo)
                .Select(cup => cup.Permiso)
                .Distinct()
                .ToListAsync(cancellationToken);

            return permisos;
        }
        catch (Exception ex)
        {
            _logger.Error(
                $"Error al obtener permisos del usuario {idUsuario}",
                ex);
            return Enumerable.Empty<Permiso>();
        }
    }
}
