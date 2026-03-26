using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones;

/// <summary>
/// Configuración de Entity Framework para la entidad ClienteDireccion
/// </summary>
public class ClienteDireccionConfiguration : IEntityTypeConfiguration<ClienteDireccion>
{
    public void Configure(EntityTypeBuilder<ClienteDireccion> builder)
    {
        builder.ToTable("ClienteDireccion", "Clientes");

        builder.HasKey(cd => cd.IdClienteDireccion);

        builder.Property(cd => cd.IdClienteDireccion)
               .ValueGeneratedOnAdd() // Consistente con el snapshot
               .HasColumnType("uniqueidentifier");

        builder.Property(cd => cd.IdClientes)
               .IsRequired()
               .HasColumnType("uniqueidentifier");

        builder.Property(cd => cd.IdCatTipoDireccion)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(cd => cd.CallePrincipal)
               .HasMaxLength(500)
               .IsRequired();

        builder.Property(cd => cd.CalleSecundaria)
               .HasMaxLength(500)
               .IsRequired(false);

        builder.Property(cd => cd.NumeroCasa)
               .HasMaxLength(50)
               .IsRequired();

        builder.Property(cd => cd.Sector)
               .HasMaxLength(200)
               .IsRequired();

        builder.Property(cd => cd.Referencia)
               .HasMaxLength(500)
               .IsRequired(false);

        builder.Property(cd => cd.Parroquia)
               .HasMaxLength(200)
               .IsRequired(false);

        builder.Property(cd => cd.IdAffinity)
               .IsRequired(false);

        builder.Property(cd => cd.Activo)
               .IsRequired()
               .HasDefaultValue(true);

        // Propiedades de auditoría (configuradas explícitamente para consistencia con el snapshot)
        builder.Property(cd => cd.FechaCreacion)
               .IsRequired()
               .HasColumnType("datetime2");

        builder.Property(cd => cd.FechaModificacion)
               .HasColumnType("datetime2");

        builder.Property(cd => cd.FechaEliminacion)
               .HasColumnType("datetime2");

        builder.Property(cd => cd.UsuarioCreacion)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(cd => cd.UsuarioModificacion)
               .HasMaxLength(100);

        builder.Property(cd => cd.UsuarioEliminacion)
               .HasMaxLength(100);

        // Relación con Cliente
        builder.HasOne(cd => cd.Cliente)
               .WithMany(c => c.Direcciones)
               .HasForeignKey(cd => cd.IdClientes)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(cd => cd.IdClientes);

        builder.HasIndex(cd => cd.IdAffinity)
               .HasDatabaseName("IX_ClienteDireccion_IdAffinity")
               .HasFilter("[IdAffinity] IS NOT NULL");
    }
}
