using Microsoft.EntityFrameworkCore;
using Reportes.Infraestructura.Entidades;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;

namespace Reportes.Infraestructura.Data;

/// <summary>
/// DbContext para consultas a Microsoft Fabric usando Entity Framework Core
/// </summary>
public class ReportesDbContext : DbContext
{
    // Entidades para Reporte de Ventas
    public DbSet<DetalleVenta> DetalleVentas { get; set; }
    public DbSet<MetricaVentaEjecutivo> MetricasVentasEjecutivo { get; set; }

    // Entidades para Reporte de Cancelaciones
    public DbSet<HechoCancelacion> HechosCancelaciones { get; set; }

    // Entidades para Reporte Total
    public DbSet<HechoContrato> HechosContratos { get; set; }
    public DbSet<DimCliente> DimClientes { get; set; }
    public DbSet<DimEjecutivo> DimEjecutivos { get; set; }
    public DbSet<DimAgencia> DimAgencias { get; set; }
    public DbSet<DimProducto> DimProductos { get; set; }
    public DbSet<DimTitular> DimTitulares { get; set; }
    public DbSet<MetricaPago> MetricasPagos { get; set; }
    public DbSet<MetricaServicio> MetricasServicio { get; set; }
    public DbSet<MetricaDevolucion> MetricasDevolucion { get; set; }

    // Entidades para Reporte de Cuotas Cobradas
    public DbSet<CuotaCobrada> CuotasCobradas { get; set; }

    // Entidades para Reporte de Movimiento de Agencias
    public DbSet<MovimientoAgencia> MovimientosAgencias { get; set; }

    private const string ColumnaIdJson = "ID_JSON";
    private const string ColumnaDescripcionJson = "DESCRIPCION_JSON";
    private const string TipoNvarcharMax = "nvarchar(max)";

    public ReportesDbContext(DbContextOptions<ReportesDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configurar la entidad DetalleVenta (Reporte de Ventas)
        modelBuilder.Entity<DetalleVenta>(entity =>
        {
            entity.ToTable("sl_rp_detalle_ventas");
            entity.HasNoKey(); // La tabla no tiene clave primaria definida

            // Configuración del campo JSON dinámico (códigos para filtrado)
            entity.Property(e => e.IdJson)
                .HasColumnName(ColumnaIdJson)
                .HasColumnType(TipoNvarcharMax);

            // Configuración del campo JSON de descripciones (para visualización)
            entity.Property(e => e.DescripcionJson)
                .HasColumnName(ColumnaDescripcionJson)
                .HasColumnType(TipoNvarcharMax);
        });

        // Configurar la entidad HechoCancelacion (Reporte de Cancelaciones)
        modelBuilder.Entity<HechoCancelacion>(entity =>
        {
            entity.ToTable("sl_rp_hechos_cancelaciones");
            entity.HasNoKey(); // La tabla no tiene clave primaria definida

            // Configuración del campo JSON dinámico (códigos para filtrado)
            entity.Property(e => e.IdJson)
                .HasColumnName(ColumnaIdJson)
                .HasColumnType(TipoNvarcharMax);

            // Configuración del campo JSON de descripciones (para visualización)
            entity.Property(e => e.DescripcionJson)
                .HasColumnName(ColumnaDescripcionJson)
                .HasColumnType(TipoNvarcharMax);
        });

        // Configurar entidades para Reporte Total (todas sin clave primaria)
        modelBuilder.Entity<HechoContrato>(entity =>
        {
            entity.ToTable("sl_rp_hechos_contratos");
            entity.HasNoKey();

            // Configuración del campo JSON dinámico (códigos para filtrado)
            entity.Property(e => e.IdJson)
                .HasColumnName(ColumnaIdJson)
                .HasColumnType(TipoNvarcharMax);

            // Configuración del campo JSON de descripciones (para visualización)
            entity.Property(e => e.DescripcionJson)
                .HasColumnName(ColumnaDescripcionJson)
                .HasColumnType(TipoNvarcharMax);
        });

        modelBuilder.Entity<DimCliente>(entity =>
        {
            entity.ToTable("sl_rp_dim_clientes");
            entity.HasNoKey();
        });

        modelBuilder.Entity<DimEjecutivo>(entity =>
        {
            entity.ToTable("sl_rp_dim_ejecutivos");
            entity.HasNoKey();
        });

        modelBuilder.Entity<DimAgencia>(entity =>
        {
            entity.ToTable("sl_rp_dim_agencias");
            entity.HasNoKey();
        });

        modelBuilder.Entity<DimProducto>(entity =>
        {
            entity.ToTable("sl_rp_dim_productos");
            entity.HasNoKey();
        });

        modelBuilder.Entity<DimTitular>(entity =>
        {
            entity.ToTable("sl_rp_dim_titulares");
            entity.HasNoKey();
        });

        modelBuilder.Entity<MetricaPago>(entity =>
        {
            entity.ToTable("sl_rp_metricas_pagos");
            entity.HasNoKey();
        });

        modelBuilder.Entity<MetricaServicio>(entity =>
        {
            entity.ToTable("sl_rp_metricas_servicio");
            entity.HasNoKey();
        });

        modelBuilder.Entity<MetricaDevolucion>(entity =>
        {
            entity.ToTable("sl_rp_metricas_devolucion");
            entity.HasNoKey();
        });

        // Configurar la entidad CuotaCobrada (Reporte de Cuotas Cobradas)
        modelBuilder.Entity<CuotaCobrada>(entity =>
        {
            entity.ToTable("sl_rp_cuotas_cobradas");
            entity.HasNoKey();

            // Configuración del campo JSON dinámico (códigos para filtrado)
            entity.Property(e => e.IdJson)
                .HasColumnName(ColumnaIdJson)
                .HasColumnType(TipoNvarcharMax);

            // Configuración del campo JSON de descripciones (para visualización)
            entity.Property(e => e.DescripcionJson)
                .HasColumnName(ColumnaDescripcionJson)
                .HasColumnType(TipoNvarcharMax);
        });

        // Configurar la entidad MetricaVentaEjecutivo (vista/tabla pre-agregada)
        modelBuilder.Entity<MetricaVentaEjecutivo>(entity =>
        {
            entity.ToTable("sl_rp_metricas_ventas_ejecutivo");
            entity.HasNoKey(); // La tabla/vista no tiene clave primaria definida

            // Configuración del campo JSON dinámico (códigos para filtrado)
            entity.Property(e => e.IdJson)
                .HasColumnName(ColumnaIdJson)
                .HasColumnType(TipoNvarcharMax);

            // Configuración del campo JSON de descripciones (para visualización)
            entity.Property(e => e.DescripcionJson)
                .HasColumnName(ColumnaDescripcionJson)
                .HasColumnType(TipoNvarcharMax);
        });

        // Configurar la entidad MovimientoAgencia (Reporte de Movimiento de Agencias)
        modelBuilder.Entity<MovimientoAgencia>(entity =>
        {
            entity.ToTable("sl_rp_movimiento_agencias");
            entity.HasNoKey(); // La tabla no tiene clave primaria definida

            // Configuración del campo JSON dinámico (códigos para filtrado)
            entity.Property(e => e.IdJson)
                .HasColumnName(ColumnaIdJson)
                .HasColumnType(TipoNvarcharMax);

            // Configuración del campo JSON de descripciones (para visualización)
            entity.Property(e => e.DescripcionJson)
                .HasColumnName(ColumnaDescripcionJson)
                .HasColumnType(TipoNvarcharMax);
        });
    }
}

