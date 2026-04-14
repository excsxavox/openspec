using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SaludSa.Compartido.Dominio.Entidades;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Incentivo.Dominio.Entidades;
using SaludSa.Ventas.Core.Shared.Aplicacion.UnidadTrabajo;
using SaludSa.Ventas.Core.ZonificacionVenta.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext
{
    public class VentasDbContext : Microsoft.EntityFrameworkCore.DbContext, IVentasUnidadTrabajo
    {
        public VentasDbContext(DbContextOptions<VentasDbContext> options)
            : base(options)
        {
        }

        /// <inheritdoc />
        public override int SaveChanges()
        {
            AsegurarFechasAuditoriaClientesNuevos();
            return base.SaveChanges();
        }

        /// <inheritdoc />
        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            AsegurarFechasAuditoriaClientesNuevos();
            return await base.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Garantiza que un cliente nuevo tenga FechaCreacion y FechaModificacion antes de persistir.
        /// </summary>
        private void AsegurarFechasAuditoriaClientesNuevos()
        {
            var ahora = DateTime.UtcNow;
            foreach (var entry in ChangeTracker.Entries<Cliente>()
                .Where(e => e.State == EntityState.Added))
            {
                var cliente = entry.Entity;
                if (cliente.FechaCreacion == default)
                {
                    entry.Property(nameof(EntidadAuditable.FechaCreacion)).CurrentValue = ahora;
                }
                
                if (cliente.FechaModificacion == default)
                {
                    entry.Property(nameof(EntidadAuditable.FechaModificacion)).CurrentValue = ahora;
                }
            }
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
        public DbSet<Inmueble> Inmuebles { get; set; }
        public DbSet<ZonificacionVenta> ZonificacionesVenta { get; set; }
        public DbSet<TempHisCubPrimerCuota> TempHisCubPrimerCuotas { get; set; }

        // Entidades del esquema Clientes
        public DbSet<Cliente> Clientes { get; set; }
        public DbSet<Interviniente> Intervinientes { get; set; }
        public DbSet<Contacto> Contactos { get; set; }
        public DbSet<MetodoPagoCliente> MetodosPagoClientes { get; set; }

        // Implementación de IVentasUnidadTrabajo
        public virtual Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
        {
            return Database.BeginTransactionAsync(cancellationToken);
        }
        public DbSet<ClienteDireccion> ClienteDirecciones { get; set; }

        // Entidades del esquema Incentivo
        public DbSet<Api> Apis { get; set; }
        public DbSet<Incentivo> Incentivos { get; set; }
        public DbSet<Regla> Reglas { get; set; }
        public DbSet<IncentivoApiRegla> IncentivoApiReglas { get; set; }
        public DbSet<ApiReglaEntrada> ApiReglaEntradas { get; set; }
        public DbSet<IncentivoParametros> IncentivoParametros { get; set; }
        public DbSet<IncentivoParametroIncentivo> IncentivoParametroIncentivos { get; set; }
        public DbSet<Presupuesto> Presupuestos { get; set; }
    }
}
