using Microsoft.EntityFrameworkCore;
using SaludSa.Ventas.Core.Certificado.Entidades;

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
        }

        // Esquema: Ventas
        public DbSet<VentaCliente> VentaClientes { get; set; }
        public DbSet<Venta> Ventas { get; set; }
        public DbSet<PlanVenta> PlanesVenta { get; set; }
        public DbSet<Certificacion> Certificaciones { get; set; }
        public DbSet<Digitalizacion> Digitalizaciones { get; set; }

        // Esquema: Pagos
        public DbSet<MetodoPago> MetodosPago { get; set; }
        public DbSet<PagoVenta> PagoVentas { get; set; }
        public DbSet<DatosFacturacion> DatosFacturaciones { get; set; }
        public DbSet<TarjetaCredito> TarjetasCreditos { get; set; }
        public DbSet<TransferenciaBancaria> TransferenciasBancarias { get; set; }

        // Esquema: Inmuebles
        public DbSet<DatosInmueble> DatosInmuebles { get; set; }
        public DbSet<TipoEstructura> TipoEstructuras { get; set; }
        public DbSet<ValidacionesInmueble> ValidacionesInmuebles { get; set; }
    }
}