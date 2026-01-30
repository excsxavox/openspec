using Microsoft.EntityFrameworkCore;
using SaludSa.Perfil.Core.Dominio.Entidades;

namespace SaludSa.Perfil.Infraestructura.Persistencia;

/// <summary>
/// Contexto de base de datos para el microservicio de Perfil
/// </summary>
public class PerfilContextoDb : DbContext
{
    /// <summary>
    /// Constructor del contexto de base de datos
    /// </summary>
    /// <param name="options">Opciones de configuración del DbContext</param>
    public PerfilContextoDb(DbContextOptions<PerfilContextoDb> options) : base(options)
    {
    }

    public DbSet<Core.Dominio.Entidades.Perfil> Perfiles { get; set; }
    // Permiso ahora está en el microservicio de Menu
    public DbSet<PerfilComponenteUI> PerfilComponentesUI { get; set; }
    public DbSet<PerfilPermiso> PerfilPermisos { get; set; }
    public DbSet<PerfilUsuario> UsuarioPerfiles { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Aplicar todas las configuraciones de mapeo del ensamblado
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PerfilContextoDb).Assembly);
    }
}

