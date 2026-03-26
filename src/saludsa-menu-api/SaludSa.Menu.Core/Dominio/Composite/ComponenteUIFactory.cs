using SaludSa.Menu.Core.Dominio.Entidades;

namespace SaludSa.Menu.Core.Dominio.Composite;

/// <summary>
/// Factory para construir componentes Composite desde entidades de dominio
/// </summary>
public static class ComponenteUIFactory
{
    /// <summary>
    /// Construye un árbol completo de componentes Composite desde una lista plana de entidades
    /// </summary>
    /// <param name="componentes">Lista plana de componentes de dominio</param>
    /// <returns>Lista de componentes raíz con estructura jerárquica construida</returns>
    public static List<IComponenteUI> ConstruirArbolCompleto(IEnumerable<ComponenteUI> componentes)
    {
        var componentesLista = componentes.ToList();

        // Determinar qué componentes tienen hijos (son compuestos)
        var componentesConHijos = componentesLista
            .Where(c => componentesLista.Any(hijo => hijo.IdComponentePadre == c.IdComponenteUI))
            .Select(c => c.IdComponenteUI)
            .ToHashSet();

        // Crear instancias Composite (determinando si es hoja o compuesto)
        var compositeDict = new Dictionary<Guid, IComponenteUI>();
        
        foreach (var componente in componentesLista)
        {
            // Si tiene hijos, es compuesto (incluso si tiene ruta)
            // Si no tiene hijos, es hoja
            IComponenteUI composite = componentesConHijos.Contains(componente.IdComponenteUI)
                ? CrearCompuesto(componente)
                : CrearHoja(componente);
            
            compositeDict[componente.IdComponenteUI] = composite;
        }

        // Establecer relaciones padre-hijo
        foreach (var componente in componentesLista)
        {
            if (componente.IdComponentePadre.HasValue && 
                compositeDict.TryGetValue(componente.IdComponentePadre.Value, out var padre) &&
                padre is ComponenteCompuesto compuesto)
            {
                compuesto.AgregarHijo(compositeDict[componente.IdComponenteUI]);
            }
        }

        // Retornar solo los componentes raíz (sin padre)
        return componentesLista
            .Where(c => c.IdComponentePadre == null)
            .OrderBy(c => c.Orden)
            .Select(c => compositeDict[c.IdComponenteUI])
            .ToList();
    }

    /// <summary>
    /// Crea un componente hoja (elemento final sin hijos)
    /// </summary>
    /// <param name="componente">Entidad de componente UI</param>
    /// <returns>Instancia de ComponenteHoja</returns>
    private static ComponenteHoja CrearHoja(ComponenteUI componente)
    {
        return new ComponenteHoja(
            id: componente.IdComponenteUI,
            codigo: componente.CodigoComponente,
            nombre: componente.NombreComponente,
            icono: componente.Icono,
            ruta: componente.Ruta,
            orden: componente.Orden,
            esVisible: componente.EsVisible
        );
    }

    /// <summary>
    /// Crea un componente compuesto (contenedor con hijos)
    /// </summary>
    /// <param name="componente">Entidad de componente UI</param>
    /// <returns>Instancia de ComponenteCompuesto</returns>
    private static ComponenteCompuesto CrearCompuesto(ComponenteUI componente)
    {
        return new ComponenteCompuesto(
            id: componente.IdComponenteUI,
            codigo: componente.CodigoComponente,
            nombre: componente.NombreComponente,
            icono: componente.Icono,
            orden: componente.Orden,
            esVisible: componente.EsVisible
        );
    }
}

