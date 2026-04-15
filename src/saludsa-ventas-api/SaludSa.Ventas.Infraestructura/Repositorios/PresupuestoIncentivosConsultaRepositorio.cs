using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using SaludSa.Ventas.Infraestructura.DbContext;

namespace SaludSa.Ventas.Infraestructura.Repositorios;

/// <summary>
/// Lectura de <c>Incentivos.Presupuesto</c> para número de vendedores por agencia y mes.
/// </summary>
public sealed class PresupuestoIncentivosConsultaRepositorio : IPresupuestoIncentivosConsultaRepositorio
{
    private const string MensajeErrorConsulta = "Error al consultar presupuesto de incentivos.";

    private readonly VentasDbContext _context;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el repositorio.
    /// </summary>
    public PresupuestoIncentivosConsultaRepositorio(VentasDbContext context, ILoggerPort loggerEventGrid)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<int?> ObtenerNumeroVendedoresAsync(
        Guid idCompania,
        Guid idLugar,
        DateOnly primerDiaMesCalendario,
        CancellationToken cancellationToken = default)
    {
        if (idCompania == Guid.Empty || idLugar == Guid.Empty)
            return null;

        var anio = primerDiaMesCalendario.Year;
        var mes = primerDiaMesCalendario.Month;

        try
        {
            return await _context.Presupuestos
                .AsNoTracking()
                .Where(p =>
                    p.IdCompania == idCompania
                    && p.IdLugar == idLugar
                    && p.FechaEliminacion == null
                    && p.Mes.Year == anio
                    && p.Mes.Month == mes)
                .Select(p => (int?)p.NumeroVendedores)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(MensajeErrorConsulta, ex);
            throw new ErrorOperacionException(MensajeErrorConsulta, ex);
        }
    }
}
