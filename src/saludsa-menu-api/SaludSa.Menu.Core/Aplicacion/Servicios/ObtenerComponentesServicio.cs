using SaludSa.Menu.Core.Aplicacion.DTOs;
using SaludSa.Menu.Core.Dominio.Entidades;
using SaludSa.Menu.Core.Puertos.Entrada;
using SaludSa.Menu.Core.Puertos.Salida;

namespace SaludSa.Menu.Core.Aplicacion.Servicios;

/// <summary>
/// Servicio de aplicación para obtener componentes de UI
/// </summary>
public class ObtenerComponentesServicio : IObtenerComponentesServicio
{
    private readonly IComponenteUIRepositorio _repositorio;

    /// <summary>
    /// Constructor del servicio
    /// </summary>
    /// <param name="repositorio">Repositorio para acceso a componentes UI</param>
    public ObtenerComponentesServicio(
        IComponenteUIRepositorio repositorio)
    {
        _repositorio = repositorio;
    }

    /// <summary>
    /// Obtiene componentes de UI por sus IDs, incluyendo todos sus ancestros (padres, abuelos, etc.) hasta la raíz
    /// </summary>
    /// <param name="ids">Lista de IDs de componentes a obtener</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de componentes encontrados incluyendo la jerarquía completa</returns>
    public async Task<IEnumerable<ComponenteUIDto>> ObtenerComponentesAsync(
        IEnumerable<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        var idsLista = ids.ToList();
        if (idsLista.Count == 0)
        {
            return Enumerable.Empty<ComponenteUIDto>();
        }

        // Diccionario para almacenar todos los componentes obtenidos (evita duplicados)
        var componentesCompletos = new Dictionary<Guid, ComponenteUI>();

        // IDs pendientes de obtener (inicialmente los solicitados)
        var idsPendientes = new HashSet<Guid>(idsLista);

        // Iterar hasta obtener todos los ancestros
        while (idsPendientes.Count > 0)
        {
            // Obtener componentes pendientes
            var componentes = await _repositorio.ObtenerPorIdsAsync(idsPendientes, cancellationToken);
            var componentesLista = componentes.ToList();

            // Agregar componentes obtenidos al diccionario
            foreach (var componente in componentesLista.Where(c => !componentesCompletos.ContainsKey(c.IdComponenteUI)))
            {
                componentesCompletos[componente.IdComponenteUI] = componente;
            }

            // Extraer IDs de padres que aún no hemos obtenido
            var nuevosIdsPadres = componentesLista
                .Where(c => c.IdComponentePadre.HasValue)
                .Select(c => c.IdComponentePadre!.Value)
                .Where(idPadre => !componentesCompletos.ContainsKey(idPadre))
                .ToHashSet();

            // Si no hay nuevos padres, terminamos
            if (nuevosIdsPadres.Count == 0)
            {
                break;
            }

            idsPendientes = nuevosIdsPadres;
        }

        return componentesCompletos.Values.Select(c => new ComponenteUIDto
        {
            Id = c.IdComponenteUI,
            Codigo = c.CodigoComponente,
            Nombre = c.NombreComponente,
            Icono = c.Icono ?? string.Empty,
            Ruta = c.Ruta ?? string.Empty,
            Orden = c.Orden,
            EsVisible = c.EsVisible,
            Activo = c.Activo,
            IdPadre = c.IdComponentePadre
        });
    }

    /// <summary>
    /// Obtiene un componente de UI por su código
    /// </summary>
    /// <param name="codigoComponente">Código del componente a obtener</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Componente UI encontrado, o null si no existe</returns>
    public async Task<ComponenteUIDto?> ObtenerPorCodigoAsync(
        string codigoComponente,
        CancellationToken cancellationToken = default)
    {
        var componente = await _repositorio.ObtenerPorCodigoAsync(codigoComponente, cancellationToken);
        
        if (componente == null)
        {
            return null;
        }

        return new ComponenteUIDto
        {
            Id = componente.IdComponenteUI,
            Codigo = componente.CodigoComponente,
            Nombre = componente.NombreComponente,
            Icono = componente.Icono ?? string.Empty,
            Ruta = componente.Ruta ?? string.Empty,
            Orden = componente.Orden,
            EsVisible = componente.EsVisible,
            Activo = componente.Activo,
            IdPadre = componente.IdComponentePadre
        };
    }
}

