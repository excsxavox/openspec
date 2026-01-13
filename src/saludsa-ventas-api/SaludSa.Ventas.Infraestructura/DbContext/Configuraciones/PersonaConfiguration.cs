using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones;

public class PersonaConfiguration : IEntityTypeConfiguration<Persona>
{
    public void Configure(EntityTypeBuilder<Persona> builder)
    {
        builder.ToTable("Personas", "Clientes");

        builder.HasKey(p => p.IdPersonas);

        builder.Property(p => p.IdCompania)
               .IsRequired();

        builder.Property(p => p.IdCatTipoIdentificacion)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(p => p.NumeroIdentificacion)
               .HasMaxLength(50)
               .IsRequired(false);

        builder.Property(p => p.Nombres)
               .HasMaxLength(200)
               .IsRequired();

        builder.Property(p => p.Apellidos)
               .HasMaxLength(200)
               .IsRequired();

        builder.Property(p => p.IdCatProvincia)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(p => p.IdCatCiudad)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(p => p.Direccion)
               .HasMaxLength(500)
               .IsRequired();

        builder.Property(p => p.Telefono)
               .HasMaxLength(20)
               .IsRequired();

        builder.Property(p => p.Celular)
               .HasMaxLength(20);

        builder.Property(p => p.CorreoElectronico)
               .HasMaxLength(200)
               .IsRequired();

        builder.Property(p => p.Activo)
               .IsRequired()
               .HasDefaultValue(true);

        builder.Property(p => p.FechaCreacion)
               .IsRequired();

        builder.Property(p => p.FechaModificacion)
               .IsRequired();

        builder.Property(p => p.FechaEliminacion);

        builder.Property(p => p.UsuarioCreacion)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(p => p.UsuarioModificacion)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(p => p.UsuarioEliminacion)
               .HasMaxLength(100);

        // Índice único compuesto: IdCompania + NumeroIdentificacion
        // No puede existir el mismo número de identificación para la misma compañía
        // Solo aplica cuando NumeroIdentificacion no es null (permite múltiples nulls)
        builder.HasIndex(p => new { p.IdCompania, p.NumeroIdentificacion })
               .IsUnique()
               .HasFilter("[NumeroIdentificacion] IS NOT NULL")
               .HasDatabaseName("IX_Personas_IdCompania_NumeroIdentificacion");

        // Relación con Cliente (1:0..1)
        builder.HasOne(p => p.Cliente)
               .WithOne(c => c.Persona)
               .HasForeignKey<Cliente>(c => c.IdPersonas)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
