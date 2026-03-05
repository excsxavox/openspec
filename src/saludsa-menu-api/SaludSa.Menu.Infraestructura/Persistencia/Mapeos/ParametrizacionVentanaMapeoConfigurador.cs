using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SaludSa.Compartido.Infraestructura.Persistencia;
using SaludSa.Menu.Core.Dominio.ConfiguracionVenta;
using SaludSa.Menu.Core.Dominio.Entidades;

namespace SaludSa.Menu.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo para la entidad ParametrizacionVentana (dominio Menú).
/// Los campos de auditoría se configuran con <see cref="EntityFrameworkExtensions.ConfigureAuditoria{TEntity}"/>.
/// </summary>
public class ParametrizacionVentanaMapeoConfigurador : IEntityTypeConfiguration<ParametrizacionVentana>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ParametrizacionVentana> builder)
    {
        builder.ToTable("ParametrizacionVentana");

        builder.HasKey(p => p.IdParametrizacionVentana);

        builder.Property(p => p.IdParametrizacionVentana)
            .ValueGeneratedOnAdd();

        builder.Property(p => p.IdComponenteUI)
            .IsRequired();

        builder.Property(p => p.IdCompania)
            .IsRequired();

        builder.Property(p => p.UrlJson)
            .IsRequired()
            .HasMaxLength(2000);

        builder.Property(p => p.Tipo)
            .IsRequired()
            .HasConversion(new EnumToStringConverter<TipoParametrizacionVentana>())
            .HasMaxLength(50);

        builder.Property(p => p.CodigoConfiguracion)
            .IsRequired()
            .HasMaxLength(200);

        builder.ConfigureAuditoria();

        builder.HasIndex(p => new { p.IdComponenteUI, p.IdCompania, p.CodigoConfiguracion })
            .IsUnique()
            .HasDatabaseName("IX_ParametrizacionVentana_Componente_Compania_Codigo");

        builder.HasIndex(p => p.IdCompania)
            .HasDatabaseName("IX_ParametrizacionVentana_IdCompania");

        // Relación uno a varios con ComponentesUI (un componente puede tener varias parametrizaciones)
        builder.HasOne<ComponenteUI>()
            .WithMany()
            .HasForeignKey(p => p.IdComponenteUI)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
