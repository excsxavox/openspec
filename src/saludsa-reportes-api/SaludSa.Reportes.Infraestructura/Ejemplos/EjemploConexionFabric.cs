using System.Data;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using Microsoft.Data.SqlClient;

namespace Reportes.Infraestructura.Ejemplos;

/// <summary>
/// Ejemplos de uso de las conexiones a Microsoft Fabric
/// </summary>
public class EjemploConexionFabric
{
    private readonly IFabricSqlConnectionFactory _sqlConnectionFactory;

    public EjemploConexionFabric(IFabricSqlConnectionFactory sqlConnectionFactory)
    {
        _sqlConnectionFactory = sqlConnectionFactory;
    }

    /// <summary>
    /// Ejemplo 1: Ejecutar un Stored Procedure usando SqlClient directo
    /// </summary>
    public async Task EjemploStoredProcedureAsync()
    {
        // Crear conexión usando el factory
        await using var connection = (SqlConnection)await _sqlConnectionFactory.CreateConnectionAsync();

        // Crear comando para ejecutar stored procedure
        using var command = new SqlCommand("SP_NombreProcedimiento", connection)
        {
            CommandType = CommandType.StoredProcedure
        };

        // Agregar parámetros si es necesario
        command.Parameters.AddWithValue("@Parametro1", "valor1");
        command.Parameters.AddWithValue("@Parametro2", 123);

        // Ejecutar y leer resultados
        await using var reader = await command.ExecuteReaderAsync();
        
        while (await reader.ReadAsync())
        {
            // Procesar filas
            var columna1 = reader.GetString(0);
            var columna2 = reader.GetInt32(1);
        }
    }

    /// <summary>
    /// Ejemplo 2: Ejecutar consulta SQL directa
    /// </summary>
    public async Task EjemploConsultaSQLAsync()
    {
        await using var connection = (SqlConnection)await _sqlConnectionFactory.CreateConnectionAsync();

        var sql = @"
            SELECT 
                ID_CLIENTE_PLAN_PRODUCTO,
                CMP_N_CERTIFICADO,
                CMP_FECHA_VENTA
            FROM sl_rp_hechos_contratos
            WHERE FECHA_VENTA >= @FechaDesde
            LIMIT 100";

        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@FechaDesde", DateTime.Now.AddMonths(-6));

        await using var reader = await command.ExecuteReaderAsync();
        
        var resultados = new List<object>();
        while (await reader.ReadAsync())
        {
            resultados.Add(new
            {
                IdContrato = reader.GetInt32(0),
                Certificado = reader.GetString(1),
                FechaVenta = reader.GetDateTime(2)
            });
        }
    }

    /// <summary>
    /// Ejemplo 3: Uso síncrono (si es necesario)
    /// </summary>
    public void EjemploSincrono()
    {
        using var connection = _sqlConnectionFactory.CreateConnection();
        
        using var command = new SqlCommand("SELECT COUNT(*) FROM sl_rp_hechos_contratos", (SqlConnection)connection);
        var totalRegistros = (int)command.ExecuteScalar()!;
        
        Console.WriteLine($"Total de registros: {totalRegistros}");
    }
}

