using Microsoft.EntityFrameworkCore;
using SaludSa.Menu.Core.Dominio.Entidades;

namespace SaludSa.Menu.Infraestructura.Persistencia;

/// <summary>
/// Contexto de base de datos para el microservicio de Menú
/// </summary>
public class MenuContextoDb : DbContext
{
    /// <summary>
    /// Constructor del contexto de base de datos
    /// </summary>
    /// <param name="options">Opciones de configuración del DbContext</param>
    public MenuContextoDb(DbContextOptions<MenuContextoDb> options) : base(options)
    {
    }

    public DbSet<ComponenteUI> ComponentesUI { get; set; }
    public DbSet<Permiso> Permisos { get; set; }
    public DbSet<ComponenteUiPermiso> ComponenteUiPermisos { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Aplicar todas las configuraciones de mapeo del ensamblado
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MenuContextoDb).Assembly);
    }
}

