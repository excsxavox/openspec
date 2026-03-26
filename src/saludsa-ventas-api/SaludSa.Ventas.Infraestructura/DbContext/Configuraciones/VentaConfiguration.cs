using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones;

/// <summary>
/// Configuración de Entity Framework para la entidad Venta
/// </summary>
public class VentaConfiguration : IEntityTypeConfiguration<Venta>
{
    public void Configure(EntityTypeBuilder<Venta> builder)
    {
        builder.ToTable("Ventas", "Ventas");

        builder.HasKey(v => v.IdVentas);

        builder.Property(v => v.IdVentas)
               .ValueGeneratedNever(); // Los GUIDs se generan en la aplicación, no en la BD

        builder.Property(v => v.IdVentasPadre)
               .IsRequired(false);

        builder.Property(v => v.IdCompania)
               .IsRequired();

        builder.Property(v => v.IdClienteTipoContratante)
               .IsRequired();

        builder.Property(v => v.IdClienteTipoTitular)
               .IsRequired();

        builder.Property(v => v.IdIntervinienteTipoFacturacion)
               .HasColumnName("IdIntervinienteTipoFacturacion")
               .IsRequired();

        builder.Property(v => v.IdIntervinienteEmpresa)
               .HasColumnName("IdIntervinienteEmpresa")
               .IsRequired(false);

        builder.Property(v => v.IdGrupoProducto)
               .IsRequired();

        builder.Property(v => v.IdProducto)
               .IsRequired();

        builder.Property(v => v.IdPlan)
               .IsRequired();

        builder.Property(v => v.IdCatPeriodicidadPago)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(v => v.Monto)
               .HasPrecision(18, 2)
               .IsRequired();

        builder.Property(v => v.IdMetodosPago)
               .HasColumnName("IdMetodosPago")
               .HasMaxLength(1000) // Suficiente para un array JSON de GUIDs
               .IsRequired(false)
               .HasMaxLength(1000); // JSON array de IDs puede ser largo

        builder.Property(v => v.IdCatEtapa)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(v => v.IdCatEstado)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(v => v.IdCatTipoVenta)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(v => v.Activo)
               .IsRequired()
               .HasDefaultValue(true);

        builder.Property(v => v.IdVendedor)
               .IsRequired();

        builder.Property(v => v.IdJerarquiaZona)
               .IsRequired();

        builder.Property(v => v.IdLugar)
               .IsRequired();

        builder.Property(v => v.FechaVenta)
               .HasColumnType("datetime2")
               .IsRequired(false);

        builder.Property(v => v.CoberturaHasta)
               .HasColumnType("datetime2")
               .IsRequired(false);

        builder.Property(v => v.CoberturaMesGracia)
               .IsRequired(false);

        builder.Property(v => v.IdCatPeriodo)
               .HasMaxLength(100)
               .IsRequired(false);

        builder.Property(v => v.AceptacionManejoInformacion)
               .HasMaxLength(100)
               .IsRequired(false);

        builder.Property(v => v.IdContratoAffinity)
               .IsRequired(false);

        builder.Property(v => v.EstadoAffinity)
               .HasMaxLength(100)
               .IsRequired(false);

        builder.Property(v => v.NumeroPoliza)
               .HasMaxLength(100)
               .IsRequired(false);

        builder.Property(v => v.FechaCancelacion)
               .HasColumnType("datetime2")
               .IsRequired(false);

        // Configurar auditoría usando el método de extensión
        builder.ConfigureAuditoria();

        // Índices para optimizar consultas frecuentes
        // Índice compuesto para filtros comunes: Activo + IdCompania + IdClienteTipoContratante
        // SQL Server puede usar este índice para consultas con WHERE Activo = 1 AND IdCompania = X AND IdClienteTipoContratante IN (...)
        builder.HasIndex(v => new { v.Activo, v.IdCompania, v.IdClienteTipoContratante })
               .HasDatabaseName("IX_Ventas_Activo_IdCompania_IdClienteTipoContratante");

        // Índice compuesto para filtros comunes: Activo + IdCompania + IdClienteTipoTitular
        // SQL Server puede usar este índice para consultas con WHERE Activo = 1 AND IdCompania = X AND IdClienteTipoTitular IN (...)
        builder.HasIndex(v => new { v.Activo, v.IdCompania, v.IdClienteTipoTitular })
               .HasDatabaseName("IX_Ventas_Activo_IdCompania_IdClienteTipoTitular");

        // Índices individuales para búsquedas por cliente (útil para Contains cuando no hay IdCompania)
        // Nota: Los índices filtrados (WHERE Activo = 1) se crean manualmente en el script SQL
        builder.HasIndex(v => v.IdClienteTipoContratante)
               .HasDatabaseName("IX_Ventas_IdClienteTipoContratante");

        builder.HasIndex(v => v.IdClienteTipoTitular)
               .HasDatabaseName("IX_Ventas_IdClienteTipoTitular");

        // Índice compuesto para IdCompania + Activo (filtro muy común)
        builder.HasIndex(v => new { v.IdCompania, v.Activo })
               .HasDatabaseName("IX_Ventas_IdCompania_Activo");

        // Índice para búsquedas por IdContratoAffinity (integración con Affinity)
        builder.HasIndex(v => v.IdContratoAffinity)
               .HasDatabaseName("IX_Ventas_IdContratoAffinity");

        // Relaciones
        builder.HasOne(v => v.VentaPadre)
               .WithMany(v => v.VentasHijas)
               .HasForeignKey(v => v.IdVentasPadre)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(v => v.Documentos)
               .WithOne(d => d.Venta)
               .HasForeignKey(d => d.IdVentas)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(v => v.Inmueble)
               .WithOne(i => i.Venta)
               .HasForeignKey<Inmueble>(i => i.IdVentas)
               .OnDelete(DeleteBehavior.Restrict);
    }
}