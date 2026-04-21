using Grpc.Core;
using Reportes.Aplicacion.Puertos;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Implementación que resuelve IDs de filtros a nombres usando la tabla Lugares (IdAffinity)
/// vía gRPC del microservicio de Usuarios.
/// </summary>
public class ResolverNombresFiltrosServicio : IResolverNombresFiltrosServicio
{
    private readonly IUsuariosGrpcClient _usuariosGrpcClient;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Claves de zonificación que se resuelven consultando la tabla Lugares por IdAffinity.
    /// Incluye "zona/sucursal" (el front puede enviar Zona/sucursal; se trata como sucursal).
    /// </summary>
    private static readonly HashSet<string> ClavesZonificacion = new(StringComparer.OrdinalIgnoreCase)
    {
        "agencia", "sucursal", "region", "zona", "provincia", "ciudad", "zona/sucursal", "zona_sucursal", "zonasucursal"
    };

    /// <summary>
    /// Constructor del servicio de resolución de nombres.
    /// </summary>
    /// <param name="usuariosGrpcClient">Cliente gRPC de Usuarios para consultar Lugares y Zonas.</param>
    /// <param name="loggerEventGrid">Logger para EventGrid (registro de excepciones).</param>
    public ResolverNombresFiltrosServicio(IUsuariosGrpcClient usuariosGrpcClient, ILoggerPort loggerEventGrid)
    {
        _usuariosGrpcClient = usuariosGrpcClient ?? throw new ArgumentNullException(nameof(usuariosGrpcClient));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<string, string>> ResolverNombresZonificacionAsync(
        IReadOnlyDictionary<string, string> filtrosZonificacion,
        CancellationToken cancellationToken = default)
    {
        if (filtrosZonificacion == null || filtrosZonificacion.Count == 0)
        {
            return new Dictionary<string, string>();
        }

        var resultado = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var (clave, idStr) in filtrosZonificacion)
        {
            if (string.IsNullOrWhiteSpace(idStr))
                continue;

            // Si la clave no está en la lista de claves que se resuelven vía gRPC, usar el valor original
            if (!ClavesZonificacion.Contains(clave))
            {
                resultado[clave] = idStr;
                continue;
            }

            var nombresResueltos = await ResolverNombresParaClaveAsync(clave, idStr, cancellationToken);
            resultado[clave] = nombresResueltos ?? idStr;
        }

        return resultado;
    }

    /// <summary>
    /// Resuelve los nombres para una clave de zonificación que puede contener múltiples IDs separados por coma.
    /// <c>region</c>, <c>región</c>, <c>zona</c> y <c>provincia</c> usan <see cref="IUsuariosGrpcClient.ObtenerNombreZonaPorIdAffinityAsync"/> (jerarquía de zonas en Usuarios);
    /// el resto de claves de <see cref="ClavesZonificacion"/> usan <see cref="IUsuariosGrpcClient.ObtenerNombreLugarPorIdAffinityAsync"/> (lugares).
    /// </summary>
    private async Task<string?> ResolverNombresParaClaveAsync(string clave, string idStr, CancellationToken cancellationToken)
    {
        var ids = idStr.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var nombres = new List<string>();
        var usarZonaJerarquia = EsClaveJerarquiaZona(clave);

        foreach (var idPart in ids)
        {
            if (string.IsNullOrWhiteSpace(idPart))
                continue;

            if (!int.TryParse(idPart, out var idAffinity) || idAffinity <= 0)
            {
                nombres.Add(idPart);
                continue;
            }

            var nombre = usarZonaJerarquia
                ? await ResolverNombreZonaPorIdAffinityAsync(idAffinity, cancellationToken)
                : await ResolverNombreLugarPorIdAffinityAsync(idAffinity, cancellationToken);
            nombres.Add(!string.IsNullOrWhiteSpace(nombre) ? nombre : idPart);
        }

        return nombres.Count > 0 ? string.Join(", ", nombres) : null;
    }

    /// <summary>
    /// Indica si la clave corresponde a nodos de <c>JerarquiaZonas</c> (IdAffinity de zona), no de <c>Lugares</c>.
    /// </summary>
    private static bool EsClaveJerarquiaZona(string clave)
    {
        if (string.IsNullOrWhiteSpace(clave))
        {
            return false;
        }

        var n = NormalizarClaveSinTildes(clave);
        return n is "region" or "zona" or "provincia";
    }

    private static string NormalizarClaveSinTildes(string clave)
    {
        var s = clave.Trim().ToLowerInvariant();
        return s
            .Replace("á", "a", StringComparison.Ordinal)
            .Replace("é", "e", StringComparison.Ordinal)
            .Replace("í", "i", StringComparison.Ordinal)
            .Replace("ó", "o", StringComparison.Ordinal)
            .Replace("ú", "u", StringComparison.Ordinal)
            .Replace("ü", "u", StringComparison.Ordinal)
            .Replace("ñ", "n", StringComparison.Ordinal);
    }

    /// <summary>
    /// Resuelve el nombre de un lugar por su IdAffinity vía gRPC.
    /// </summary>
    private async Task<string?> ResolverNombreLugarPorIdAffinityAsync(int idAffinity, CancellationToken cancellationToken)
    {
        try
        {
            return await _usuariosGrpcClient.ObtenerNombreLugarPorIdAffinityAsync(idAffinity, cancellationToken);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error($"Error al resolver nombre de lugar por IdAffinity {idAffinity} vía gRPC", ex);
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error($"Error inesperado al resolver nombre de lugar por IdAffinity {idAffinity} vía gRPC", ex);
            return null;
        }
    }

    private async Task<string?> ResolverNombreZonaPorIdAffinityAsync(int idAffinity, CancellationToken cancellationToken)
    {
        try
        {
            return await _usuariosGrpcClient.ObtenerNombreZonaPorIdAffinityAsync(idAffinity, cancellationToken);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error($"Error al resolver nombre de zona por IdAffinity {idAffinity} vía gRPC", ex);
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error($"Error inesperado al resolver nombre de zona por IdAffinity {idAffinity} vía gRPC", ex);
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<string?> ResolverNombresVendedoresAsync(string idsAffinityComoString, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(idsAffinityComoString))
            return null;

        var ids = idsAffinityComoString.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var nombres = new List<string>();

        foreach (var idPart in ids)
        {
            if (string.IsNullOrWhiteSpace(idPart))
                continue;

            if (!int.TryParse(idPart, out var idAffinity) || idAffinity <= 0)
            {
                nombres.Add(idPart);
                continue;
            }

            var nombre = await ResolverNombreUsuarioPorIdAffinityAsync(idAffinity, cancellationToken);
            nombres.Add(!string.IsNullOrWhiteSpace(nombre) ? nombre : idPart);
        }

        return nombres.Count > 0 ? string.Join(", ", nombres) : idsAffinityComoString;
    }

    /// <summary>
    /// Resuelve el nombre de un usuario por su IdAffinity vía gRPC.
    /// </summary>
    private async Task<string?> ResolverNombreUsuarioPorIdAffinityAsync(int idAffinity, CancellationToken cancellationToken)
    {
        try
        {
            return await _usuariosGrpcClient.ObtenerNombreUsuarioPorIdAffinityAsync(idAffinity, cancellationToken);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error($"Error al resolver nombre de usuario por IdAffinity {idAffinity} vía gRPC", ex);
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error($"Error inesperado al resolver nombre de usuario por IdAffinity {idAffinity} vía gRPC", ex);
            return null;
        }
    }
}
