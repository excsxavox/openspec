using Microsoft.EntityFrameworkCore;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.ZonificacionVenta.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext
{
    public class VentasDbContext : Microsoft.EntityFrameworkCore.DbContext
    {
        public VentasDbContext(DbContextOptions<VentasDbContext> options)
            : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Aplicar todas las configuraciones desde el assembly
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(VentasDbContext).Assembly);
            
            // Ignorar entidades que no forman parte de los esquemas Clientes y Ventas
            modelBuilder.Ignore<Beneficiario>();
            modelBuilder.Ignore<Contratante>();
            modelBuilder.Ignore<ContactoContratante>();
            modelBuilder.Ignore<Usuario>();
            modelBuilder.Ignore<Ubicacion>();
            modelBuilder.Ignore<Catalogo>();
            // Ignorar MetodoPago del esquema Ventas - tabla fue eliminada, ahora se usa Clientes.MetodosPago
            modelBuilder.Ignore<MetodoPago>();
        }

        // Entidades del esquema Ventas
        public DbSet<Venta> Ventas { get; set; }
        public DbSet<Documento> Documentos { get; set; }
        // DbSet<MetodoPago> MetodosPago comentado temporalmente - tabla Ventas.MetodosPago fue eliminada
        // Ahora se maneja a través de Clientes.MetodosPago
        // public DbSet<MetodoPago> MetodosPago { get; set; }
        public DbSet<Inmueble> Inmuebles { get; set; }
        public DbSet<ZonificacionVenta> ZonificacionesVenta { get; set; }

        // Entidades del esquema Clientes
        public DbSet<Cliente> Clientes { get; set; }
        public DbSet<Interviniente> Intervinientes { get; set; }
        public DbSet<Contacto> Contactos { get; set; }
        public DbSet<MetodoPagoCliente> MetodosPagoClientes { get; set; }
    }
}
