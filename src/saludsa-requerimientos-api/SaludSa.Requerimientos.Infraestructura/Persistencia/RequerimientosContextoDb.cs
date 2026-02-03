using Microsoft.EntityFrameworkCore;
using SaludSa.Requerimientos.Core.Dominio.Entidades;

namespace SaludSa.Requerimientos.Infraestructura.Persistencia;

/// <summary>
/// Contexto de base de datos para el microservicio de Requerimientos
/// </summary>
public class RequerimientosContextoDb : DbContext
{
    /// <summary>
    /// Constructor del contexto de base de datos
    /// </summary>
    /// <param name="options">Opciones de configuración del DbContext</param>
    public RequerimientosContextoDb(DbContextOptions<RequerimientosContextoDb> options) : base(options)
    {
    }

    public DbSet<Solicitud> Solicitudes { get; set; }
    public DbSet<TelefonoContacto> TelefonosContacto { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Aplicar todas las configuraciones de mapeo del ensamblado
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(RequerimientosContextoDb).Assembly);
    }
}
