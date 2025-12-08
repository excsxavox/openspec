using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Infraestructura.Persistencia.Mapeos;

/// <summary>
/// Configuración de mapeo para la entidad Empresa
/// </summary>
public class EmpresaMapeoConfigurador : IEntityTypeConfiguration<Empresa>
{
    public void Configure(EntityTypeBuilder<Empresa> builder)
    {
        // Nombre de tabla
        builder.ToTable("Empresas");

        // Clave primaria
        builder.HasKey(e => e.IdEmpresa);

        builder.Property(e => e.IdEmpresa)
            .HasColumnName("IdEmpresa")
            .IsRequired();

        // Propiedades
        builder.Property(e => e.Nombre)
            .HasColumnName("Nombre")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(e => e.Nit)
            .HasColumnName("Nit")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(e => e.EsActiva)
            .HasColumnName("EsActiva")
            .IsRequired();

        builder.Property(e => e.FechaCreacion)
            .HasColumnName("FechaCreacion")
            .IsRequired();

        builder.Property(e => e.FechaModificacion)
            .HasColumnName("FechaModificacion")
            .IsRequired();

        builder.Property(e => e.CorreoContacto)
            .HasColumnName("CorreoContacto")
            .HasMaxLength(200);

        builder.Property(e => e.Telefono)
            .HasColumnName("Telefono")
            .HasMaxLength(50);

        builder.Property(e => e.Direccion)
            .HasColumnName("Direccion")
            .HasMaxLength(500);

        // Índices
        builder.HasIndex(e => e.Nit)
            .IsUnique()
            .HasDatabaseName("IX_Empresas_Nit");

        builder.HasIndex(e => e.EsActiva)
            .HasDatabaseName("IX_Empresas_EsActiva");
    }
}
