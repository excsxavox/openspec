using Reportes.Aplicacion.Puertos;
using SaludSa.Compartido.Grpc.Clientes;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Implementación que resuelve IDs de filtros a nombres usando la tabla Lugares (IdAffinity)
/// vía gRPC del microservicio de Usuarios.
/// </summary>
public class ResolverNombresFiltrosServicio : IResolverNombresFiltrosServicio
{
    private readonly IUsuariosGrpcClient _usuariosGrpcClient;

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
    public ResolverNombresFiltrosServicio(IUsuariosGrpcClient usuariosGrpcClient)
    {
        _usuariosGrpcClient = usuariosGrpcClient ?? throw new ArgumentNullException(nameof(usuariosGrpcClient));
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

            // Soportar valores separados por coma (ej: "650, 651")
            var ids = idStr.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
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

                string? nombre = null;
                if (ClavesZonificacion.Contains(clave))
                {
                    nombre = await _usuariosGrpcClient.ObtenerNombreLugarPorIdAffinityAsync(idAffinity, cancellationToken);
                }

                nombres.Add(!string.IsNullOrWhiteSpace(nombre) ? nombre : idPart);
            }

            resultado[clave] = nombres.Count > 0 ? string.Join(", ", nombres) : idStr;
        }

        return resultado;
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

            var nombre = await _usuariosGrpcClient.ObtenerNombreUsuarioPorIdAffinityAsync(idAffinity, cancellationToken);
            nombres.Add(!string.IsNullOrWhiteSpace(nombre) ? nombre : idPart);
        }

        return nombres.Count > 0 ? string.Join(", ", nombres) : idsAffinityComoString;
    }
}
