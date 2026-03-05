using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Dominio.ConfiguracionVenta;
using SaludSa.Menu.Core.Dominio.Entidades;

namespace SaludSa.Menu.Infraestructura.Persistencia;

/// <summary>
/// Contexto de base de datos para el microservicio de Menú.
/// Incluye ParametrizacionVentana (core global) para uso por cualquier microservicio.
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

    /// <summary>
    /// Conjunto de componentes de interfaz de usuario.
    /// </summary>
    public DbSet<ComponenteUI> ComponentesUI { get; set; }

    /// <summary>
    /// Conjunto de permisos registrados.
    /// </summary>
    public DbSet<Permiso> Permisos { get; set; }

    /// <summary>
    /// Conjunto de relaciones entre componentes UI y permisos.
    /// </summary>
    public DbSet<ComponenteUiPermiso> ComponenteUiPermisos { get; set; }

    /// <summary>
    /// Parametrizaciones de ventana (URLs de JSON en Blob por componente y compañía). Tabla global en core.
    /// </summary>
    public DbSet<ParametrizacionVentana> ParametrizacionesVentana { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Aplicar todas las configuraciones de mapeo del ensamblado
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MenuContextoDb).Assembly);
    }
}

