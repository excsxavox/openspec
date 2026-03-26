using Microsoft.EntityFrameworkCore;
using UsuarioEntidad = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Usuario;
using Compania = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Compania;
using CompaniaNegocio = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.CompaniaNegocio;
using JerarquiaZona = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.JerarquiaZona;
using UsuarioZona = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.UsuarioZona;
using Lugar = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Lugar;
using UsuarioLugar = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.UsuarioLugar;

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
    /// Tabla de CompaniaNegocios
    /// </summary>
    public DbSet<CompaniaNegocio> CompaniaNegocios => Set<CompaniaNegocio>();

    /// <summary>
    /// Tabla de JerarquiaZonas
    /// </summary>
    public DbSet<JerarquiaZona> JerarquiaZonas => Set<JerarquiaZona>();

    /// <summary>
    /// Tabla de UsuarioZonas
    /// </summary>
    public DbSet<UsuarioZona> UsuarioZonas => Set<UsuarioZona>();

    /// <summary>
    /// Tabla de Lugares
    /// </summary>
    public DbSet<Lugar> Lugares => Set<Lugar>();

    /// <summary>
    /// Tabla de UsuarioLugares
    /// </summary>
    public DbSet<UsuarioLugar> UsuarioLugares => Set<UsuarioLugar>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Aplicar configuraciones
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(UsuarioContextoDb).Assembly);
    }
}
