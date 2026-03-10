using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.IncentivoFunction.Domain.Entidades;
using SaludSa.IncentivoFunction.Domain.Puertos;
using SaludSa.IncentivoFunction.Infrastructure.DbContext;
using SaludSa.IncentivoFunction.Infrastructure.Entidades;

namespace SaludSa.IncentivoFunction.Infrastructure.Adaptadores;

/// <summary>
/// Adaptador de salida que consulta ventas mediante LINQ sobre EF Core.
/// Obtiene la cadena de conexión desde Azure Key Vault en cada solicitud (con caché).
/// </summary>
public class VentasConsultaAdaptador : IVentasConsultaPort
{
    private readonly IServicioKeyVault                _servicioKeyVault;
    private readonly string                           _nombreSecreto;
    private readonly ILogger<VentasConsultaAdaptador> _logger;

    public VentasConsultaAdaptador(
        IServicioKeyVault                servicioKeyVault,
        string                           nombreSecreto,
        ILogger<VentasConsultaAdaptador> logger)
    {
        _servicioKeyVault = servicioKeyVault ?? throw new ArgumentNullException(nameof(servicioKeyVault));
        _nombreSecreto    = nombreSecreto    ?? throw new ArgumentNullException(nameof(nombreSecreto));
        _logger           = logger           ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<IEnumerable<VentaResumenInfo>> ConsultarResumenAsync(
        FiltroVentasResumen filtro,
        CancellationToken   cancellationToken = default)
    {
        // La cadena de conexión se cachea en IServicioKeyVault (300 s por defecto)
        var cadenaConexion = await _servicioKeyVault.ObtenerSecretoAsync(_nombreSecreto);

        var dbOptions = new DbContextOptionsBuilder<VentasConsultaDbContext>()
            .UseSqlServer(cadenaConexion)
            .Options;

        await using var context = new VentasConsultaDbContext(dbOptions);

        // ── Construcción de la query LINQ ───────────────────────────────────────
        // EF Core traduce .Year / .Month a YEAR() / MONTH() en SQL Server
        // y GROUP BY a GROUP BY, con COUNT(1) para g.Count()
        IQueryable<VentaLectura> query = context.Ventas
            .AsNoTracking()
            .Where(v => v.IdCompania == filtro.IdCompania
                     && v.Activo
                     && v.FechaVenta >= filtro.FechaInicio
                     && v.FechaVenta <  filtro.FechaFin);

        if (filtro.IdVendedor.HasValue)
            query = query.Where(v => v.IdVendedor == filtro.IdVendedor.Value);

        var resultado = await query
            .GroupBy(v => new
            {
                Anio       = v.FechaVenta!.Value.Year,
                Mes        = v.FechaVenta.Value.Month,
                v.IdVendedor
            })
            .Select(g => new VentaResumenInfo
            {
                Anio        = g.Key.Anio,
                Mes         = g.Key.Mes,
                IdVendedor  = g.Key.IdVendedor,
                TotalVentas = g.Count()
            })
            .OrderBy(r => r.Anio)
            .ThenBy(r => r.Mes)
            .ToListAsync(cancellationToken);

        _logger.LogInformation(
            "Resumen ventas: {Total} grupos obtenidos para IdCompania={IdCompania}",
            resultado.Count, filtro.IdCompania);

        return resultado;
    }
}
