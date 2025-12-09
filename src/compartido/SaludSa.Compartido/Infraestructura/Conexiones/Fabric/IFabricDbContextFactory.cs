using Microsoft.EntityFrameworkCore;

namespace SaludSa.Compartido.Infraestructura.Conexiones.Fabric;

/// <summary>
/// Factory para crear DbContext de Entity Framework Core conectado a Microsoft Fabric
/// </summary>
/// <typeparam name="TContext">Tipo del DbContext</typeparam>
public interface IFabricDbContextFactory<TContext> where TContext : DbContext
{
    /// <summary>
    /// Crea un DbContext configurado y conectado a Microsoft Fabric
    /// </summary>
    /// <returns>DbContext listo para usar</returns>
    TContext CreateDbContext();

    /// <summary>
    /// Crea un DbContext configurado y conectado a Microsoft Fabric (async)
    /// </summary>
    /// <returns>DbContext listo para usar</returns>
    Task<TContext> CreateDbContextAsync(CancellationToken cancellationToken = default);
}

