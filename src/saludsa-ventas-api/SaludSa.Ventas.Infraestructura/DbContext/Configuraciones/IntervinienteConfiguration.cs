using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Infraestructura.DbContext.Configuraciones;

public class IntervinienteConfiguration : IEntityTypeConfiguration<Interviniente>
{
    public void Configure(EntityTypeBuilder<Interviniente> builder)
    {
        builder.ToTable("Intervinientes", "Clientes");

        builder.HasKey(p => p.IdIntervinientes);

        builder.Property(p => p.IdCompania)
               .IsRequired();

        builder.Property(p => p.IdCatTipoIdentificacion)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(p => p.NumeroIdentificacion)
               .HasMaxLength(50)
               .IsRequired(false);  // Nullable para permitir empresas sin número de identificación personal

        builder.Property(p => p.Nombres)
               .HasMaxLength(200)
               .IsRequired(false);  // Nullable para permitir empresas sin nombres personales

        builder.Property(p => p.Apellidos)
               .HasMaxLength(200)
               .IsRequired(false);  // Nullable para permitir empresas sin apellidos personales

        builder.Property(p => p.RazonSocial)
               .HasMaxLength(500);

        builder.Property(p => p.NombreComercial)
               .HasMaxLength(500);

        builder.Property(p => p.GiroNegocio)
               .HasMaxLength(500);

        builder.Property(p => p.IdCatProvincia)
               .HasMaxLength(100)
               .IsRequired(false);  // Nullable

        builder.Property(p => p.IdCatCiudad)
               .HasMaxLength(100)
               .IsRequired(false);  // Nullable

        builder.Property(p => p.Direccion)
               .HasMaxLength(500)
               .IsRequired();

        builder.Property(p => p.Telefono)
               .HasMaxLength(20)
               .IsRequired(false);  // Opcional

        builder.Property(p => p.Celular)
               .HasMaxLength(20);

        builder.Property(p => p.CorreoElectronico)
               .HasMaxLength(200)
               .IsRequired(false);  // Opcional

        builder.Property(p => p.IdAffinity)
               .HasMaxLength(100)
               .IsRequired(false);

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
        // Nota: Como NumeroIdentificacion es nullable, el índice permitirá múltiples NULLs
        // (comportamiento estándar de SQL Server para índices únicos con campos nullable)
        builder.HasIndex(p => new { p.IdCompania, p.NumeroIdentificacion })
               .IsUnique()
               .HasDatabaseName("IX_Intervinientes_IdCompania_NumeroIdentificacion");

        // Relación con Cliente (1:0..1)
        builder.HasOne(p => p.Cliente)
               .WithOne(c => c.Interviniente)
               .HasForeignKey<Cliente>(c => c.IdIntervinientes)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
