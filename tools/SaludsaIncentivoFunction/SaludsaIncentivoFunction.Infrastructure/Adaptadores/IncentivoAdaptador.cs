using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.IncentivoFunction.Domain.Entidades;
using SaludSa.IncentivoFunction.Domain.Puertos;

namespace SaludSa.IncentivoFunction.Infrastructure.Adaptadores;

/// <summary>
/// Adaptador de salida que consulta incentivos desde la base de datos bdd-ventas-nexsa-dev
/// usando la cadena de conexión obtenida desde Azure Key Vault.
/// </summary>
public class IncentivoAdaptador : IIncentivoPort
{
    private readonly IServicioKeyVault _servicioKeyVault;
    private readonly string _nombreSecreto;
    private readonly ILogger<IncentivoAdaptador> _logger;

    public IncentivoAdaptador(
        IServicioKeyVault servicioKeyVault,
        string nombreSecreto,
        ILogger<IncentivoAdaptador> logger)
    {
        _servicioKeyVault = servicioKeyVault ?? throw new ArgumentNullException(nameof(servicioKeyVault));
        _nombreSecreto = nombreSecreto ?? throw new ArgumentNullException(nameof(nombreSecreto));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<IEnumerable<IncentivoInfo>> ObtenerIncentivosActivosAsync(
        int idCompania,
        CancellationToken cancellationToken = default)
    {
        var cadenaConexion = await _servicioKeyVault.ObtenerSecretoAsync(_nombreSecreto);

        var resultado = new List<IncentivoInfo>();

        await using var conexion = new SqlConnection(cadenaConexion);
        await conexion.OpenAsync(cancellationToken);

        const string sql = """
            SELECT Id, IdTipoIncentivo, IdCompania, Codigo, Descripcion, Activo, FechaCreacion
            FROM [Incentivos].[Incentivo]
            WHERE Activo = 1 AND IdCompania = @IdCompania
            ORDER BY Codigo
            """;

        await using var comando = new SqlCommand(sql, conexion);
        comando.Parameters.AddWithValue("@IdCompania", idCompania);

        await using var lector = await comando.ExecuteReaderAsync(cancellationToken);
        while (await lector.ReadAsync(cancellationToken))
        {
            resultado.Add(MapearFila(lector));
        }

        _logger.LogInformation(
            "Se obtuvieron {Total} incentivos activos para IdCompania={IdCompania}",
            resultado.Count, idCompania);

        return resultado;
    }

    public async Task<IncentivoInfo?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var cadenaConexion = await _servicioKeyVault.ObtenerSecretoAsync(_nombreSecreto);

        await using var conexion = new SqlConnection(cadenaConexion);
        await conexion.OpenAsync(cancellationToken);

        const string sql = """
            SELECT Id, IdTipoIncentivo, IdCompania, Codigo, Descripcion, Activo, FechaCreacion
            FROM [Incentivos].[Incentivo]
            WHERE Id = @Id
            """;

        await using var comando = new SqlCommand(sql, conexion);
        comando.Parameters.AddWithValue("@Id", id);

        await using var lector = await comando.ExecuteReaderAsync(cancellationToken);
        if (await lector.ReadAsync(cancellationToken))
        {
            return MapearFila(lector);
        }

        return null;
    }

    private static IncentivoInfo MapearFila(SqlDataReader lector) => new()
    {
        Id              = lector.GetInt32(lector.GetOrdinal("Id")),
        IdTipoIncentivo = lector.GetInt32(lector.GetOrdinal("IdTipoIncentivo")),
        IdCompania      = lector.GetInt32(lector.GetOrdinal("IdCompania")),
        Codigo          = lector.GetString(lector.GetOrdinal("Codigo")),
        Descripcion     = lector.IsDBNull(lector.GetOrdinal("Descripcion")) ? null : lector.GetString(lector.GetOrdinal("Descripcion")),
        Activo          = lector.GetBoolean(lector.GetOrdinal("Activo")),
        FechaCreacion   = lector.GetDateTime(lector.GetOrdinal("FechaCreacion"))
    };
}
