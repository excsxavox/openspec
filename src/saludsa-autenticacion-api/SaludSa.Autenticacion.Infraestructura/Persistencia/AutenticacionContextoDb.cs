using Microsoft.EntityFrameworkCore;
using SaludSa.Autenticacion.Nucleo.Autenticacion.Dominio.Entidades;

namespace SaludSa.Autenticacion.Infraestructura.Persistencia;

/// <summary>
/// Contexto de base de datos para el microservicio de Autenticación.
/// </summary>
public class AutenticacionContextoDb : DbContext
{
    public AutenticacionContextoDb(DbContextOptions<AutenticacionContextoDb> options)
        : base(options)
    {
    }

    public DbSet<IntentoIncorrecto> IntentosIncorrectos => Set<IntentoIncorrecto>();
    public DbSet<EventoAuditoria> EventosAuditoria => Set<EventoAuditoria>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Aplicar configuraciones de mapeo
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AutenticacionContextoDb).Assembly);
    }
}
