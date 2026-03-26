using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Compartido.Infraestructura.Persistencia;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo para la entidad Compania
/// </summary>
public class CompaniaMapeoConfigurador : IEntityTypeConfiguration<Compania>
{
    public void Configure(EntityTypeBuilder<Compania> builder)
    {
        // Nombre de tabla
        builder.ToTable("Companias");

        // Clave primaria
        builder.HasKey(e => e.IdCompania);

        builder.Property(e => e.IdCompania)
            .HasColumnName("IdCompania")
            .IsRequired();

        // Propiedades
        builder.Property(e => e.CodigoCompania)
            .HasColumnName("CodigoCompania")
            .HasMaxLength(50);

        builder.Property(e => e.RazonSocial)
            .HasColumnName("RazonSocial")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(e => e.TipoCompania)
            .HasColumnName("TipoCompania")
            .IsRequired()
            .HasConversion<int>();

        builder.Property(e => e.LogoUrl)
            .HasColumnName("LogoUrl")
            .HasMaxLength(500);

        // Campos de auditoría
        builder.ConfigureAuditoria();

        // Índices
        builder.HasIndex(e => e.Activo)
            .HasDatabaseName("IX_Companias_Activo");
    }
}

