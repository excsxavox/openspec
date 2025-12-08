using Microsoft.EntityFrameworkCore;
using UsuarioEntidad = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Usuario;
using Empresa = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Empresa;

namespace SaludSa.Usuarios.Infraestructura.Persistencia;

/// <summary>
/// Contexto de base de datos para el dominio de Usuarios
/// </summary>
public class UsuarioContextoDb : DbContext
{
    public UsuarioContextoDb(DbContextOptions<UsuarioContextoDb> options) : base(options)
    {
    }

    /// <summary>
    /// Tabla de Usuarios
    /// </summary>
    public DbSet<UsuarioEntidad> Usuarios => Set<UsuarioEntidad>();

    /// <summary>
    /// Tabla de Empresas
    /// </summary>
    public DbSet<Empresa> Empresas => Set<Empresa>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Aplicar configuraciones
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(UsuarioContextoDb).Assembly);
    }
}
