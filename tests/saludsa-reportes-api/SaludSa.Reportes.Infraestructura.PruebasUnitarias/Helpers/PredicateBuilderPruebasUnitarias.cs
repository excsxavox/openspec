using System.Linq.Expressions;
using Reportes.Infraestructura.Helpers;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="PredicateBuilder"/>.
/// </summary>
public class PredicateBuilderPruebasUnitarias
{
    private sealed class ItemPrueba
    {
        public int Id { get; init; }
    }

    [Fact]
    public void False_DeberiaEvaluarFalsoParaCualquierElemento()
    {
        Expression<Func<ItemPrueba, bool>> predicado = PredicateBuilder.False<ItemPrueba>();
        var compilado = predicado.Compile();

        Assert.False(compilado(new ItemPrueba { Id = 1 }));
    }

    [Fact]
    public void Or_DeberiaCombinarPredicadosConDisyuncion()
    {
        Expression<Func<ItemPrueba, bool>> p1 = x => x.Id == 1;
        Expression<Func<ItemPrueba, bool>> p2 = x => x.Id == 2;
        var combinado = p1.Or(p2).Compile();

        Assert.True(combinado(new ItemPrueba { Id = 1 }));
        Assert.True(combinado(new ItemPrueba { Id = 2 }));
        Assert.False(combinado(new ItemPrueba { Id = 3 }));
    }
}
