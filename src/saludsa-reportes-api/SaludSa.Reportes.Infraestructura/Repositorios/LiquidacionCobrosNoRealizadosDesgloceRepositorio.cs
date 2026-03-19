using Microsoft.EntityFrameworkCore;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Liquidación Cobros No Realizados Desglose (<c>sl_rp_liquidacion_cobros_no_realizados_desgloce</c>).
/// Consulta con SQL directo (<c>FromSqlRaw</c>): periodo = día 1 del mes de <c>FechaHasta</c> hasta <c>min(último día del mes, hoy)</c> inclusive;
/// <c>CMP_FECHA_A_PAGAR</c> en periodo; <c>CMP_FECHA_PAGADA</c> nula o fuera del periodo; agregación por mes de <c>FECHA_VIGENCIA</c> y <c>MES_LETRAS</c> como en el README.
/// Los filtros opcionales son condiciones <c>IN</c> con placeholders <c>{n}</c> de EF Core (parámetros enlazados), sin LINQ sobre la agregación.
/// </summary>
public class LiquidacionCobrosNoRealizadosDesgloceRepositorio : ILiquidacionCobrosNoRealizadosDesgloceRepositorio
{
    private const string MarcadorFiltrosDinamicos = "__FILTROS_DINAMICOS__";

    private const string SqlAgregadoBase = @"
SELECT
    MONTH(DAT.FECHA_VIGENCIA) AS Id,
    DAT.MES_LETRAS AS Fecha,
    COUNT(DAT.ID_CLIENTE_PLAN_PRODUCTO) AS Cantidad
FROM sl_rp_liquidacion_cobros_no_realizados_desgloce DAT
WHERE
    CAST(DAT.CMP_FECHA_A_PAGAR AS date) BETWEEN CAST({0} AS date) AND CAST({1} AS date)
    AND (
        DAT.CMP_FECHA_PAGADA IS NULL
        OR CAST(DAT.CMP_FECHA_PAGADA AS date) NOT BETWEEN CAST({0} AS date) AND CAST({1} AS date)
    )
    AND DAT.FECHA_VIGENCIA IS NOT NULL
    __FILTROS_DINAMICOS__
GROUP BY
    MONTH(DAT.FECHA_VIGENCIA),
    DAT.MES_LETRAS";

    private const string SqlConteoGrupos = @"
SELECT COUNT(0) AS [Value]
FROM (
    SELECT 1 AS X
    FROM sl_rp_liquidacion_cobros_no_realizados_desgloce DAT
    WHERE
        CAST(DAT.CMP_FECHA_A_PAGAR AS date) BETWEEN CAST({0} AS date) AND CAST({1} AS date)
        AND (
            DAT.CMP_FECHA_PAGADA IS NULL
            OR CAST(DAT.CMP_FECHA_PAGADA AS date) NOT BETWEEN CAST({0} AS date) AND CAST({1} AS date)
        )
        AND DAT.FECHA_VIGENCIA IS NOT NULL
        __FILTROS_DINAMICOS__
    GROUP BY
        MONTH(DAT.FECHA_VIGENCIA),
        DAT.MES_LETRAS
) Grupos";

    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el repositorio con la factoría de contexto y el logger.
    /// </summary>
    public LiquidacionCobrosNoRealizadosDesgloceRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<(List<LiquidacionCobrosNoRealizadosDesgloceItemDto> Datos, int TotalRegistros)> ConsultarCobrosNoRealizadosDesgloceAsync(
        LiquidacionTotalesCabeceraConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var (fechaInicio, fechaFin) = ObtenerRangoPeriodoMes(request);
            var (fragmentoSqlConteo, fragmentoSqlPaginado, parametrosFiltro) = ConstruirFiltrosParametrizados(request);
#pragma warning disable S2077 // Formato SQL dinámico seguro: placeholders {n} los enlaza EF Core como parámetros; fechas, OFFSET/FETCH e IN reciben valores tipados; nombres de columna fijos en código (sin entrada de usuario en el texto SQL).
            var sqlBase = SqlAgregadoBase.Replace(MarcadorFiltrosDinamicos, fragmentoSqlPaginado, StringComparison.Ordinal);
            var sqlCount = SqlConteoGrupos.Replace(MarcadorFiltrosDinamicos, fragmentoSqlConteo, StringComparison.Ordinal);
            var offset = (pagina - 1) * tamanoPagina;
            var sqlPaginado = sqlBase + @"
ORDER BY Id
OFFSET {2} ROWS FETCH NEXT {3} ROWS ONLY";

            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var parametrosConteo = UnirParametrosConsulta(fechaInicio, fechaFin, parametrosFiltro, paginacion: null);
            var totalRegistros = await context.Database
                .SqlQueryRaw<int>(sqlCount, parametrosConteo) // NOSONAR
                .FirstOrDefaultAsync(cancellationToken);

            var parametrosPagina = UnirParametrosConsulta(fechaInicio, fechaFin, parametrosFiltro, (offset, tamanoPagina));
            var filas = await context.Set<LiquidacionCobrosNoRealizadosDesgloseAgregadoRow>()
                .FromSqlRaw(sqlPaginado, parametrosPagina) // NOSONAR
                .AsNoTracking()
                .ToListAsync(cancellationToken);
#pragma warning restore S2077

            return (MapearFilas(filas), totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar liquidación cobros no realizados desglose", ex);
            throw new ErrorOperacionException("Error al consultar liquidación cobros no realizados desglose", ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<LiquidacionCobrosNoRealizadosDesgloceItemDto>> ConsultarCobrosNoRealizadosDesgloceParaExportarAsync(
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
            var (fechaInicio, fechaFin) = ObtenerRangoPeriodoMes(consultaRequest);
            var (fragmentoSql, _, parametrosFiltro) = ConstruirFiltrosParametrizados(consultaRequest);
#pragma warning disable S2077 // Formato SQL dinámico seguro: placeholders {n} enlazados por EF Core; valores tipados; columnas fijas en código.
            var sqlBase = SqlAgregadoBase.Replace(MarcadorFiltrosDinamicos, fragmentoSql, StringComparison.Ordinal);
            var sqlOrdenado = sqlBase + @"
ORDER BY Id";

            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var parametrosExportar = UnirParametrosConsulta(fechaInicio, fechaFin, parametrosFiltro, paginacion: null);
            var filas = await context.Set<LiquidacionCobrosNoRealizadosDesgloseAgregadoRow>()
                .FromSqlRaw(sqlOrdenado, parametrosExportar) // NOSONAR
                .AsNoTracking()
                .ToListAsync(cancellationToken);
#pragma warning restore S2077

            return MapearFilas(filas);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al exportar liquidación cobros no realizados desglose", ex);
            throw new ErrorOperacionException("Error al exportar liquidación cobros no realizados desglose", ex);
        }
    }

    private static (DateTime FechaInicio, DateTime FechaFin) ObtenerRangoPeriodoMes(LiquidacionTotalesCabeceraConsultaRequest request)
    {
        var fechaHasta = Formato.StringToDateTime(request.FechaHasta)
            ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");
        var fechaReferencia = request.FechaHasta.Trim().Length == 10 ? fechaHasta.Date : fechaHasta;

        var fechaInicio = new DateTime(fechaReferencia.Year, fechaReferencia.Month, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var ultimoDiaDelMes = fechaInicio.AddMonths(1).AddDays(-1).Date;
        var hoy = DateTime.Today;
        var fechaFin = ultimoDiaDelMes > hoy ? hoy : ultimoDiaDelMes;
        return (fechaInicio, fechaFin);
    }

    /// <summary>
    /// Construye fragmentos <c>IN</c> con placeholders indexados de EF Core y un único arreglo de valores
    /// (las fechas y la paginación se anteponen al arreglo de parámetros al ejecutar la consulta).
    /// </summary>
    /// <returns>
    /// Fragmento para conteo (placeholders desde el índice 2 tras <c>{0}</c>/<c>{1}</c> fechas);
    /// fragmento para consulta paginada (desde el índice 4 tras fechas y <c>OFFSET</c>/<c>FETCH</c>);
    /// parámetros de filtro en orden de aparición.
    /// </returns>
    private static (string FragmentoSqlConteo, string FragmentoSqlPaginado, object[] ParametrosFiltro) ConstruirFiltrosParametrizados(
        LiquidacionTotalesCabeceraConsultaRequest request)
    {
        var segmentos = new List<(string Columna, List<object> Valores)>();

        var idsProductos = ParsearIdsInt(request.Productos);
        if (idsProductos.Count > 0)
            segmentos.Add(("DAT.ID_PRODUCTO", idsProductos.Cast<object>().ToList()));

        var idsPlanes = ParsearIdsInt(request.Planes);
        if (idsPlanes.Count > 0)
            segmentos.Add(("DAT.ID_PLAN_PRODUCTO", idsPlanes.Cast<object>().ToList()));

        var idsSponsors = ParsearIdsShort(request.Sponsors);
        if (idsSponsors.Count > 0)
            segmentos.Add(("DAT.ID_EMPRESA", idsSponsors.Cast<object>().ToList()));

        var idsGrupoProducto = ParsearIdsShort(request.GrupoProducto);
        if (idsGrupoProducto.Count > 0)
            segmentos.Add(("DAT.ID_GRUPO_PRODUCTO", idsGrupoProducto.Cast<object>().ToList()));

        if (segmentos.Count == 0)
            return (string.Empty, string.Empty, Array.Empty<object>());

        var parametrosFiltro = segmentos.SelectMany(s => s.Valores).ToArray();

        string FragmentoDesdeIndice(int indiceInicio)
        {
            var condiciones = new List<string>();
            var indice = indiceInicio;
            foreach (var (columna, valores) in segmentos)
            {
                var placeholders = string.Join(", ", Enumerable.Range(indice, valores.Count).Select(i => $"{{{i}}}"));
                condiciones.Add($"AND {columna} IN ({placeholders})");
                indice += valores.Count;
            }

            return Environment.NewLine + string.Join(Environment.NewLine, condiciones);
        }

        return (FragmentoDesdeIndice(2), FragmentoDesdeIndice(4), parametrosFiltro);
    }

    private static object[] UnirParametrosConsulta(
        DateTime fechaInicio,
        DateTime fechaFin,
        object[] parametrosFiltro,
        (int Offset, int TamanoPagina)? paginacion)
    {
        var lista = new List<object> { fechaInicio, fechaFin };
        if (paginacion is { } p)
        {
            lista.Add(p.Offset);
            lista.Add(p.TamanoPagina);
        }

        lista.AddRange(parametrosFiltro);
        return lista.ToArray();
    }

    private static List<LiquidacionCobrosNoRealizadosDesgloceItemDto> MapearFilas(
        List<LiquidacionCobrosNoRealizadosDesgloseAgregadoRow> filas)
    {
        return filas
            .Select(x => new LiquidacionCobrosNoRealizadosDesgloceItemDto
            {
                Anio = null,
                Id = x.Id,
                Fecha = x.Fecha,
                Cantidad = x.Cantidad
            })
            .ToList();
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
}
