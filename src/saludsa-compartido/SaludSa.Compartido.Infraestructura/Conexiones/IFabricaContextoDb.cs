using Microsoft.EntityFrameworkCore;

namespace SaludSa.Compartido.Infraestructura.Conexiones;

/// <summary>
/// Factory para crear instancias de DbContext
/// </summary>
public interface IFabricaContextoDb<TContext> where TContext : DbContext
{
    /// <summary>
    /// Crea una nueva instancia del contexto de base de datos
    /// </summary>
    TContext CrearContexto();

    /// <summary>
    /// Crea una nueva instancia del contexto de base de datos (async)
    /// </summary>
    Task<TContext> CrearContextoAsync(CancellationToken cancellationToken = default);
}
