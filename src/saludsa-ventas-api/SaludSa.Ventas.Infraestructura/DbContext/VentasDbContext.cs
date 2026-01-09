using Microsoft.EntityFrameworkCore;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Infraestructura.Persistencia;

public class VentasDbContext : DbContext
{
    public VentasDbContext(DbContextOptions<VentasDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(VentasDbContext).Assembly);
    }

    // Entidades del esquema Ventas
    public DbSet<Venta> Ventas { get; set; }
    public DbSet<Documento> Documentos { get; set; }
    public DbSet<MetodoPago> MetodosPago { get; set; }
    public DbSet<Inmueble> Inmuebles { get; set; }

    // Entidades de dominio que no están en el esquema pero pueden ser necesarias
    public DbSet<Beneficiario> Beneficiarios { get; set; }
    public DbSet<Contratante> Contratantes { get; set; }
    public DbSet<ContactoContratante> ContactosContratantes { get; set; }
    public DbSet<Usuario> Usuarios { get; set; }
    public DbSet<Ubicacion> Ubicaciones { get; set; }
    public DbSet<Catalogo> Catalogos { get; set; }
}
