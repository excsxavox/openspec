using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Requerimientos.Core.Dominio.Entidades;

namespace SaludSa.Requerimientos.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo para la entidad TelefonoContacto
/// </summary>
public class TelefonoContactoMapeoConfigurador : IEntityTypeConfiguration<TelefonoContacto>
{
    /// <summary>
    /// Configura el mapeo de la entidad TelefonoContacto a la tabla TelefonosContacto
    /// </summary>
    /// <param name="builder">Constructor de configuración de la entidad</param>
    public void Configure(EntityTypeBuilder<TelefonoContacto> builder)
    {
        builder.ToTable("TelefonosContacto", "AtencionCliente");

        // Clave primaria
        builder.HasKey(t => t.IdTelefonosContacto);

        // Propiedades
        builder.Property(t => t.IdTelefonosContacto)
            .HasColumnName("IdTelefonosContacto")
            .IsRequired();

        builder.Property(t => t.IdSolicitudes)
            .HasColumnName("IdSolicitudes")
            .IsRequired();

        builder.Property(t => t.IdCatTipoContacto)
            .HasColumnName("IdCatTipoContacto")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(t => t.IdCatCodigoPais)
            .HasColumnName("IdCatCodigoPais")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(t => t.NumeroTelefono)
            .HasColumnName("NumeroTelefono")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(t => t.EsPrincipal)
            .HasColumnName("EsPrincipal")
            .IsRequired();

        // Campos de auditoría
        builder.Property(t => t.Activo)
            .HasColumnName("Activo")
            .IsRequired();

        builder.Property(t => t.FechaCreacion)
            .HasColumnName("FechaCreacion")
            .IsRequired();

        builder.Property(t => t.FechaModificacion)
            .HasColumnName("FechaModificacion")
            .IsRequired();

        builder.Property(t => t.FechaEliminacion)
            .HasColumnName("FechaEliminacion");

        builder.Property(t => t.UsuarioCreacion)
            .HasColumnName("UsuarioCreacion")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(t => t.UsuarioModificacion)
            .HasColumnName("UsuarioModificacion")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(t => t.UsuarioEliminacion)
            .HasColumnName("UsuarioEliminacion")
            .HasMaxLength(100);

        // Relación con Solicitud (ya configurada en SolicitudMapeoConfigurador)
        // Solo definimos la navegación inversa aquí si es necesario

        // Índices
        builder.HasIndex(t => t.IdSolicitudes)
            .HasDatabaseName("IX_TelefonosContacto_IdSolicitudes");

        builder.HasIndex(t => t.Activo)
            .HasDatabaseName("IX_TelefonosContacto_Activo");

        builder.HasIndex(t => t.EsPrincipal)
            .HasDatabaseName("IX_TelefonosContacto_EsPrincipal");
    }
}
