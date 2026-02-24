using Microsoft.EntityFrameworkCore;
using SaludSa.Nexsa.Core.Dominio.Entidades;

namespace SaludSa.Nexsa.Infraestructura.Persistencia;

/// <summary>
/// Contexto de base de datos para el módulo Nexsa (Productos y Transacciones).
/// </summary>
public class NexsaContextoDb : DbContext
{
    /// <summary>
    /// Constructor del contexto de base de datos.
    /// </summary>
    public NexsaContextoDb(DbContextOptions<NexsaContextoDb> options)
        : base(options)
    {
    }

    /// <summary>
    /// Conjunto de productos.
    /// </summary>
    public DbSet<Producto> Productos { get; set; }

    /// <summary>
    /// Conjunto de transacciones.
    /// </summary>
    public DbSet<Transaccion> Transacciones { get; set; }

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(NexsaContextoDb).Assembly);
    }
}
