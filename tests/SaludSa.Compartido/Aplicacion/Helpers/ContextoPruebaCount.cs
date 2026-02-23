using Microsoft.EntityFrameworkCore;

namespace SaludSa.Compartido.PruebasUnitarias.Aplicacion.Helpers;

/// <summary>
/// Contexto de base de datos en memoria para pruebas de QueryableCountHelper.
/// </summary>
internal sealed class ContextoPruebaCount : DbContext
{
    public ContextoPruebaCount(DbContextOptions<ContextoPruebaCount> options) : base(options) { }

    public DbSet<EntidadPruebaCount> Entidades => Set<EntidadPruebaCount>();
}

internal sealed class EntidadPruebaCount
{
    public int Id { get; set; }
    public int Clave { get; set; }
}
