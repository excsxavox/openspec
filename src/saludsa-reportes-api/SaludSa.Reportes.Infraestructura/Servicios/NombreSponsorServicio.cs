using Microsoft.EntityFrameworkCore;
using Reportes.Aplicacion.Puertos;
using Reportes.Infraestructura.Data;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Obtiene el nombre del sponsor por ID consultando las tablas del reporte (CuotasCobradas o MetricasVentasEjecutivo).
/// </summary>
public class NombreSponsorServicio : INombreSponsorServicio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa el servicio con la factoría de contexto y el logger.
    /// </summary>
    public NombreSponsorServicio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort logger)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<string?> ObtenerNombrePorIdAsync(string? sponsorId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sponsorId))
        {
            return null;
        }

        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            if (short.TryParse(sponsorId.Trim(), out var idShort))
            {
                var nombreDesdeCuotas = await context.CuotasCobradas
                    .AsNoTracking()
                    .Where(c => c.IdSponsor == idShort && c.Sponsor != null)
                    .Select(c => c.Sponsor!)
                    .FirstOrDefaultAsync(cancellationToken);
                if (!string.IsNullOrEmpty(nombreDesdeCuotas))
                {
                    return nombreDesdeCuotas;
                }
            }

            if (int.TryParse(sponsorId.Trim(), out var idInt))
            {
                var nombreDesdeMetricas = await context.MetricasVentasEjecutivo
                    .AsNoTracking()
                    .Where(m => m.IdSponsor == idInt && m.Sponsor != null)
                    .Select(m => m.Sponsor!)
                    .FirstOrDefaultAsync(cancellationToken);
                if (!string.IsNullOrEmpty(nombreDesdeMetricas))
                {
                    return nombreDesdeMetricas;
                }
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.Error($"Error al obtener nombre del sponsor por ID (sponsorId: {sponsorId})", ex);
            return null;
        }
    }
}
