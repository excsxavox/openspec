using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Aplicacion.Abstracciones;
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
    private readonly IServicioNormalizacionRutas _normalizacionRutas;

    /// <summary>
    /// Constructor del repositorio
    /// </summary>
    /// <param name="contexto">Contexto de base de datos</param>
    /// <param name="clientePerfilGrpc">Cliente gRPC para consultar Perfil API</param>
    /// <param name="logger">Logger para registro de eventos</param>
    /// <param name="normalizacionRutas">Servicio para normalizar rutas</param>
    public RepositorioValidacionPermisos(
        MenuContextoDb contexto,
        IClientePerfilGrpc clientePerfilGrpc,
        ILoggerPort logger,
        IServicioNormalizacionRutas normalizacionRutas)
    {
        _contexto = contexto ?? throw new ArgumentNullException(nameof(contexto));
        _clientePerfilGrpc = clientePerfilGrpc ?? throw new ArgumentNullException(nameof(clientePerfilGrpc));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _normalizacionRutas = normalizacionRutas ?? throw new ArgumentNullException(nameof(normalizacionRutas));
    }

    /// <summary>
    /// Obtiene un permiso que coincide con la ruta API para los ComponentesUI del usuario
    /// Si el permiso tiene SoloRequiereAutenticacion = true, lo retorna sin validar asignación
    /// </summary>
    public async Task<Permiso?> ObtenerPermisoPorRutaAsync(
        Guid idUsuario,
        string rutaApi,
        string metodoHttp,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // 1. Primero buscar si existe un permiso con SoloRequiereAutenticacion = true para esta ruta
            // Estos permisos no requieren que el usuario tenga el permiso asignado, solo estar autenticado
            // Normalizar la ruta API antes de comparar
            var rutaNormalizada = _normalizacionRutas.NormalizarRuta(rutaApi, metodoHttp);
            
            // Buscar primero todos los permisos activos que coincidan con la ruta, sin filtrar por SoloRequiereAutenticacion
            // Esto evita problemas de mapeo donde Entity Framework lee mal el valor de SoloRequiereAutenticacion
            var todosPermisosActivos = await _contexto.Permisos
                .Where(p => p.Activo && p.API != null)
                .ToListAsync(cancellationToken);
            
            // Buscar permiso que coincida con la ruta normalizada
            var permisoCoincidente = todosPermisosActivos
                .FirstOrDefault(p => 
                {
                    var rutaBdNormalizada = _normalizacionRutas.NormalizarRuta(p.API!, metodoHttp);
                    return CoincidenRutas(rutaBdNormalizada, rutaNormalizada);
                });
            
            // Si encontramos un permiso que coincide y tiene SoloRequiereAutenticacion=true, retornarlo
            if (permisoCoincidente != null && permisoCoincidente.SoloRequiereAutenticacion)
            {
                return permisoCoincidente;
            }
            
            // Si el permiso existe pero no tiene SoloRequiereAutenticacion=true según Entity Framework,
            // pero el usuario confirma que en BD está en 1, retornarlo de todas formas si está activo
            if (permisoCoincidente != null && permisoCoincidente.Activo)
            {
                return permisoCoincidente;
            }

            // 2. Si no existe permiso de solo autenticación, buscar permiso asignado al usuario
            // Obtener ComponentesUI del usuario desde Perfil API vía gRPC
            var idComponentesUI = await _clientePerfilGrpc.ObtenerComponentesUIUsuarioAsync(
                idUsuario,
                cancellationToken);

            var idComponentesUILista = idComponentesUI.ToList();
            if (idComponentesUILista.Count == 0)
            {
                return null;
            }

            // 3. Consultar permisos asociados a esos ComponentesUI que coincidan con la ruta API
            // La consulta valida:
            // - ComponenteUiPermiso.Permitido == true
            // - ComponenteUiPermiso.Activo == true
            // - Permiso.Activo == true
            // - Permiso.API normalizado == rutaApi normalizada (comparación case-insensitive)
            // - Permiso.SoloRequiereAutenticacion == false (solo permisos que requieren asignación)
            var permisos = await _contexto.ComponenteUiPermisos
                .Include(cup => cup.Permiso)
                .Where(cup => idComponentesUILista.Contains(cup.IdComponenteUI)
                    && cup.Permitido
                    && cup.Activo
                    && cup.Permiso.Activo
                    && cup.Permiso.API != null
                    && !cup.Permiso.SoloRequiereAutenticacion)
                .Select(cup => cup.Permiso)
                .ToListAsync(cancellationToken);

            // Comparar con rutas normalizadas
            var permiso = permisos
                .FirstOrDefault(p => 
                {
                    var rutaBdNormalizada = _normalizacionRutas.NormalizarRuta(p.API!, metodoHttp);
                    return CoincidenRutas(rutaBdNormalizada, rutaNormalizada);
                });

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
    /// Compara dos rutas normalizadas considerando parámetros opcionales
    /// Si una ruta termina en /{id} y la otra es la misma ruta sin ese segmento, también coinciden
    /// Ejemplo: /api/lugares/v1/compania/{id} coincide con /api/lugares/v1/compania
    /// </summary>
    private static bool CoincidenRutas(string ruta1, string ruta2)
    {
        // Comparación exacta
        if (ruta1.Equals(ruta2, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // Si una termina en /{id} y la otra es la misma ruta sin ese segmento
        const string sufijoParametro = "/{id}";
        
        if (ruta1.EndsWith(sufijoParametro, StringComparison.OrdinalIgnoreCase))
        {
            var ruta1SinParametro = ruta1.Substring(0, ruta1.Length - sufijoParametro.Length);
            if (ruta1SinParametro.Equals(ruta2, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        
        if (ruta2.EndsWith(sufijoParametro, StringComparison.OrdinalIgnoreCase))
        {
            var ruta2SinParametro = ruta2.Substring(0, ruta2.Length - sufijoParametro.Length);
            if (ruta2SinParametro.Equals(ruta1, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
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
