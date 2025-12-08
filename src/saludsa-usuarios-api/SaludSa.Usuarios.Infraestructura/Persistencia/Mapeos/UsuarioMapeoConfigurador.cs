using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UsuarioEntidad = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Usuario;

namespace SaludSa.Usuarios.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo para la entidad Usuario
/// </summary>
public class UsuarioMapeoConfigurador : IEntityTypeConfiguration<UsuarioEntidad>
{
    public void Configure(EntityTypeBuilder<UsuarioEntidad> builder)
    {
        // Nombre de tabla
        builder.ToTable("Usuarios");

        // Clave primaria
        builder.HasKey(u => u.IdUsuario);

        builder.Property(u => u.IdUsuario)
            .HasColumnName("IdUsuario")
            .IsRequired();

        // Propiedades
        builder.Property(u => u.Correo)
            .HasColumnName("Correo")
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(u => u.HashCorreo)
            .HasColumnName("HashCorreo")
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(u => u.Nombre)
            .HasColumnName("Nombre")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(u => u.Apellido)
            .HasColumnName("Apellido")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(u => u.Tipo)
            .HasColumnName("Tipo")
            .IsRequired()
            .HasConversion<int>();

        builder.Property(u => u.IdEmpresa)
            .HasColumnName("IdEmpresa")
            .IsRequired();

        builder.Property(u => u.EsActivo)
            .HasColumnName("EsActivo")
            .IsRequired();

        builder.Property(u => u.FechaCreacion)
            .HasColumnName("FechaCreacion")
            .IsRequired();

        builder.Property(u => u.FechaModificacion)
            .HasColumnName("FechaModificacion")
            .IsRequired();

        // Propiedades calculadas (ignorar)
        builder.Ignore(u => u.NombreCompleto);

        // Índices
        builder.HasIndex(u => u.HashCorreo)
            .IsUnique()
            .HasDatabaseName("IX_Usuarios_HashCorreo");

        builder.HasIndex(u => u.IdEmpresa)
            .HasDatabaseName("IX_Usuarios_IdEmpresa");

        builder.HasIndex(u => u.EsActivo)
            .HasDatabaseName("IX_Usuarios_EsActivo");
    }
}
