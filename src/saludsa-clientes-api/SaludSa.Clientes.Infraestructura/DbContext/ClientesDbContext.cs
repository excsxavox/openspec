using Microsoft.EntityFrameworkCore;
using SaludSa.Clientes.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Clientes.Infraestructura.DbContext;

public class ClientesDbContext : Microsoft.EntityFrameworkCore.DbContext
{
    public ClientesDbContext(DbContextOptions<ClientesDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ClientesDbContext).Assembly);
    }

    // Entidades del esquema Clientes
    public DbSet<Cliente> Clientes { get; set; }
    public DbSet<Persona> Personas { get; set; }
    public DbSet<Contacto> Contactos { get; set; }
}
