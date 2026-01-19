using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Digitalizacion.Core.Dominio.Entidades;

namespace SaludSa.Digitalizacion.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo para LogAuditoriaDigitalizacion
/// </summary>
public class LogAuditoriaDigitalizacionMapeo : IEntityTypeConfiguration<LogAuditoriaDigitalizacion>
{
    public void Configure(EntityTypeBuilder<LogAuditoriaDigitalizacion> builder)
    {
        builder.ToTable("LogsAuditoriaDigitalizacion");

        builder.HasKey(l => l.IdLog);

        builder.Property(l => l.IdLog)
            .ValueGeneratedOnAdd();

        builder.Property(l => l.IdUsuario)
            .IsRequired();

        builder.Property(l => l.FechaHora)
            .IsRequired();

        builder.Property(l => l.Accion)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(l => l.Seccion)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(l => l.Resultado)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(l => l.Mensaje)
            .HasMaxLength(1000)
            .IsRequired(false);

        builder.Property(l => l.DatosAfectados)
            .HasColumnType("nvarchar(max)")
            .IsRequired(false);

        // Índices
        builder.HasIndex(l => new { l.IdUsuario, l.FechaHora });
        builder.HasIndex(l => l.Accion);
        builder.HasIndex(l => l.FechaHora);
    }
}
