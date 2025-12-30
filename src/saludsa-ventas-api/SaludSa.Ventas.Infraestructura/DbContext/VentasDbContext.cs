using Microsoft.EntityFrameworkCore;
using SaludSa.Ventas.Core.Certificado.Entidades;
using System;
using System.Collections.Generic;
using System.Text;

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


    public DbSet<Ubicacion> Ubicaciones { get; set; }
    public DbSet<Contratante> Contratantes { get; set; }
    public DbSet<Usuario> Usuarios { get; set; }
    public DbSet<Venta> Ventas { get; set; }
    public DbSet<PlanVenta> PlanesVenta { get; set; }
    public DbSet<MetodoPago> MetodosPago { get; set; }
    public DbSet<Beneficiario> Beneficiarios { get; set; }
    public DbSet<Catalogo> Catalogos { get; set; }
    public DbSet<Certificacion> Certificaciones { get; set; }
    public DbSet<ContactoContratante> ContactosContratantes { get; set; }
    public DbSet<DatosInmueble> DatosInmuebles { get; set; }
    public DbSet<Digitalizacion> Digitalizaciones { get; set; }
    public DbSet<TarjetaCredito> TarjetasCreditos { get; set; }
    public DbSet<TipoEstructura> TipoEstructuras { get; set; }
    public DbSet<TransferenciaBancaria> TransferenciaBancarias { get; set; }
    public DbSet<ValidacionesInmueble> ValidacionesInmuebles { get; set; }
}

