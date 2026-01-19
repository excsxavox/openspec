using Microsoft.EntityFrameworkCore;
using SaludSa.Digitalizacion.Core.Dominio.Entidades;

namespace SaludSa.Digitalizacion.Infraestructura.Persistencia;

/// <summary>
/// Contexto de base de datos para el microservicio de Digitalización
/// </summary>
public class DigitalizacionContextoDb : DbContext
{
    public DigitalizacionContextoDb(DbContextOptions<DigitalizacionContextoDb> options) : base(options)
    {
    }

    public DbSet<RegistroDigitalizacion> RegistrosDigitalizacion { get; set; }
    public DbSet<DocumentoDigitalizacion> DocumentosDigitalizacion { get; set; }
    public DbSet<LogAuditoriaDigitalizacion> LogsAuditoria { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Aplicar todas las configuraciones de mapeo del ensamblado
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DigitalizacionContextoDb).Assembly);
    }
}
