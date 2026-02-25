using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Aplicacion.Helpers;

namespace SaludSa.Compartido.PruebasUnitarias.Aplicacion.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="QueryableCountHelper"/>.
/// </summary>
public class QueryableCountHelperPruebasUnitarias
{
    private static ContextoPruebaCount CrearContexto()
    {
        var options = new DbContextOptionsBuilder<ContextoPruebaCount>()
            .UseInMemoryDatabase(databaseName: "CountHelper_" + Guid.NewGuid().ToString("N"))
            .Options;
        var context = new ContextoPruebaCount(options);
        context.Entidades.AddRange(
            new EntidadPruebaCount { Id = 1, Clave = 10 },
            new EntidadPruebaCount { Id = 2, Clave = 10 },
            new EntidadPruebaCount { Id = 3, Clave = 20 });
        context.SaveChanges();
        return context;
    }

    #region CountOptimizadoAsync - null

    [Fact]
    public async Task CountOptimizadoAsync_ConQueryNull_DeberiaLanzarArgumentNullException()
    {
        IQueryable<int>? query = null;

        var ex = await Assert.ThrowsAsync<ArgumentNullException>(() =>
            query!.CountOptimizadoAsync(CancellationToken.None));

        Assert.Equal("query", ex.ParamName);
    }

    #endregion

    #region CountOptimizadoAsync - éxito

    [Fact]
    public async Task CountOptimizadoAsync_ConQueryValida_DeberiaRetornarTotalRegistros()
    {
        await using var context = CrearContexto();
        var query = context.Entidades.AsNoTracking();

        var total = await query.CountOptimizadoAsync(CancellationToken.None);

        Assert.Equal(3, total);
    }

    [Fact]
    public async Task CountOptimizadoAsync_ConFiltro_DeberiaRetornarCountFiltrado()
    {
        await using var context = CrearContexto();
        var query = context.Entidades.AsNoTracking().Where(e => e.Clave == 10);

        var total = await query.CountOptimizadoAsync(CancellationToken.None);

        Assert.Equal(2, total);
    }

    [Fact]
    public async Task CountOptimizadoAsync_ConQueryVacia_DeberiaRetornarCero()
    {
        var options = new DbContextOptionsBuilder<ContextoPruebaCount>()
            .UseInMemoryDatabase(databaseName: "Empty_" + Guid.NewGuid().ToString("N"))
            .Options;
        await using var context = new ContextoPruebaCount(options);
        var query = context.Entidades.AsNoTracking();

        var total = await query.CountOptimizadoAsync(CancellationToken.None);

        Assert.Equal(0, total);
    }

    #endregion

    #region CountOptimizadoConClaveAsync - null

    [Fact]
    public async Task CountOptimizadoConClaveAsync_ConQueryNull_DeberiaLanzarArgumentNullException()
    {
        await using var context = CrearContexto();
        IQueryable<EntidadPruebaCount>? query = null;
        Expression<Func<EntidadPruebaCount, int>> keySelector = e => e.Id;

        var ex = await Assert.ThrowsAsync<ArgumentNullException>(() =>
            query!.CountOptimizadoConClaveAsync(keySelector, CancellationToken.None));

        Assert.Equal("query", ex.ParamName);
    }

    [Fact]
    public async Task CountOptimizadoConClaveAsync_ConKeySelectorNull_DeberiaLanzarArgumentNullException()
    {
        await using var context = CrearContexto();
        var query = context.Entidades.AsNoTracking();
        Expression<Func<EntidadPruebaCount, int>>? keySelector = null;

        var ex = await Assert.ThrowsAsync<ArgumentNullException>(() =>
            query.CountOptimizadoConClaveAsync(keySelector!, CancellationToken.None));

        Assert.Equal("keySelector", ex.ParamName);
    }

    #endregion

    #region CountOptimizadoConClaveAsync - éxito

    [Fact]
    public async Task CountOptimizadoConClaveAsync_ConQueryValida_DeberiaRetornarTotalRegistros()
    {
        await using var context = CrearContexto();
        var query = context.Entidades.AsNoTracking();

        var total = await query.CountOptimizadoConClaveAsync(e => e.Id, CancellationToken.None);

        Assert.Equal(3, total);
    }

    [Fact]
    public async Task CountOptimizadoConClaveAsync_ConClaveSelector_DeberiaProyectarYContar()
    {
        await using var context = CrearContexto();
        var query = context.Entidades.AsNoTracking();

        var total = await query.CountOptimizadoConClaveAsync(e => e.Clave, CancellationToken.None);

        Assert.Equal(3, total);
    }

    #endregion
}
