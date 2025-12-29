using Microsoft.EntityFrameworkCore;
using UsuarioEntidad = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Usuario;
using Compania = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Compania;
using JerarquiaRol = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.JerarquiaRol;
using CompaniaRol = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.CompaniaRol;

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
    /// Tabla de Companias
    /// </summary>
    public DbSet<Compania> Companias => Set<Compania>();

    /// <summary>
    /// Tabla de JerarquiaRoles
    /// </summary>
    public DbSet<JerarquiaRol> JerarquiaRoles => Set<JerarquiaRol>();

    /// <summary>
    /// Tabla de CompaniaRoles
    /// </summary>
    public DbSet<CompaniaRol> CompaniaRoles => Set<CompaniaRol>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Aplicar configuraciones
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(UsuarioContextoDb).Assembly);
    }
}
