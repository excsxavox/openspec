using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Compartido.Infraestructura.Persistencia;
using UsuarioEntidad = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Usuario;
using Lugar = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Lugar;
using UsuarioLugar = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.UsuarioLugar;

namespace SaludSa.Usuarios.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo para la entidad UsuarioLugar
/// </summary>
public class UsuarioLugarMapeoConfigurador : IEntityTypeConfiguration<UsuarioLugar>
{
    public void Configure(EntityTypeBuilder<UsuarioLugar> builder)
    {
        // Nombre de tabla
        builder.ToTable("UsuarioLugares");

        // Clave primaria
        builder.HasKey(e => e.IdUsuarioLugar);

        builder.Property(e => e.IdUsuarioLugar)
            .HasColumnName("IdUsuarioLugar")
            .IsRequired();

        // Propiedades
        builder.Property(e => e.IdUsuario)
            .HasColumnName("IdUsuario")
            .IsRequired();

        builder.Property(e => e.IdLugar)
            .HasColumnName("IdLugar")
            .IsRequired();

        // Campos de auditoría
        builder.ConfigureAuditoria();

        // Índices
        builder.HasIndex(e => new { e.IdUsuario, e.IdLugar })
            .IsUnique()
            .HasDatabaseName("IX_UsuarioLugares_IdUsuario_IdLugar");

        builder.HasIndex(e => e.IdUsuario)
            .HasDatabaseName("IX_UsuarioLugares_IdUsuario");

        builder.HasIndex(e => e.IdLugar)
            .HasDatabaseName("IX_UsuarioLugares_IdLugar");

        builder.HasIndex(e => e.Activo)
            .HasDatabaseName("IX_UsuarioLugares_Activo");

        // Relaciones
        builder.HasOne<UsuarioEntidad>()
            .WithMany()
            .HasForeignKey(e => e.IdUsuario)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Lugar>()
            .WithMany()
            .HasForeignKey(e => e.IdLugar)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

