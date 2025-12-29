using Microsoft.EntityFrameworkCore;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;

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
    
    // ===== NUEVOS DbSets para Sesiones y Auditoría =====
    public DbSet<Sesion> Sesiones => Set<Sesion>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<UsuarioHistorialAcceso> HistorialAccesos => Set<UsuarioHistorialAcceso>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Aplicar configuraciones de mapeo
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AutenticacionContextoDb).Assembly);
    }
}
