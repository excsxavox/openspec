using System.Data;

namespace SaludSa.Compartido.Infraestructura.Conexiones.Fabric;

/// <summary>
/// Factory para crear conexiones SqlClient directas a Microsoft Fabric
/// Útil para ejecutar Stored Procedures y consultas SQL directas
/// </summary>
public interface IFabricSqlConnectionFactory
{
    /// <summary>
    /// Crea una conexión SqlClient abierta y autenticada con Azure AD Token
    /// </summary>
    /// <returns>Conexión IDbConnection lista para usar</returns>
    Task<IDbConnection> CreateConnectionAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea una conexión SqlClient abierta y autenticada con Azure AD Token (síncrono)
    /// </summary>
    /// <returns>Conexión IDbConnection lista para usar</returns>
    IDbConnection CreateConnection();
}

