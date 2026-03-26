using SaludSa.Menu.Core.Dominio.Composite;
using SaludSa.Menu.Core.Dominio.Entidades;

namespace SaludSa.Menu.Core.PruebasUnitarias.Dominio;

/// <summary>
/// Pruebas unitarias para componentes composite y entidades de dominio.
/// </summary>
public class CompositeYEntidadesPruebasUnitarias
{
    [Fact]
    public void ComponenteHoja_ObtenerHijos_DeberiaRetornarVacio()
    {
        var hoja = new ComponenteHoja(Guid.NewGuid(), "MENU_HOJA", "Hoja", "icon", "/ruta", 2, true);

        var hijos = hoja.ObtenerHijos().ToList();

        Assert.Empty(hijos);
        Assert.True(hoja.EsHoja);
    }

    [Fact]
    public void ComponenteHoja_ToMenuItemDto_DeberiaRetornarSinHijos()
    {
        var hoja = new ComponenteHoja(Guid.NewGuid(), "MENU_HOJA", "Hoja", "icon", "/ruta", 2, true);

        var dto = hoja.ToMenuItemDto();

        Assert.Equal("MENU_HOJA", dto.Codigo);
        Assert.Equal("Hoja", dto.Label);
        Assert.Empty(dto.Children);
    }

    [Fact]
    public void ComponenteCompuesto_AgregarHijoNull_DeberiaLanzarArgumentNullException()
    {
        var compuesto = new ComponenteCompuesto(Guid.NewGuid(), "MENU_COMP", "Compuesto", "icon", 1, true);

        Assert.Throws<ArgumentNullException>(() => compuesto.AgregarHijo(null!));
    }

    [Fact]
    public void ComponenteCompuesto_ObtenerHijos_DeberiaRetornarOrdenadoPorOrden()
    {
        var compuesto = new ComponenteCompuesto(Guid.NewGuid(), "MENU_COMP", "Compuesto", "icon", 1, true);
        var hijoB = new ComponenteHoja(Guid.NewGuid(), "B", "B", null, "/b", 20, true);
        var hijoA = new ComponenteHoja(Guid.NewGuid(), "A", "A", null, "/a", 10, true);

        compuesto.AgregarHijos(new IComponenteUI[] { hijoB, hijoA });

        var hijos = compuesto.ObtenerHijos().ToList();

        Assert.Equal(2, hijos.Count);
        Assert.Equal("A", hijos[0].Codigo);
        Assert.Equal("B", hijos[1].Codigo);
    }

    [Fact]
    public void ComponenteCompuesto_ObtenerTodosComponentes_DeberiaRetornarArbolCompleto()
    {
        var raiz = new ComponenteCompuesto(Guid.NewGuid(), "RAIZ", "Raiz", null, 1, true);
        var hijo = new ComponenteCompuesto(Guid.NewGuid(), "HIJO", "Hijo", null, 2, true);
        var hoja = new ComponenteHoja(Guid.NewGuid(), "HOJA", "Hoja", null, "/hoja", 3, true);
        hijo.AgregarHijo(hoja);
        raiz.AgregarHijo(hijo);

        var todos = raiz.ObtenerTodosComponentes().ToList();

        Assert.Equal(3, todos.Count);
        Assert.Contains(todos, c => c.Codigo == "RAIZ");
        Assert.Contains(todos, c => c.Codigo == "HIJO");
        Assert.Contains(todos, c => c.Codigo == "HOJA");
    }

    [Fact]
    public void ComponenteUIFactory_ConstruirArbolCompleto_DeberiaConstruirJerarquiaYRaicesOrdenadas()
    {
        var raizB = CrearComponente("RAIZ_B", "Raiz B", null, 2);
        var raizA = CrearComponente("RAIZ_A", "Raiz A", null, 1);
        var hijoA1 = CrearComponente("HIJO_A1", "Hijo A1", raizA.IdComponenteUI, 1);
        var hojaA11 = CrearComponente("HOJA_A11", "Hoja A11", hijoA1.IdComponenteUI, 1);

        var arbol = ComponenteUIFactory.ConstruirArbolCompleto(new[] { hojaA11, raizB, hijoA1, raizA });

        Assert.Equal(2, arbol.Count);
        Assert.Equal("RAIZ_A", arbol[0].Codigo);
        Assert.Equal("RAIZ_B", arbol[1].Codigo);
        Assert.False(arbol[0].EsHoja);

        var hijosRaizA = arbol[0].ObtenerHijos().ToList();
        Assert.Single(hijosRaizA);
        Assert.Equal("HIJO_A1", hijosRaizA[0].Codigo);
    }

    [Fact]
    public void ComponenteUI_ConstructorConDatosNull_DeberiaLanzarArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new ComponenteUI(null!));
    }

    [Fact]
    public void ComponenteUI_Operaciones_DeberianActualizarEstadoYAuditoria()
    {
        var entidad = CrearComponente("MENU", "Menu", null, 1);

        entidad.Actualizar("Menu Nuevo", "/nueva-ruta", "new-icon", 99, false, null, "auditor");
        entidad.CambiarVisibilidad(true, "auditor");
        entidad.Eliminar("auditor");
        entidad.Reactivar("auditor");

        Assert.Equal("Menu Nuevo", entidad.NombreComponente);
        Assert.Equal("/nueva-ruta", entidad.Ruta);
        Assert.Equal("new-icon", entidad.Icono);
        Assert.Equal(99, entidad.Orden);
        Assert.True(entidad.EsVisible);
        Assert.True(entidad.Activo);
    }

    [Fact]
    public void FabricaComponenteUI_CrearConDatosNull_DeberiaLanzarArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => FabricaComponenteUI.Crear(null!));
    }

    [Fact]
    public void FabricaComponenteUI_Crear_DeberiaRetornarEntidad()
    {
        var datos = new DatosComponenteUI("MENU", "Menu", "/menu", "icon", 1, true, null, "tester");

        var entidad = FabricaComponenteUI.Crear(datos);

        Assert.Equal("MENU", entidad.CodigoComponente);
        Assert.Equal("Menu", entidad.NombreComponente);
    }

    [Fact]
    public void Permiso_Operaciones_DeberianActualizarEstado()
    {
        var permiso = new Permiso(
            "RECURSO",
            "Recurso",
            "ACCION",
            "Accion",
            "/api/recurso",
            "descripcion",
            false,
            "tester");

        permiso.Actualizar("Recurso Nuevo", "Accion Nueva", "/api/nueva", "nueva descripcion", true, "auditor");
        permiso.Eliminar("auditor");
        permiso.Reactivar("auditor");

        Assert.Equal("Recurso Nuevo", permiso.NombreRecurso);
        Assert.Equal("Accion Nueva", permiso.NombreAccion);
        Assert.Equal("/api/nueva", permiso.API);
        Assert.Equal("nueva descripcion", permiso.DescripcionPermiso);
        Assert.True(permiso.SoloRequiereAutenticacion);
        Assert.True(permiso.Activo);
    }

    [Fact]
    public void ComponenteUiPermiso_Operaciones_DeberianActualizarEstado()
    {
        var componente = CrearComponente("MENU", "Menu", null, 1);
        var permiso = new Permiso("RECURSO", "Recurso", "ACCION", "Accion", null, null, false, "tester");
        var relacion = new ComponenteUiPermiso(componente.IdComponenteUI, permiso.IdPermiso, false, "tester");

        relacion.CambiarPermiso(true, "auditor");
        relacion.Eliminar("auditor");
        relacion.Reactivar("auditor");

        Assert.True(relacion.Permitido);
        Assert.True(relacion.Activo);
    }

    private static ComponenteUI CrearComponente(string codigo, string nombre, Guid? idPadre, int orden)
    {
        return new ComponenteUI(new DatosComponenteUI(
            CodigoComponente: codigo,
            NombreComponente: nombre,
            Ruta: $"/{codigo.ToLowerInvariant()}",
            Icono: "icon",
            Orden: orden,
            EsVisible: true,
            IdComponentePadre: idPadre,
            UsuarioAuditoria: "tester"));
    }
}
