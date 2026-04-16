using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Incentivo.Dominio.Entidades;
using SaludSa.Ventas.Core.Incentivo.Dominio.Repositorios;
using SaludSa.Ventas.Infraestructura.DbContext;

namespace SaludSa.Ventas.Infraestructura.Repositorios;

/// <summary>
/// Implementación de lectura sobre <c>Incentivos.Presupuesto</c>.
/// </summary>
public sealed class PresupuestoRepositorio : IPresupuestoRepositorio
{
    private const string ClaveLogMensaje = "Mensaje";

    private readonly VentasDbContext _contexto;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el repositorio con el contexto de ventas y el logger.
    /// </summary>
    /// <param name="contexto">Contexto EF de Ventas.</param>
    /// <param name="loggerEventGrid">Logger de infraestructura.</param>
    public PresupuestoRepositorio(VentasDbContext contexto, ILoggerPort loggerEventGrid)
    {
        _contexto = contexto ?? throw new ArgumentNullException(nameof(contexto));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<(int Anio, int Mes), int>> SumarNumeroVendedoresActivosPorMesCalendarioAsync(
        Guid idCompania,
        IReadOnlyList<Guid>? idsLugar,
        DateTime fechaInicioRango,
        DateTime fechaFinRango,
        CancellationToken cancellationToken = default)
    {
        var inicioMes = new DateTime(
            fechaInicioRango.Year,
            fechaInicioRango.Month,
            1,
            0,
            0,
            0,
            DateTimeKind.Unspecified);
        var finMes = new DateTime(
            fechaFinRango.Year,
            fechaFinRango.Month,
            1,
            0,
            0,
            0,
            DateTimeKind.Unspecified);

        try
        {
            IQueryable<Presupuesto> consulta = _contexto.Presupuestos
                .AsNoTracking()
                .Where(p =>
                    p.IdCompania == idCompania
                    && p.Activo
                    && p.FechaEliminacion == null
                    && p.Mes >= inicioMes
                    && p.Mes <= finMes);

            if (idsLugar != null && idsLugar.Count > 0)
            {
                var idsSet = idsLugar as HashSet<Guid> ?? idsLugar.ToHashSet();
                consulta = consulta.Where(p => idsSet.Contains(p.IdLugar));
            }

            var filas = await consulta
                .GroupBy(p => new { p.Mes.Year, p.Mes.Month })
                .Select(g => new { g.Key.Year, g.Key.Month, Total = g.Sum(x => x.NumeroVendedores) })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            return filas.ToDictionary(x => (x.Year, x.Month), x => x.Total);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al sumar número de vendedores desde presupuesto de incentivos por mes.",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message },
                    { "IdCompania", idCompania.ToString() }
                });
            throw new ErrorOperacionException(
                "No se pudo obtener el número de ejecutivos desde el presupuesto de incentivos.",
                ex);
        }
    }
}
