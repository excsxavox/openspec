using Microsoft.EntityFrameworkCore;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Repositorio del reporte de componentes de tarifa y primas. SQL alineado al query de negocio (CTE agregado_detallado, prima_total, prima_neta, impuestos; join plan_detalle por tarifa).
/// Fechas vía parámetros; listas del request en <c>__FILTROS_DINAMICOS__</c>.
/// </summary>
public class TarifaPlanProductoComponentesPrimasRepositorio : ITarifaPlanProductoComponentesPrimasRepositorio
{
    private const string MarcadorFiltrosDinamicos = "__FILTROS_DINAMICOS__";

    /// <summary>
    /// Sustituido en tiempo de ejecución por <c>[nombre_bd].[dbo].</c>; si la opción Fabric está vacía, se usa <c>LAKEHOUSE_NEXSA</c> (alineado con la factoría de <c>ReportesDbContext</c>).
    /// </summary>
    private const string MarcadorPrefijoBaseDatosLakehouse = "__PREFIJO_BASE_DATOS_LAKEHOUSE__";

    private const string SqlConsulta = @"
WITH agregado_detallado AS (
    SELECT
          EMP.CMP_NOMBRE_EMPRESA AS NOMBRE_EMPRESA_COMPONENTE
        , CTAR.CMP_COMPONENTE_TARIFA
        , SUM(CASE WHEN PC.ID_ESTADO_DE_PAGO IN (6, 64) THEN CTAR.CMP_MONTO ELSE 0 END) AS DEBE_HABER
        , SUM(CASE WHEN PC.ID_ESTADO_DE_PAGO = 6 THEN CTAR.CMP_MONTO ELSE 0 END) AS DEBE
        , SUM(CASE WHEN PC.ID_ESTADO_DE_PAGO = 64 THEN CTAR.CMP_MONTO ELSE 0 END) AS HABER
        , CTAR.CMP_PORCENTAJE
        , CTAR.CMP_ES_PRINCIPAL
        , PD.ID_PLAN_PRODUCTO
        , TV.[cmp_plan_producto] AS CMP_PLAN_PRODUCTO
        , CTAR.ID_COMPONENTE_TARIFA_PADRE
        , COUNT(CTAR.CMP_MONTO) AS CANTIDAD_CUOTAS
        , TV.[ID_PRODUCTO] AS ID_PRODUCTO
        , TV.[ID_GRUPO_PRODUCTO] AS ID_GRUPO_PRODUCTO
    FROM sl_rp_tarifas_plan_producto TV
    INNER JOIN __PREFIJO_BASE_DATOS_LAKEHOUSE__sl_asb_componente_tarifa CTAR ON TV.[id_tarifa] = CTAR.ID_TARIFA
    INNER JOIN __PREFIJO_BASE_DATOS_LAKEHOUSE__sl_asb_empresa EMP ON CTAR.ID_EMPRESA = EMP.ID_EMPRESA
    INNER JOIN __PREFIJO_BASE_DATOS_LAKEHOUSE__sl_asb_plan_detalle PD ON TV.[id_tarifa] = PD.ID_TARIFA
    INNER JOIN __PREFIJO_BASE_DATOS_LAKEHOUSE__sl_asb_cliente_plan_producto CPP ON PD.ID_PLAN_DETALLE = CPP.ID_PLAN_DETALLE
    INNER JOIN __PREFIJO_BASE_DATOS_LAKEHOUSE__sl_svo_pago_cuota PC ON CPP.ID_CLIENTE_PLAN_PRODUCTO = PC.ID_CLIENTE_PLAN_PRODUCTO
    WHERE PC.CMP_FECHA_PAGADA >= {0} AND PC.CMP_FECHA_PAGADA < {1}
      AND PC.ID_ESTADO_DE_PAGO IN (6, 64)
      AND PC.CMP_MONTO > 0
      AND CTAR.ID_ESTADO_CAMPO = 1
      __FILTROS_DINAMICOS__
    GROUP BY
        EMP.CMP_NOMBRE_EMPRESA
      , CTAR.CMP_COMPONENTE_TARIFA
      , CTAR.CMP_PORCENTAJE
      , CTAR.CMP_ES_PRINCIPAL
      , PD.ID_PLAN_PRODUCTO
      , TV.[cmp_plan_producto]
      , CTAR.ID_COMPONENTE_TARIFA_PADRE
      , TV.[ID_PRODUCTO]
      , TV.[ID_GRUPO_PRODUCTO]
),
prima_total AS (
   SELECT SUM(DEBE - HABER) AS PRIMA_TOTAL FROM agregado_detallado
),
prima_neta AS (
   SELECT SUM(DEBE - HABER) AS PRIMA_NETA FROM agregado_detallado
   WHERE CMP_ES_PRINCIPAL = 0
),
impuestos AS (
   SELECT SUM(DEBE - HABER) AS IMPT FROM agregado_detallado
   WHERE CMP_ES_PRINCIPAL = 1
)
SELECT
    ad.NOMBRE_EMPRESA_COMPONENTE,
    ad.CMP_COMPONENTE_TARIFA,
    CASE
        WHEN ad.CMP_ES_PRINCIPAL = 0 AND ad.ID_COMPONENTE_TARIFA_PADRE > 0
            THEN ((SUM(ad.DEBE) - SUM(ad.HABER)) / pn.PRIMA_NETA) * 100
        WHEN ad.CMP_ES_PRINCIPAL = 1 AND ad.ID_COMPONENTE_TARIFA_PADRE > 0
            THEN ((SUM(ad.DEBE) - SUM(ad.HABER)) / pt.PRIMA_TOTAL) * 100
        ELSE MAX(ad.CMP_PORCENTAJE)
    END AS CMP_PORCENTAJE,
    SUM(ad.DEBE) AS TOTAL_DEBE,
    SUM(ad.HABER) AS TOTAL_HABER,
    SUM(ad.DEBE) - SUM(ad.HABER) AS TOTAL,
    ad.CMP_ES_PRINCIPAL,
    pt.PRIMA_TOTAL,
    pn.PRIMA_NETA
FROM agregado_detallado ad
CROSS JOIN prima_total pt
CROSS JOIN prima_neta pn
GROUP BY
    ad.NOMBRE_EMPRESA_COMPONENTE,
    ad.CMP_COMPONENTE_TARIFA,
    ad.CMP_ES_PRINCIPAL,
    pt.PRIMA_TOTAL,
    pn.PRIMA_NETA,
    ad.ID_COMPONENTE_TARIFA_PADRE
ORDER BY ad.CMP_ES_PRINCIPAL DESC";

    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly FabricConnectionOptions _opcionesConexionFabric;

    /// <summary>
    /// Inicializa el repositorio con la factoría de contexto, el logger y las opciones de Fabric (prefijo de BD para tablas ASB).
    /// </summary>
    public TarifaPlanProductoComponentesPrimasRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid,
        FabricConnectionOptions opcionesConexionFabric)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _opcionesConexionFabric = opcionesConexionFabric ?? throw new ArgumentNullException(nameof(opcionesConexionFabric));
    }

    /// <inheritdoc />
    public async Task<(List<TarifaPlanProductoComponentesPrimasItemDto> Datos, int TotalRegistros)> ConsultarAsync(
        LiquidacionTotalesCabeceraConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var listaCompleta = await ObtenerListaAsync(request, cancellationToken);
            var totalRegistros = listaCompleta.Count;
            var offset = (pagina - 1) * tamanoPagina;
            var datos = listaCompleta.Skip(offset).Take(tamanoPagina).ToList();
            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar tarifa plan producto componentes primas", ex);
            throw new ErrorOperacionException("Error al consultar tarifa plan producto componentes primas", ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<TarifaPlanProductoComponentesPrimasItemDto>> ConsultarParaExportarAsync(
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
            return await ObtenerListaAsync(consultaRequest, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al exportar tarifa plan producto componentes primas", ex);
            throw new ErrorOperacionException("Error al exportar tarifa plan producto componentes primas", ex);
        }
    }

    private async Task<List<TarifaPlanProductoComponentesPrimasItemDto>> ObtenerListaAsync(
        LiquidacionTotalesCabeceraConsultaRequest request,
        CancellationToken cancellationToken)
    {
        var (fechaInicio, fechaFinExclusivo) = ObtenerRangoFechaPagada(request);
        var sql = ConstruirTextoSqlConsulta(request);

        await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var filas = await context.Set<TarifaPlanProductoComponentesPrimasRow>()
            .FromSqlRaw(sql, fechaInicio, fechaFinExclusivo)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return filas.Select(MapearFila).ToList();
    }

    private string ConstruirTextoSqlConsulta(LiquidacionTotalesCabeceraConsultaRequest request)
    {
        var prefijo = ObtenerPrefijoCalificadoLakehouse(_opcionesConexionFabric.DatabaseLakehouseNexsa);
        return SqlConsulta
            .Replace(MarcadorPrefijoBaseDatosLakehouse, prefijo, StringComparison.Ordinal)
            .Replace(MarcadorFiltrosDinamicos, ConstruirFiltrosDinamicos(request), StringComparison.Ordinal);
    }

    /// <summary>
    /// Prefijo calificado <c>[bd].[dbo].</c> para tablas ASB; si el nombre configurado es vacío, por defecto <c>LAKEHOUSE_NEXSA</c> (mismo criterio que el interceptor de tablas cross-database).
    /// </summary>
    private static string ObtenerPrefijoCalificadoLakehouse(string? nombreBaseDatosLakehouseNexsa)
    {
        var nombre = string.IsNullOrWhiteSpace(nombreBaseDatosLakehouseNexsa)
            ? "LAKEHOUSE_NEXSA"
            : nombreBaseDatosLakehouseNexsa.Trim();
        var escapado = nombre.Replace("]", "]]", StringComparison.Ordinal);
        const int longitudPrefijoCorchete = 1;
        const int longitudSufijoCalificado = 8; // "].[dbo]."
        return string.Create(
            longitudPrefijoCorchete + escapado.Length + longitudSufijoCalificado,
            escapado,
            static (destino, nombreEscapado) =>
            {
                destino[0] = '[';
                nombreEscapado.AsSpan().CopyTo(destino.Slice(1, nombreEscapado.Length));
                "].[dbo].".AsSpan().CopyTo(destino.Slice(1 + nombreEscapado.Length));
            });
    }

    private static (DateTime FechaInicio, DateTime FechaFinExclusivo) ObtenerRangoFechaPagada(
        LiquidacionTotalesCabeceraConsultaRequest request)
    {
        var (fechaDesdeOpt, fechaHastaDt) = FechaHelper.ConvertirYValidarFechas(request.FechaDesde, request.FechaHasta);
        if (fechaDesdeOpt.HasValue)
            return (fechaDesdeOpt.Value.Date, FechaHelper.ObtenerLimiteExclusivoFinDiaFechaHasta(fechaHastaDt));

        var inicioMes = new DateTime(fechaHastaDt.Year, fechaHastaDt.Month, 1, 0, 0, 0, DateTimeKind.Unspecified);
        return (inicioMes, inicioMes.AddMonths(1));
    }

    private static string ConstruirFiltrosDinamicos(LiquidacionTotalesCabeceraConsultaRequest request)
    {
        var condiciones = new List<string>();
        var idsPlanes = ParsearIdsEnteros(request.Planes);
        if (idsPlanes.Count > 0)
            condiciones.Add($"TV.[id_plan_producto] IN ({string.Join(",", idsPlanes)})");

        var idsSponsors = ParsearIdsShort(request.Sponsors);
        if (idsSponsors.Count > 0)
            condiciones.Add($"TV.[ID_SPONSOR] IN ({string.Join(",", idsSponsors)})");

        var idsProductos = ParsearIdsEnteros(request.Productos);
        if (idsProductos.Count > 0)
            condiciones.Add($"TV.[ID_PRODUCTO] IN ({string.Join(",", idsProductos)})");

        var idsGrupoProducto = ParsearIdsEnteros(request.GrupoProducto);
        if (idsGrupoProducto.Count > 0)
            condiciones.Add($"TV.[ID_GRUPO_PRODUCTO] IN ({string.Join(",", idsGrupoProducto)})");

        return condiciones.Count == 0 ? string.Empty : " AND " + string.Join(" AND ", condiciones);
    }

    private static List<int> ParsearIdsEnteros(List<string>? valores)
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

    private static TarifaPlanProductoComponentesPrimasItemDto MapearFila(TarifaPlanProductoComponentesPrimasRow r)
    {
        return new TarifaPlanProductoComponentesPrimasItemDto
        {
            NombreEmpresaComponente = r.NombreEmpresaComponente,
            CmpComponenteTarifa = r.CmpComponenteTarifa,
            CmpPorcentaje = r.CmpPorcentaje,
            TotalDebe = r.TotalDebe,
            TotalHaber = r.TotalHaber,
            Total = r.Total,
            CmpEsPrincipal = r.CmpEsPrincipal,
            PrimaTotal = r.PrimaTotal,
            PrimaNeta = r.PrimaNeta
        };
    }
}
