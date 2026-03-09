using System.Text.Json;
using Reportes.Aplicacion.Puertos;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Contratos;
using Grpc.Core;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Implementación que resuelve IDs de catálogo a nombres legibles usando el API de Catálogos (gRPC).
/// Los IDs pueden coincidir con IdCatalogoDetalles (Guid), Codigo, Orden o CodigoAffinity.
/// </summary>
public class ResolverNombresCatalogoServicio : IResolverNombresCatalogoServicio
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly ICatalogosGrpcClient _catalogosGrpcClient;

    /// <summary>
    /// Constructor del servicio de resolución de nombres desde catálogos.
    /// </summary>
    /// <param name="catalogosGrpcClient">Cliente gRPC de Catálogos para obtener detalles por código.</param>
    public ResolverNombresCatalogoServicio(ICatalogosGrpcClient catalogosGrpcClient)
    {
        _catalogosGrpcClient = catalogosGrpcClient ?? throw new ArgumentNullException(nameof(catalogosGrpcClient));
    }

    /// <inheritdoc />
    public async Task<string?> ResolverNombresDesdeCatalogoAsync(
        string codigoCatalogo,
        string idsComoString,
        Guid? idEmpresa = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(codigoCatalogo) || string.IsNullOrWhiteSpace(idsComoString))
        {
            return idsComoString;
        }

        try
        {
            var respuesta = await _catalogosGrpcClient.ObtenerCatalogoPorCodigoAsync(
                codigoCatalogo,
                idEmpresa,
                cancellationToken);

            if (!respuesta.Exito || string.IsNullOrEmpty(respuesta.DatosJson))
            {
                return idsComoString;
            }

            var datos = JsonSerializer.Deserialize<CatalogoCompletoDto>(respuesta.DatosJson, JsonOptions);
            if (datos?.Detalles == null || datos.Detalles.Count == 0)
            {
                return idsComoString;
            }

            var ids = idsComoString
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(id => id.Trim())
                .Where(id => !string.IsNullOrEmpty(id))
                .ToList();

            if (ids.Count == 0)
            {
                return idsComoString;
            }

            var nombres = new List<string>();
            foreach (var idBuscado in ids)
            {
                var valor = BuscarValorPorId(datos.Detalles, idBuscado);
                nombres.Add(!string.IsNullOrWhiteSpace(valor) ? valor : idBuscado);
            }

            return nombres.Count > 0 ? string.Join(", ", nombres) : idsComoString;
        }
        catch (JsonException)
        {
            return idsComoString;
        }
        catch (RpcException)
        {
            return idsComoString;
        }
    }

    /// <summary>
    /// Busca el Valor (nombre legible) de un detalle por el ID enviado por el frontend.
    /// Orden de coincidencia: IdCatalogoDetalles, Codigo, CodigoAffinity, Orden.
    /// </summary>
    private static string? BuscarValorPorId(IEnumerable<CatalogoDetalleDto> detalles, string idBuscado)
    {
        var detallesActivos = detalles.Where(d => d != null && d.Activo).ToList();
        var idBuscadoTrim = idBuscado.Trim();

        // IdCatalogoDetalles (Guid) como string
        var porGuid = detallesActivos.FirstOrDefault(d =>
            d.IdCatalogoDetalles != Guid.Empty &&
            string.Equals(d.IdCatalogoDetalles.ToString(), idBuscadoTrim, StringComparison.OrdinalIgnoreCase));
        if (porGuid != null)
        {
            return string.IsNullOrWhiteSpace(porGuid.Valor) ? porGuid.Codigo : porGuid.Valor.Trim();
        }

        // Codigo (ej: "1", "2", "10")
        var porCodigo = detallesActivos.FirstOrDefault(d =>
            !string.IsNullOrWhiteSpace(d.Codigo) &&
            string.Equals(d.Codigo.Trim(), idBuscadoTrim, StringComparison.OrdinalIgnoreCase));
        if (porCodigo != null)
        {
            return string.IsNullOrWhiteSpace(porCodigo.Valor) ? porCodigo.Codigo : porCodigo.Valor.Trim();
        }

        // CodigoAffinity (ej: códigos numéricos de Affinity)
        var porCodigoAffinity = detallesActivos.FirstOrDefault(d =>
            !string.IsNullOrWhiteSpace(d.CodigoAffinity) &&
            string.Equals(d.CodigoAffinity.Trim(), idBuscadoTrim, StringComparison.OrdinalIgnoreCase));
        if (porCodigoAffinity != null)
        {
            return string.IsNullOrWhiteSpace(porCodigoAffinity.Valor) ? porCodigoAffinity.Codigo : porCodigoAffinity.Valor.Trim();
        }

        // Orden (índice 1-based o 0-based según catálogo)
        if (int.TryParse(idBuscadoTrim, out var orden) && orden >= 0)
        {
            var porOrden = detallesActivos.FirstOrDefault(d => d.Orden == orden);
            if (porOrden != null)
            {
                return string.IsNullOrWhiteSpace(porOrden.Valor) ? porOrden.Codigo : porOrden.Valor.Trim();
            }
        }

        return null;
    }
}
