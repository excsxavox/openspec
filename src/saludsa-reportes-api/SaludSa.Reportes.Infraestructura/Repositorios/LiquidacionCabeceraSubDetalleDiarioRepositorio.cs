using Microsoft.EntityFrameworkCore;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio sl_rp_liquidacion_cabecera_sub_detalle_diario.
/// Filtro por rango de <see cref="LiquidacionCabeceraSubDetalleDiario.FechaVigencia"/> (inclusive); mismos filtros de listas que liquidación totales cabecera.
/// Agregación equivalente a GROUP BY + COUNT + tarifas distintas unidas (similar a COLLECT_SET + CONCAT_WS en Spark).
/// </summary>
public class LiquidacionCabeceraSubDetalleDiarioRepositorio : ILiquidacionCabeceraSubDetalleDiarioRepositorio
{
    private const string SeparadorTarifas = " / ";

    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el repositorio con la factoría de contexto y el logger.
    /// </summary>
    public LiquidacionCabeceraSubDetalleDiarioRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<(List<LiquidacionCabeceraSubDetalleDiarioItemDto> Datos, int TotalRegistros)> ConsultarCabeceraSubDetalleDiarioAsync(
        LiquidacionTotalesCabeceraConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var listaCompleta = await ObtenerListaAgregadaAsync(request, cancellationToken);
            var totalRegistros = listaCompleta.Count;
            var offset = (pagina - 1) * tamanoPagina;
            var datos = listaCompleta.Skip(offset).Take(tamanoPagina).ToList();
            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar liquidación cabecera sub detalle diario", ex);
            throw new ErrorOperacionException("Error al consultar liquidación cabecera sub detalle diario", ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<LiquidacionCabeceraSubDetalleDiarioItemDto>> ConsultarCabeceraSubDetalleDiarioParaExportarAsync(
        LiquidacionTotalesCabeceraExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var consultaRequest = new LiquidacionTotalesCabeceraConsultaRequest(
                request.FechaHasta,
                request.FechaDesde,
                request.Productos,
                request.Planes,
                request.Sponsors,
                request.GrupoProducto);
            return await ObtenerListaAgregadaAsync(consultaRequest, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al exportar liquidación cabecera sub detalle diario", ex);
            throw new ErrorOperacionException("Error al exportar liquidación cabecera sub detalle diario", ex);
        }
    }

    private async Task<List<LiquidacionCabeceraSubDetalleDiarioItemDto>> ObtenerListaAgregadaAsync(
        LiquidacionTotalesCabeceraConsultaRequest request,
        CancellationToken cancellationToken)
    {
        var (vigenciaInicio, vigenciaFinExclusiva, fechaHastaUltimoDiaInclusive) = CalcularRangoVigencia(request);

        await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var query = context.LiquidacionCabeceraSubDetalleDiario.AsNoTracking().AsQueryable();
        query = query.Where(t => t.FechaVigencia != null
                                 && t.FechaVigencia >= vigenciaInicio
                                 && t.FechaVigencia < vigenciaFinExclusiva);
        query = AplicarFiltrosListas(query, request);

        var filas = await query.ToListAsync(cancellationToken);

        return filas
            .GroupBy(t => new
            {
                t.IdEmpresa,
                t.NombreEmpresa,
                t.IdProducto,
                t.IdGrupoProducto,
                t.IdPlanProducto,
                t.Producto,
                t.FechaAnio
            })
            .Select(g => new LiquidacionCabeceraSubDetalleDiarioItemDto
            {
                IdEmpresa = g.Key.IdEmpresa,
                NombreEmpresa = g.Key.NombreEmpresa,
                IdProducto = g.Key.IdProducto,
                IdGrupoProducto = g.Key.IdGrupoProducto,
                IdPlanProducto = g.Key.IdPlanProducto,
                Producto = g.Key.Producto,
                PlanesVendido = g.Count(x => x.IdClientePlanProducto != null),
                Tarifa = ObtenerTarifasConcatenadas(g),
                FechaAnio = g.Key.FechaAnio,
                FechaDesde = vigenciaInicio,
                FechaHasta = fechaHastaUltimoDiaInclusive
            })
            .OrderBy(x => x.IdEmpresa)
            .ThenBy(x => x.IdProducto)
            .ThenBy(x => x.IdPlanProducto)
            .ThenBy(x => x.FechaAnio)
            .ToList();
    }

    private static (DateTime VigenciaInicio, DateTime VigenciaFinExclusiva, DateTime FechaHastaUltimoDiaInclusive) CalcularRangoVigencia(
        LiquidacionTotalesCabeceraConsultaRequest request)
    {
        var fechaHasta = Formato.StringToDateTime(request.FechaHasta)
            ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");
        var fechaHastaUltimoDiaInclusive = fechaHasta.Date;
        var vigenciaFinExclusiva = FechaHelper.ObtenerLimiteExclusivoFinDiaFechaHasta(fechaHasta);

        if (!string.IsNullOrWhiteSpace(request.FechaDesde))
        {
            var fechaDesde = Formato.StringToDateTime(request.FechaDesde)
                ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.");
            var fechaDesdeInicio = request.FechaDesde.Trim().Length == 10 ? fechaDesde.Date : fechaDesde;
            if (fechaDesdeInicio.Date > fechaHastaUltimoDiaInclusive)
            {
                throw new ArgumentException(
                    $"La fecha 'Desde' ({request.FechaDesde}) no puede ser mayor que 'Hasta' ({request.FechaHasta})");
            }

            return (fechaDesdeInicio, vigenciaFinExclusiva, fechaHastaUltimoDiaInclusive);
        }

        var inicioMes = new DateTime(fechaHastaUltimoDiaInclusive.Year, fechaHastaUltimoDiaInclusive.Month, 1, 0, 0, 0, DateTimeKind.Unspecified);
        return (inicioMes, vigenciaFinExclusiva, fechaHastaUltimoDiaInclusive);
    }

    private static IQueryable<LiquidacionCabeceraSubDetalleDiario> AplicarFiltrosListas(
        IQueryable<LiquidacionCabeceraSubDetalleDiario> query,
        LiquidacionTotalesCabeceraConsultaRequest request)
    {
        var idsProductos = ParsearIdsInt(request.Productos);
        if (idsProductos.Count > 0)
            query = query.Where(t => t.IdProducto != null && idsProductos.Contains(t.IdProducto.Value));

        var idsPlanes = ParsearIdsInt(request.Planes);
        if (idsPlanes.Count > 0)
            query = query.Where(t => t.IdPlanProducto != null && idsPlanes.Contains(t.IdPlanProducto.Value));

        var idsSponsors = ParsearIdsShort(request.Sponsors);
        if (idsSponsors.Count > 0)
            query = query.Where(t => t.IdEmpresa != null && idsSponsors.Contains(t.IdEmpresa.Value));

        var idsGrupoProducto = ParsearIdsShort(request.GrupoProducto);
        if (idsGrupoProducto.Count > 0)
            query = query.Where(t => t.IdGrupoProducto != null && idsGrupoProducto.Contains(t.IdGrupoProducto.Value));

        return query;
    }

    private static List<int> ParsearIdsInt(List<string>? valores)
    {
        if (valores == null || valores.Count == 0)
            return new List<int>();
        return valores
            .Where(v => !string.IsNullOrWhiteSpace(v) && int.TryParse(v, out _))
            .Select(int.Parse)
            .ToList();
    }

    private static List<short> ParsearIdsShort(List<string>? valores)
    {
        if (valores == null || valores.Count == 0)
            return new List<short>();
        return valores
            .Where(v => !string.IsNullOrWhiteSpace(v) && short.TryParse(v, out _))
            .Select(short.Parse)
            .ToList();
    }

    private static string? ObtenerTarifasConcatenadas(IEnumerable<LiquidacionCabeceraSubDetalleDiario> filasGrupo)
    {
        var partes = filasGrupo.Select(x => x.Tarifa)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (partes.Count == 0)
            return null;
        return string.Join(SeparadorTarifas, partes);
    }
}
