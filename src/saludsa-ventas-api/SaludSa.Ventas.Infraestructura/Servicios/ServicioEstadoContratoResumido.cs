using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Resuelve IdCatEstado de venta a descripción del catálogo ESTADOS_CONTRATO_RESUMIDO
/// usando la estructura join (ESTADOS_CONTRATO.IdCatalogoDetallePadre → ESTADOS_CONTRATO_RESUMIDO).
/// </summary>
public class ServicioEstadoContratoResumido : IServicioEstadoContratoResumido
{
    private const string CodigoCatalogoEstadosContratoResumido = "ESTADOS_CONTRATO_RESUMIDO";
    private const string CodigoCatalogoEstadosContrato = "ESTADOS_CONTRATO";

    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly ILoggerPort _loggerPort;

    /// <summary>
    /// Inicializa el servicio con el servicio de catálogos y el logger.
    /// </summary>
    public ServicioEstadoContratoResumido(
        IServicioCatalogos servicioCatalogos,
        ILoggerPort loggerPort)
    {
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _loggerPort = loggerPort ?? throw new ArgumentNullException(nameof(loggerPort));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<string, EstadoResumidoInfo>> ObtenerEstadosResumidoPorIdsEstadoContratoAsync(
        IEnumerable<string> idsEstadoContrato,
        CancellationToken cancellationToken = default)
    {
        var ids = idsEstadoContrato?
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s!.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList() ?? new List<string>();

        if (ids.Count == 0)
            return new Dictionary<string, EstadoResumidoInfo>(StringComparer.OrdinalIgnoreCase);

        try
        {
            var detallesConPadre = await _servicioCatalogos.ObtenerDetallesEstadosContratoConPadreAsync(CodigoCatalogoEstadosContrato, cancellationToken);
            var catalogoResumido = await _servicioCatalogos.ObtenerCatalogoCompletoAsync(
                CodigoCatalogoEstadosContratoResumido, cancellationToken);

            if (detallesConPadre.Count == 0 || catalogoResumido?.Variables == null || catalogoResumido.Variables.Count == 0)
                return new Dictionary<string, EstadoResumidoInfo>(StringComparer.OrdinalIgnoreCase);

            var infoPorIdResumido = catalogoResumido.Variables
                .Where(v => v.IdCatalogoDetalles.HasValue && v.EstaActiva)
                .GroupBy(v => v.IdCatalogoDetalles!.Value)
                .ToDictionary(g => g.Key, g =>
                {
                    var v = g.First();
                    return new EstadoResumidoInfo
                    {
                        Codigo = v.CodigoVariable?.Trim() ?? string.Empty,
                        Descripcion = v.Descripcion ?? string.Empty
                    };
                });

            var estadoContratoAIdResumido = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
            foreach (var d in detallesConPadre)
            {
                var idResumido = d.IdCatalogoDetallePadre ?? Guid.Empty;
                estadoContratoAIdResumido[d.IdCatalogoDetalles.ToString()] = idResumido;
                if (!string.IsNullOrWhiteSpace(d.Codigo))
                    estadoContratoAIdResumido[d.Codigo.Trim().ToUpperInvariant()] = idResumido;
                if (!string.IsNullOrWhiteSpace(d.Valor))
                    estadoContratoAIdResumido[d.Valor.Trim().ToUpperInvariant()] = idResumido;
            }

            foreach (var idResumido in infoPorIdResumido.Keys)
                estadoContratoAIdResumido[idResumido.ToString()] = idResumido;

            var resultado = new Dictionary<string, EstadoResumidoInfo>(StringComparer.OrdinalIgnoreCase);
            foreach (var id in ids)
            {
                if (estadoContratoAIdResumido.TryGetValue(id, out var idResumido) &&
                    infoPorIdResumido.TryGetValue(idResumido, out var info))
                    resultado[id] = info;
            }
            return resultado;
        }
        catch (Exception ex)
        {
            _loggerPort.Error("Error al obtener estados resumido por IDs estado contrato", ex);
            return new Dictionary<string, EstadoResumidoInfo>(StringComparer.OrdinalIgnoreCase);
        }
    }
}
