using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SaludSa.Compartido.Dominio.ConfiguracionVenta;
using SaludSa.Menu.Core.Dominio.Entidades;

namespace SaludSa.Menu.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo para la entidad ParametrizacionVentana (core global).
/// La tabla se gestiona en Menu para uso por cualquier microservicio.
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

        builder.Property(p => p.Activo)
            .IsRequired();

        builder.Property(p => p.FechaCreacion)
            .IsRequired();

        builder.Property(p => p.FechaModificacion)
            .IsRequired();

        builder.Property(p => p.FechaEliminacion);

        builder.Property(p => p.UsuarioCreacion)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(p => p.UsuarioModificacion)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(p => p.UsuarioEliminacion)
            .HasMaxLength(100);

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
