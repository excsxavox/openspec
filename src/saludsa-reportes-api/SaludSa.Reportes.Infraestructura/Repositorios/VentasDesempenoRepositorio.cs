using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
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
/// Implementación del repositorio de ventas y desempeño usando el SQL VEP
/// (tablas sl_rp_vep_ventas_base, sl_rp_vep_primer_pago, sl_rp_vep_anuladas).
/// Reutiliza FechaHelper / ObtenerFechasConsulta para inicio del día (desde) y fin del día / inicio del siguiente (hasta).
/// </summary>
public class VentasDesempenoRepositorio : IVentasDesempenoRepositorio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>Timeout en segundos para la consulta de exportación (consulta puede ser pesada).</summary>
    private const int ExportacionCommandTimeoutSegundos = 180;

    public VentasDesempenoRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<ReporteVentasDesempenoFiltrosDto> ObtenerFiltrosAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var sponsors = new List<SponsorFiltroDto>();
            var tiposProducto = new List<TipoProductoFiltroDto>();
            var productos = new List<ProductoFiltroDto>();
            var planes = new List<PlanFiltroDto>();

            // Zonificaciones - Por ahora vacío, se debe obtener de forma dinámica según sponsor
            var zonificaciones = new List<ZonificacionFiltroDto>();

            return new ReporteVentasDesempenoFiltrosDto(
                Sponsors: sponsors,
                TiposProducto: tiposProducto,
                Productos: productos,
                Planes: planes,
                Zonificaciones: zonificaciones
            );
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener filtros de ventas y desempeño", ex);
            throw new InvalidOperationException("Error al obtener filtros de ventas y desempeño. Ver excepción interna para más detalles.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<(List<ReporteVentasDesempenoItemDto> Datos, int TotalRegistros)> ConsultarVentasDesempenoAsync(
        ReporteVentasDesempenoConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var (fechaDesde, fechaHastaExclusiva) = ObtenerFechasConsulta(request);
            var filtros = new VentasDesempenoFiltrosConsulta(
                fechaDesde, fechaHastaExclusiva,
                ParsearIdsInt(request.Planes), ParsearIdsInt(request.Sponsors),
                ParsearIdsInt(request.Vendedores), ParsearIdsInt(request.Productos),
                VentasDesempenoSqlBuilder.ObtenerPatronesIdJson(request));

            var (sqlConteo, parametrosConteo) = VentasDesempenoSqlBuilder.ConstruirConsultaConteo(filtros);

            var totalRegistros = await EjecutarEscalarIntAsync(context, sqlConteo, parametrosConteo, null, cancellationToken);

            var offset = (pagina - 1) * tamanoPagina;
            var (sqlDatos, parametrosDatos) = VentasDesempenoSqlBuilder.ConstruirConsultaPaginada(
                filtros, offset, tamanoPagina);

            var filas = await EjecutarReaderVentasDesempenoAsync(context, sqlDatos, parametrosDatos, null, cancellationToken);

            var datos = filas.Select(MapearFilaSqlADto).ToList();
            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar ventas y desempeño", ex);
            throw new InvalidOperationException("Error al consultar ventas y desempeño. Ver excepción interna para más detalles.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<ReporteVentasDesempenoItemDto>> ConsultarVentasDesempenoParaExportarAsync(
        ReporteVentasDesempenoExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
            context.Database.SetCommandTimeout(TimeSpan.FromSeconds(ExportacionCommandTimeoutSegundos));

            var consultaRequest = new ReporteVentasDesempenoConsultaRequest(
                FechaHasta: request.FechaHasta,
                FechaDesde: request.FechaDesde,
                Productos: request.Productos,
                Planes: request.Planes,
                Sponsors: request.Sponsors,
                Vendedores: request.Vendedores,
                GruposProducto: request.GruposProducto,
                Zonificaciones: request.Zonificaciones,
                SeleccionadoTodos: request.SeleccionadoTodos
            )
            {
                FiltrosDinamicos = request.FiltrosDinamicos
            };

            var (fechaDesde, fechaHastaExclusiva) = ObtenerFechasConsulta(consultaRequest);
            var filtros = new VentasDesempenoFiltrosConsulta(
                fechaDesde, fechaHastaExclusiva,
                ParsearIdsInt(consultaRequest.Planes), ParsearIdsInt(consultaRequest.Sponsors),
                ParsearIdsInt(consultaRequest.Vendedores), ParsearIdsInt(consultaRequest.Productos),
                VentasDesempenoSqlBuilder.ObtenerPatronesIdJson(consultaRequest));

            var (sql, parametros) = VentasDesempenoSqlBuilder.ConstruirConsultaExportacion(filtros);

            var filas = await EjecutarReaderVentasDesempenoAsync(
                context, sql, parametros, ExportacionCommandTimeoutSegundos, cancellationToken);

            return filas.Select(MapearFilaSqlADto).ToList();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar ventas y desempeño para exportar", ex);
            throw new InvalidOperationException("Error al consultar ventas y desempeño para exportar. Ver excepción interna para más detalles.", ex);
        }
    }

    /// <summary>
    /// Obtiene las fechas parseadas desde el request: desde = inicio del día, hasta = fin del día o inicio del siguiente (reutiliza lógica existente).
    /// </summary>
    private static (DateTime? fechaDesde, DateTime fechaHastaExclusiva) ObtenerFechasConsulta(
        ReporteVentasDesempenoConsultaRequest request)
    {
        DateTime? fechaDesde = null;
        if (!string.IsNullOrWhiteSpace(request.FechaDesde))
        {
            var fechaDesdeTemp = Formato.StringToDateTime(request.FechaDesde)
                ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.");
            fechaDesde = request.FechaDesde!.Trim().Length == 10 ? fechaDesdeTemp.Date : fechaDesdeTemp;
        }

        var fechaHasta = Formato.StringToDateTime(request.FechaHasta)
            ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");
        var fechaHastaAjustada = request.FechaHasta.Trim().Length == 10
            ? fechaHasta.Date.AddDays(1).AddSeconds(-1)
            : fechaHasta;
        var fechaHastaExclusiva = FechaHelper.CalcularFechaHastaExclusiva(fechaHastaAjustada);

        return (fechaDesde, fechaHastaExclusiva);
    }

    private static ReporteVentasDesempenoItemDto MapearFilaSqlADto(VentasDesempenoFilaSql fila)
    {
        var camposDinamicos = DescripcionJsonHelper.ParsearCamposDinamicos(fila.DescripcionJson);
        return new ReporteVentasDesempenoItemDto
        {
            DescripcionJson = fila.DescripcionJson,
            CamposDinamicos = camposDinamicos,
            IdentificacionVendedor = fila.IdentificacionVendedor ?? string.Empty,
            NombreVendedor = fila.NombreVendedor ?? string.Empty,
            CargoVendedor = fila.CargoVendedor ?? string.Empty,
            Vendidos = fila.TotalVendidas,
            Cobrados = fila.TotalCobradas,
            NoCobrados = fila.TotalNoCobradas,
            Anulados = fila.TotalAnuladas,
            CobrosPeriodosAnteriores = fila.TotalMesAnt
        };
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

    /// <summary>
    /// Ejecuta SQL que devuelve un escalar (ej. COUNT) usando la conexión del contexto, sin composición EF.
    /// </summary>
    private static async Task<int> EjecutarEscalarIntAsync(
        ReportesDbContext context,
        string sql,
        object[] parametros,
        int? commandTimeoutSegundos,
        CancellationToken cancellationToken)
    {
        var conn = context.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await conn.OpenAsync(cancellationToken);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        if (commandTimeoutSegundos.HasValue)
            cmd.CommandTimeout = commandTimeoutSegundos.Value;
        AgregarParametros(cmd, parametros);

        var result = await cmd.ExecuteScalarAsync(cancellationToken);
        return result == null || result == DBNull.Value ? 0 : Convert.ToInt32(result);
    }

    /// <summary>
    /// Ejecuta SQL que devuelve filas del reporte ventas/desempeño y las mapea a VentasDesempenoFilaSql.
    /// </summary>
    private static async Task<List<VentasDesempenoFilaSql>> EjecutarReaderVentasDesempenoAsync(
        ReportesDbContext context,
        string sql,
        object[] parametros,
        int? commandTimeoutSegundos,
        CancellationToken cancellationToken)
    {
        var conn = context.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await conn.OpenAsync(cancellationToken);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        if (commandTimeoutSegundos.HasValue)
            cmd.CommandTimeout = commandTimeoutSegundos.Value;
        AgregarParametros(cmd, parametros);

        var lista = new List<VentasDesempenoFilaSql>();
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        var ordSucursal = reader.GetOrdinal("SUCURSAL");
        var ordIdentificacionVendedor = reader.GetOrdinal("IDENTIFICACION_VENDEDOR");
        var ordNombreVendedor = reader.GetOrdinal("NOMBRE_VENDEDOR");
        var ordCargoVendedor = reader.GetOrdinal("CARGO_VENDEDOR");
        var ordTotalVendidas = reader.GetOrdinal("TOTAL_VENDIDAS");
        var ordTotalCobradas = reader.GetOrdinal("TOTAL_COBRADAS");
        var ordTotalNoCobradas = reader.GetOrdinal("TOTAL_NO_COBRADAS");
        var ordTotalAnuladas = reader.GetOrdinal("TOTAL_ANULADAS");
        var ordTotalMesAnt = reader.GetOrdinal("TOTAL_MES_ANT");
        var ordIdVendedor = reader.GetOrdinal("ID_VENDEDOR");
        var ordIdSucursal = reader.GetOrdinal("ID_SUCURSAL");
        var ordIdJson = reader.GetOrdinal("ID_JSON");
        var ordDescripcionJson = reader.GetOrdinal("DESCRIPCION_JSON");
        while (await reader.ReadAsync(cancellationToken))
        {
            lista.Add(new VentasDesempenoFilaSql
            {
                Sucursal = await reader.IsDBNullAsync(ordSucursal, cancellationToken) ? null : reader.GetString(ordSucursal),
                IdentificacionVendedor = await reader.IsDBNullAsync(ordIdentificacionVendedor, cancellationToken) ? null : reader.GetString(ordIdentificacionVendedor),
                NombreVendedor = await reader.IsDBNullAsync(ordNombreVendedor, cancellationToken) ? null : reader.GetString(ordNombreVendedor),
                CargoVendedor = await reader.IsDBNullAsync(ordCargoVendedor, cancellationToken) ? null : reader.GetString(ordCargoVendedor),
                TotalVendidas = LeerInt32(reader, ordTotalVendidas),
                TotalCobradas = LeerInt32(reader, ordTotalCobradas),
                TotalNoCobradas = LeerInt32(reader, ordTotalNoCobradas),
                TotalAnuladas = LeerInt32(reader, ordTotalAnuladas),
                TotalMesAnt = LeerInt32(reader, ordTotalMesAnt),
                IdVendedor = LeerInt32Nullable(reader, ordIdVendedor),
                IdSucursal = LeerInt32Nullable(reader, ordIdSucursal),
                IdJson = await reader.IsDBNullAsync(ordIdJson, cancellationToken) ? null : reader.GetString(ordIdJson),
                DescripcionJson = await reader.IsDBNullAsync(ordDescripcionJson, cancellationToken) ? null : reader.GetString(ordDescripcionJson)
            });
        }

        return lista;
    }

    /// <summary>
    /// Lee un entero de la columna admitiendo Int16 o Int32 (Fabric puede devolver smallint).
    /// </summary>
    private static int LeerInt32(DbDataReader reader, int ordinal)
    {
        if (reader.IsDBNull(ordinal)) return 0;
        var value = reader.GetValue(ordinal);
        return Convert.ToInt32(value);
    }

    /// <summary>
    /// Lee un entero nullable de la columna admitiendo Int16 o Int32.
    /// </summary>
    private static int? LeerInt32Nullable(DbDataReader reader, int ordinal)
    {
        if (reader.IsDBNull(ordinal)) return null;
        var value = reader.GetValue(ordinal);
        return Convert.ToInt32(value);
    }

    private static void AgregarParametros(DbCommand cmd, object[] parametros)
    {
        if (parametros == null) return;
        for (var i = 0; i < parametros.Length; i++)
        {
            var p = cmd.CreateParameter();
            p.ParameterName = "@p" + i;
            p.Value = parametros[i] ?? DBNull.Value;
            cmd.Parameters.Add(p);
        }
    }
}
