using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using SaludSa.Ventas.Infraestructura.DbContext;

namespace SaludSa.Ventas.Infraestructura.Repositorios.Incentivos;

/// <summary>
/// Implementación de consultas de ventas para cálculo de incentivos.
/// Proporciona acceso a cobros, ventas asociadas, y documentos digitalizados dentro de períodos especificados.
/// </summary>
public sealed class IncentivosVentasRepositorio : IIncentivosVentasRepositorio
{
    private const int TamanoLoteContainsSqlServer = 500;
    private const string MensajeErrorConsulta = "Error al consultar datos de ventas para incentivos.";

    private readonly VentasDbContext _context;
    private readonly ILoggerPort _loggerPort;

    public IncentivosVentasRepositorio(VentasDbContext context, ILoggerPort loggerPort)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _loggerPort = loggerPort ?? throw new ArgumentNullException(nameof(loggerPort));
    }

    /// <inheritdoc />
    public async Task<Dictionary<long, DateTime>> ObtenerContratosConCobrosEnPeriodoAsync(
        DateTime inicioFecha,
        DateTime finFechaExclusiva,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.TempHisCubPrimerCuotas.AsNoTracking()
                .Where(c => c.CmpFechaPagada != null
                            && c.CmpFechaPagada >= inicioFecha
                            && c.CmpFechaPagada < finFechaExclusiva)
                .GroupBy(c => c.IdClientePlanProducto)
                .Select(g => new
                {
                    IdContrato = g.Key,
                    MaxFecha = g.Max(c => c.CmpFechaPagada)!.Value
                })
                .ToDictionaryAsync(x => (long)x.IdContrato, x => x.MaxFecha, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _loggerPort.Error(MensajeErrorConsulta, ex);
            throw new ErrorOperacionException(MensajeErrorConsulta, ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<Venta>> ListarVentasPorContratosEnLugaresAsync(
        IReadOnlyCollection<long> idsContrato,
        IReadOnlyCollection<Guid> idsLugar,
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        if (idsContrato == null || idsContrato.Count == 0 || idsLugar == null || idsLugar.Count == 0)
        {
            return new List<Venta>();
        }

        try
        {
            var estadosCompletado = VentaConsultaHelper.IdsCatEstadoCompletado;
            var resultado = new List<Venta>();
            var idsLugarSet = idsLugar as HashSet<Guid> ?? idsLugar.ToHashSet();

            foreach (var chunk in idsContrato.Chunk(TamanoLoteContainsSqlServer))
            {
                var idsChunk = chunk.ToHashSet();
                var ventas = await _context.Ventas.AsNoTracking()
                    .Where(v =>
                        v.Activo
                        && v.IdCompania == idCompania
                        && idsLugarSet.Contains(v.IdLugar)
                        && v.IdContratoAffinity.HasValue
                        && idsChunk.Contains(v.IdContratoAffinity.Value)
                        && estadosCompletado.Contains(v.IdCatEstado))
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false);

                resultado.AddRange(ventas);
            }

            return resultado;
        }
        catch (Exception ex)
        {
            _loggerPort.Error(MensajeErrorConsulta, ex);
            throw new ErrorOperacionException(MensajeErrorConsulta, ex);
        }
    }

    /// <inheritdoc />
    public async Task<HashSet<Guid>> ObtenerVentasConDigitalizacionEnPeriodoAsync(
        IReadOnlyCollection<Guid> idsVentas,
        DateTime inicioFecha,
        DateTime finFechaExclusiva,
        CancellationToken cancellationToken = default)
    {
        if (idsVentas == null || idsVentas.Count == 0)
        {
            return new HashSet<Guid>();
        }

        try
        {
            var idsDistintos = (idsVentas as HashSet<Guid> ?? idsVentas.ToHashSet()).ToList();
            var resultado = new HashSet<Guid>();

            foreach (var chunk in idsDistintos.Chunk(TamanoLoteContainsSqlServer))
            {
                var lote = chunk.ToHashSet();
                var ids = await _context.Documentos.AsNoTracking()
                    .Where(d =>
                        lote.Contains(d.IdVentas)
                        && d.CodigoDigitalizacion != null
                        && d.CodigoDigitalizacion != ""
                        && d.FechaGeneracion != null
                        && d.FechaGeneracion >= inicioFecha
                        && d.FechaGeneracion < finFechaExclusiva)
                    .Select(d => d.IdVentas)
                    .Distinct()
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false);

                foreach (var id in ids)
                {
                    resultado.Add(id);
                }
            }

            return resultado;
        }
        catch (Exception ex)
        {
            _loggerPort.Error(MensajeErrorConsulta, ex);
            throw new ErrorOperacionException(MensajeErrorConsulta, ex);
        }
    }
}
