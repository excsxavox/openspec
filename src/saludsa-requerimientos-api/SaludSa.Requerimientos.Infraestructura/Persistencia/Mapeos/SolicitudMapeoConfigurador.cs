using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Requerimientos.Core.Dominio.Entidades;

namespace SaludSa.Requerimientos.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo para la entidad Solicitud
/// </summary>
public class SolicitudMapeoConfigurador : IEntityTypeConfiguration<Solicitud>
{
    /// <summary>
    /// Configura el mapeo de la entidad Solicitud a la tabla Solicitudes
    /// </summary>
    /// <param name="builder">Constructor de configuración de la entidad</param>
    public void Configure(EntityTypeBuilder<Solicitud> builder)
    {
        builder.ToTable("Solicitudes", "AtencionCliente");

        // Clave primaria
        builder.HasKey(s => s.IdSolicitudes);

        // Propiedades
        builder.Property(s => s.IdSolicitudes)
            .HasColumnName("IdSolicitudes")
            .IsRequired();

        builder.Property(s => s.IdClientes)
            .HasColumnName("IdClientes")
            .IsRequired();
        // NOTA: IdClientes es referencia lógica (sin FK física) porque está en otro microservicio

        builder.Property(s => s.IdCatTipoSolicitud)
            .HasColumnName("IdCatTipoSolicitud")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(s => s.IdCatTipoSolicitante)
            .HasColumnName("IdCatTipoSolicitante")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(s => s.NombreSolicitante)
            .HasColumnName("NombreSolicitante")
            .HasMaxLength(255);

        builder.Property(s => s.RelacionConTitular)
            .HasColumnName("RelacionConTitular")
            .HasMaxLength(255);

        builder.Property(s => s.Observacion)
            .HasColumnName("Observacion")
            .HasColumnType("NVARCHAR(MAX)");

        builder.Property(s => s.IdCatEstadoSolicitud)
            .HasColumnName("IdCatEstadoSolicitud")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(s => s.IdUsuarioAsignado)
            .HasColumnName("IdUsuarioAsignado");

        builder.Property(s => s.IdVenta)
            .HasColumnName("IdVenta");

        builder.Property(s => s.IdEjecutivoCallCenter)
            .HasColumnName("IdEjecutivoCallCenter");

        builder.Property(s => s.IdEjecutivoCallCenterAffinity)
            .HasColumnName("IdEjecutivoCallCenterAffinity")
            .HasMaxLength(100);

        builder.Property(s => s.IdAffinity)
            .HasColumnName("IdAffinity");

        builder.Property(s => s.FechaResolucion)
            .HasColumnName("FechaResolucion");

        builder.Property(s => s.ObservacionResolucion)
            .HasColumnName("ObservacionResolucion")
            .HasColumnType("NVARCHAR(MAX)");

        // Campos de auditoría
        builder.Property(s => s.Activo)
            .HasColumnName("Activo")
            .IsRequired();

        builder.Property(s => s.FechaCreacion)
            .HasColumnName("FechaCreacion")
            .IsRequired();

        builder.Property(s => s.FechaModificacion)
            .HasColumnName("FechaModificacion")
            .IsRequired();

        builder.Property(s => s.FechaEliminacion)
            .HasColumnName("FechaEliminacion");

        builder.Property(s => s.UsuarioCreacion)
            .HasColumnName("UsuarioCreacion")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(s => s.UsuarioModificacion)
            .HasColumnName("UsuarioModificacion")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(s => s.UsuarioEliminacion)
            .HasColumnName("UsuarioEliminacion")
            .HasMaxLength(100);

        // Relaciones
        builder.HasMany(s => s.TelefonosContacto)
            .WithOne(t => t.Solicitud)
            .HasForeignKey(t => t.IdSolicitudes)
            .OnDelete(DeleteBehavior.Cascade);

        // Índices
        builder.HasIndex(s => s.IdClientes)
            .HasDatabaseName("IX_Solicitudes_IdClientes");

        builder.HasIndex(s => s.IdCatEstadoSolicitud)
            .HasDatabaseName("IX_Solicitudes_IdCatEstadoSolicitud");

        builder.HasIndex(s => s.Activo)
            .HasDatabaseName("IX_Solicitudes_Activo");

        builder.HasIndex(s => s.FechaCreacion)
            .HasDatabaseName("IX_Solicitudes_FechaCreacion");
    }
}
