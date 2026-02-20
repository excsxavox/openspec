using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Adaptadores;

/// <summary>
/// Implementación stub de IGenerarNombreArchivoDescargasServicio cuando el servicio de Reportes no está configurado.
/// Retorna un nombre con timestamp y registra advertencia en logs.
/// No registra en la tabla DescargasReportes.
/// </summary>
public class GenerarNombreArchivoDescargasStub : IGenerarNombreArchivoDescargasServicio
{
    private const string FormatoFallback = "ventas_exportacion_{0:yyyyMMdd_HHmmss}.xlsx";
    private const string FormatoFallbackRealizadas = "ventas_realizadas_exportacion_{0:yyyyMMdd_HHmmss}.xlsx";

    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa el stub.
    /// </summary>
    public GenerarNombreArchivoDescargasStub(ILoggerPort logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public Task<string?> GenerarNombreArchivoYRegistrarAsync(
        string tipoReporte,
        string nombreSponsor,
        string usuario,
        DateTime? fechaDesdeFiltro,
        DateTime? fechaHastaFiltro,
        CancellationToken cancellationToken = default)
    {
        _logger.Warning(
            "gRPC:ReportesUrl no configurado; se usa nombre de archivo temporal sin registro en DescargasReportes",
            new Dictionary<string, string>
            {
                { "TipoReporte", tipoReporte },
                { "Usuario", usuario }
            });

        var formato = string.Equals(tipoReporte, "VentasRealizadas", StringComparison.OrdinalIgnoreCase)
            ? FormatoFallbackRealizadas
            : FormatoFallback;
        var nombre = string.Format(formato, DateTime.UtcNow);
        return Task.FromResult<string?>(nombre);
    }
}
