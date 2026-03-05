using System.Text.Json;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Helpers;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de movimientos de agencias usando Entity Framework Core con Microsoft Fabric
/// </summary>
public class MovimientoAgenciasRepositorio : IMovimientoAgenciasRepositorio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IMapper _mapper;

    /// <summary>
    /// Inicializa el repositorio con la factoría de contexto, logger y mapper.
    /// </summary>
    public MovimientoAgenciasRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid,
        IMapper mapper)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    /// <summary>
    /// Consulta movimientos de agencias con los filtros especificados y paginación.
    /// </summary>
    /// <param name="request">Criterios de la consulta (fechas, sponsors, perfiles, usuario, zonificación)</param>
    /// <param name="pagina">Página solicitada (base 1)</param>
    /// <param name="tamanoPagina">Cantidad de registros por página</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ítems y total de registros que coinciden con los filtros</returns>
    public async Task<(List<ReporteMovimientoAgenciasItemDto> Datos, int TotalRegistros)> ConsultarMovimientoAgenciasAsync(
        ReporteMovimientoAgenciasConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var query = AplicarFiltrosMovimientoAgencias(context, request.FechaDesde, request.FechaHasta,
                request.Sponsors, request.Perfiles, request.NombreUsuario, request.FiltrosDinamicos);

            // Optimización: Usar helper centralizado para COUNT optimizado
            var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);

            var resultados = await query
                .OrderByDescending(ma => ma.FechaEntrada)
                .ThenBy(ma => ma.NombreVendedor)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            var datos = _mapper.Map<List<ReporteMovimientoAgenciasItemDto>>(resultados);

            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar movimientos de agencias",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    /// <summary>
    /// Consulta todos los movimientos que coinciden con los filtros, sin paginación, para exportación.
    /// </summary>
    /// <param name="request">Criterios de la consulta (fechas, sponsors, perfiles, usuario, zonificación)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ítems para exportar</returns>
    public async Task<List<ReporteMovimientoAgenciasItemDto>> ConsultarMovimientoAgenciasParaExportarAsync(
        ReporteMovimientoAgenciasExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var query = AplicarFiltrosMovimientoAgencias(context, request.FechaDesde, request.FechaHasta,
                request.Sponsors, request.Perfiles, request.NombreUsuario, request.FiltrosDinamicos);

            var resultados = await query
                .OrderByDescending(ma => ma.FechaEntrada)
                .ThenBy(ma => ma.NombreVendedor)
                .ToListAsync(cancellationToken);

            var datos = _mapper.Map<List<ReporteMovimientoAgenciasItemDto>>(resultados);

            return datos;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar movimientos de agencias para exportar",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    /// <summary>
    /// Centraliza la lógica de filtrado para el reporte de movimientos de agencias.
    /// Esto evita la duplicación de código entre la consulta paginada y la de exportación.
    /// 
    /// REGLA: Si algún campo de filtro llega en null, ese filtro NO se aplica.
    /// El filtro de fechas usa solape (overlap) con FECHA_DESDE y FECHA_HASTA de la tabla.
    /// </summary>
    private static IQueryable<MovimientoAgencia> AplicarFiltrosMovimientoAgencias(
        ReportesDbContext context,
        string? fechaDesdeStr,
        string fechaHastaStr,
        List<string>? sponsors,
        List<string>? perfiles,
        List<string>? nombreUsuario,
        Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        DateTime? fechaDesde = null;
        if (!string.IsNullOrWhiteSpace(fechaDesdeStr))
        {
            fechaDesde = Formato.StringToDateTime(fechaDesdeStr)
                ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.");
        }

        var fechaHasta = Formato.StringToDateTime(fechaHastaStr)
            ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");

        var query = context.MovimientosAgencias.AsNoTracking().AsQueryable();
        query = AplicarFiltroFechaMovimientoAgencias(query, fechaDesde, fechaHasta);
        query = AplicarFiltroSponsorsMovimientoAgencias(query, sponsors);

        var perfilesFiltrar = perfiles;
        if (filtrosDinamicos != null &&
            filtrosDinamicos.TryGetValue("filtrosNombres", out var filtrosNombresVal) &&
            filtrosNombresVal.ValueKind == System.Text.Json.JsonValueKind.Object &&
            filtrosNombresVal.TryGetProperty("perfiles", out var perfilesNombres))
        {
            var nombres = perfilesNombres.GetString()?.Split(',').Select(x => x.Trim()).ToList();
            if (nombres != null && nombres.Count > 0)
            {
                perfilesFiltrar = nombres;
            }
        }

        query = AplicarFiltroPerfilesMovimientoAgencias(query, perfilesFiltrar);
        query = AplicarFiltroNombreUsuarioMovimientoAgencias(query, nombreUsuario);
        query = AplicarFiltrosDinamicosMovimientoAgencias(query, filtrosDinamicos);

        return query;
    }

    /// <summary>
    /// Aplica filtro de fechas usando solape (overlap).
    /// Un registro se incluye si su rango [FECHA_DESDE, FECHA_HASTA] se solapa con el rango del usuario [fechaDesde, fechaHasta].
    /// Solape: FECHA_DESDE <= fechaHasta AND FECHA_HASTA >= fechaDesde
    /// Si fechaDesde es null, solo se filtra por fechaHasta: FECHA_DESDE <= fechaHasta
    /// </summary>
    private static IQueryable<MovimientoAgencia> AplicarFiltroFechaMovimientoAgencias(
        IQueryable<MovimientoAgencia> query,
        DateTime? fechaDesde,
        DateTime fechaHasta)
    {
        if (fechaDesde.HasValue)
        {
            return query.Where(ma => ma.FechaEntrada != null &&
                ma.FechaEntrada <= fechaHasta &&
                (ma.FechaSalida == null || ma.FechaSalida >= fechaDesde.Value));
        }
        else
        {
            return query.Where(ma => ma.FechaEntrada != null && ma.FechaEntrada <= fechaHasta);
        }
    }

    private static IQueryable<MovimientoAgencia> AplicarFiltroSponsorsMovimientoAgencias(
        IQueryable<MovimientoAgencia> query,
        List<string>? sponsors)
    {
        var idsValidos = ParsearIdsShort(sponsors);
        if (idsValidos.Count == 0)
            return query;
        return query.Where(ma => ma.IdSponsor != null && idsValidos.Contains(ma.IdSponsor.Value));
    }

    private static IQueryable<MovimientoAgencia> AplicarFiltroPerfilesMovimientoAgencias(
        IQueryable<MovimientoAgencia> query,
        List<string>? perfiles)
    {
        if (perfiles == null || perfiles.Count == 0)
            return query;

        var perfilesLimpios = perfiles.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p.Trim()).ToList();
        if (perfilesLimpios.Count == 0)
            return query;

        return query.Where(ma => ma.Perfil != null && perfilesLimpios.Contains(ma.Perfil));
    }

    private static IQueryable<MovimientoAgencia> AplicarFiltroNombreUsuarioMovimientoAgencias(
        IQueryable<MovimientoAgencia> query,
        List<string>? nombresUsuarios)
    {
        if (nombresUsuarios == null || nombresUsuarios.Count == 0)
            return query;

        var nombresBusqueda = nombresUsuarios
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Select(n => n.Trim())
            .ToList();

        if (nombresBusqueda.Count == 0)
            return query;

        var parameter = System.Linq.Expressions.Expression.Parameter(typeof(MovimientoAgencia), "ma");
        var containsMethod = typeof(string).GetMethod("Contains", new[] { typeof(string) })!;

        var propNombre = System.Linq.Expressions.Expression.Property(parameter, nameof(MovimientoAgencia.NombreVendedor));
        var propId = System.Linq.Expressions.Expression.Property(parameter, nameof(MovimientoAgencia.IdentificacionVendedor));

        var expresionesOr = new List<System.Linq.Expressions.Expression>(nombresBusqueda.Count * 2);

        foreach (var nombre in nombresBusqueda)
        {
            var val = System.Linq.Expressions.Expression.Constant(nombre);

            var notNullNombre = System.Linq.Expressions.Expression.NotEqual(propNombre, System.Linq.Expressions.Expression.Constant(null, typeof(string)));
            var containsNombre = System.Linq.Expressions.Expression.Call(propNombre, containsMethod, val);
            var safeContainsNombre = System.Linq.Expressions.Expression.AndAlso(notNullNombre, containsNombre);

            var notNullId = System.Linq.Expressions.Expression.NotEqual(propId, System.Linq.Expressions.Expression.Constant(null, typeof(string)));
            var containsId = System.Linq.Expressions.Expression.Call(propId, containsMethod, val);
            var safeContainsId = System.Linq.Expressions.Expression.AndAlso(notNullId, containsId);

            expresionesOr.Add(System.Linq.Expressions.Expression.OrElse(safeContainsNombre, safeContainsId));
        }

        var combined = BalancearArbolOr(expresionesOr, 0, expresionesOr.Count - 1);

        if (combined != null)
        {
            var lambda = System.Linq.Expressions.Expression.Lambda<Func<MovimientoAgencia, bool>>(combined, parameter);
            return query.Where(lambda);
        }

        return query;
    }

    /// <summary>
    /// Construye un árbol balanceado de expresiones OR para evitar anidamiento profundo
    /// que causa StackOverflowException en EF Core al compilar el árbol.
    /// </summary>
    private static System.Linq.Expressions.Expression BalancearArbolOr(List<System.Linq.Expressions.Expression> expresiones, int inicio, int fin)
    {
        if (inicio == fin)
            return expresiones[inicio];

        if (inicio + 1 == fin)
            return System.Linq.Expressions.Expression.OrElse(expresiones[inicio], expresiones[fin]);

        int mitad = inicio + (fin - inicio) / 2;
        var izq = BalancearArbolOr(expresiones, inicio, mitad);
        var der = BalancearArbolOr(expresiones, mitad + 1, fin);

        return System.Linq.Expressions.Expression.OrElse(izq, der);
    }

    private static IQueryable<MovimientoAgencia> AplicarFiltrosDinamicosMovimientoAgencias(
        IQueryable<MovimientoAgencia> query,
        Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        return FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, filtrosDinamicos, ma => ma.IdJson, null);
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
}
