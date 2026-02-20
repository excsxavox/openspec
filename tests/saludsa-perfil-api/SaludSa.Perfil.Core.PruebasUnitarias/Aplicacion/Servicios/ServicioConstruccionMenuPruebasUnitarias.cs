using SaludSa.Perfil.Core.Aplicacion.Servicios;
using SaludSa.Perfil.Core.Dominio.Entidades;
using SaludSa.Perfil.Core.Dominio.ValueObjects;

namespace SaludSa.Perfil.Core.PruebasUnitarias.Aplicacion.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioConstruccionMenu"/>.
/// </summary>
public class ServicioConstruccionMenuPruebasUnitarias
{
    [Fact]
    public void ConstruirArbolRecursivo_ConJerarquiaValida_DeberiaConstruirArbolConHijos()
    {
        var servicio = new ServicioConstruccionMenu();
        var idRaiz = Guid.NewGuid();
        var idHijo = Guid.NewGuid();

        var componentes = new List<ComponenteMenuVO>
        {
            new(idRaiz, "RAIZ", "Raiz", null, "/raiz", 1, true, true, null),
            new(idHijo, "HIJO", "Hijo", null, "/hijo", 2, true, true, idRaiz)
        };
        var relaciones = new List<PerfilComponenteUI>
        {
            new(Guid.NewGuid(), idRaiz, true, "tester"),
            new(Guid.NewGuid(), idHijo, true, "tester")
        };

        var resultado = servicio.ConstruirArbolRecursivo(componentes, relaciones);

        Assert.Single(resultado);
        Assert.Single(resultado[0].Children);
        Assert.Equal("HIJO", resultado[0].Children[0].Codigo);
    }

    [Fact]
    public void ConstruirArbolRecursivo_ConComponenteInactivo_DeberiaExcluirComponente()
    {
        var servicio = new ServicioConstruccionMenu();
        var idRaiz = Guid.NewGuid();

        var componentes = new List<ComponenteMenuVO>
        {
            new(idRaiz, "RAIZ", "Raiz", null, "/raiz", 1, true, false, null)
        };

        var relaciones = new List<PerfilComponenteUI>
        {
            new(Guid.NewGuid(), idRaiz, true, "tester")
        };

        var resultado = servicio.ConstruirArbolRecursivo(componentes, relaciones);

        Assert.Empty(resultado);
    }
}
