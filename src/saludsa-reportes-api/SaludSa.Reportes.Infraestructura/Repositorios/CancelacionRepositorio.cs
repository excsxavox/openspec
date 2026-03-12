using System.Data;
using System.Data.Common;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Aplicacion.Puertos;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Helpers;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de cancelaciones usando sl_rp_cancelaciones_automaticas y sl_rp_cancelaciones_retenidas.
/// </summary>
public class CancelacionRepositorio : ICancelacionRepositorio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IMapper _mapper;
    private readonly IResolverNombresPlanesServicio _resolverNombresPlanes;

    /// <summary>
    /// Inicializa el repositorio con la factoría de contexto, logger, mapper y resolver de nombres de planes.
    /// </summary>
    public CancelacionRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid,
        IMapper mapper,
        IResolverNombresPlanesServicio resolverNombresPlanes)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        _resolverNombresPlanes = resolverNombresPlanes ?? throw new ArgumentNullException(nameof(resolverNombresPlanes));
    }

    /// <summary>
    /// Consulta cancelaciones con los filtros especificados y paginación.
    /// </summary>
    public async Task<(List<ReporteCancelacionesItemDto> Datos, int TotalRegistros)> ConsultarCancelacionesAsync(
        ReporteCancelacionesFiltrosRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var filtros = ConstruirFiltrosConsulta(request);
            var (sqlConteo, parametrosConteo) = CancelacionesSqlBuilder.ConstruirConsultaConteo(filtros);

            var totalRegistros = await EjecutarEscalarIntAsync(context, sqlConteo, parametrosConteo, cancellationToken);

            var offset = (pagina - 1) * tamanoPagina;
            var (sqlDatos, parametrosDatos) = CancelacionesSqlBuilder.ConstruirConsultaPaginada(filtros, offset, tamanoPagina);

            var filas = await EjecutarReaderCancelacionesAsync(context, sqlDatos, parametrosDatos, cancellationToken);

            var datos = _mapper.Map<List<ReporteCancelacionesItemDto>>(filas);
            await CompletarPlanCuandoVacioAsync(datos, cancellationToken);

            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar cancelaciones",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    /// <summary>
    /// Consulta todas las cancelaciones que coinciden con los filtros, sin paginación, para exportación.
    /// </summary>
    public async Task<List<ReporteCancelacionesItemDto>> ConsultarCancelacionesParaExportarAsync(
        ReporteCancelacionesFiltrosRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var filtros = ConstruirFiltrosConsulta(request);
            var (sql, parametros) = CancelacionesSqlBuilder.ConstruirConsultaExportacion(filtros);

            var filas = await EjecutarReaderCancelacionesAsync(context, sql, parametros, cancellationToken);

            var datos = _mapper.Map<List<ReporteCancelacionesItemDto>>(filas);
            await CompletarPlanCuandoVacioAsync(datos, cancellationToken);

            return datos;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar cancelaciones para exportar",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    /// <summary>
    /// Construye los filtros de consulta a partir del request.
    /// </summary>
    private static CancelacionesFiltrosConsulta ConstruirFiltrosConsulta(ReporteCancelacionesFiltrosRequest request)
    {
        DateTime? fechaDesde = null;
        if (!string.IsNullOrWhiteSpace(request.FechaDesde))
        {
            fechaDesde = Formato.StringToDateTime(request.FechaDesde)
                ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.");
        }

        var fechaHasta = Formato.StringToDateTime(request.FechaHasta)
            ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");

        var fechaHastaExclusiva = FechaHelper.CalcularFechaHastaExclusiva(fechaHasta);

        return new CancelacionesFiltrosConsulta(
            fechaDesde,
            fechaHastaExclusiva,
            ParsearIdsShort(request.GruposProducto),
            ParsearIdsInt(request.Productos),
            ParsearIdsInt(request.Planes),
            ParsearIdsShort(request.Sponsors),
            ParsearIdsShort(request.Vendedores),
            request.TipoCancelacion,
            request.TipoReporte,
            CancelacionesSqlBuilder.ObtenerPatronesIdJson(request.FiltrosDinamicos));
    }

    /// <summary>
    /// Completa CmpPlanProducto cuando viene vacío resolviendo el nombre desde IdPlanProducto.
    /// </summary>
    private async Task CompletarPlanCuandoVacioAsync(
        List<ReporteCancelacionesItemDto> datos,
        CancellationToken cancellationToken)
    {
        if (datos == null || datos.Count == 0)
            return;

        var idsAResolver = datos
            .Where(d => string.IsNullOrWhiteSpace(d.CmpPlanProducto) && d.IdPlanProducto.HasValue)
            .Select(d => d.IdPlanProducto!.Value)
            .Distinct()
            .ToList();

        if (idsAResolver.Count == 0)
            return;

        var dictNombres = await _resolverNombresPlanes.ObtenerNombresPlanesPorIdAsync(idsAResolver, cancellationToken);

        foreach (var item in datos)
        {
            if (string.IsNullOrWhiteSpace(item.CmpPlanProducto) && item.IdPlanProducto.HasValue &&
                dictNombres.TryGetValue(item.IdPlanProducto.Value, out var nombre))
            {
                item.CmpPlanProducto = nombre;
            }
        }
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

    private static async Task<int> EjecutarEscalarIntAsync(
        ReportesDbContext context,
        string sql,
        object[] parametros,
        CancellationToken cancellationToken)
    {
        var conn = context.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await conn.OpenAsync(cancellationToken);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        AgregarParametros(cmd, parametros);

        var result = await cmd.ExecuteScalarAsync(cancellationToken);
        return result == null || result == DBNull.Value ? 0 : Convert.ToInt32(result);
    }

    private static async Task<List<CancelacionVistaRow>> EjecutarReaderCancelacionesAsync(
        ReportesDbContext context,
        string sql,
        object[] parametros,
        CancellationToken cancellationToken)
    {
        var conn = context.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await conn.OpenAsync(cancellationToken);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        AgregarParametros(cmd, parametros);

        var lista = new List<CancelacionVistaRow>();
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);

        var ordIdSponsor = reader.GetOrdinal("ID_SPONSOR");
        var ordSponsor = reader.GetOrdinal("SPONSOR");
        var ordIdVendedor = reader.GetOrdinal("ID_VENDEDOR");
        var ordIdentificacionVendedor = reader.GetOrdinal("IDENTIFICACION_VENDEDOR");
        var ordNombreVendedor = reader.GetOrdinal("NOMBRE_VENDEDOR");
        var ordIdCliente = reader.GetOrdinal("ID_CLIENTE");
        var ordIdentificacionTitular = reader.GetOrdinal("IDENTIFICACION_TITULAR");
        var ordNombreTitular = reader.GetOrdinal("NOMBRE_TITULAR");
        var ordNumeroCertificado = reader.GetOrdinal("NUMERO_CERTIFICADO");
        var ordFechaVenta = reader.GetOrdinal("FECHA_VENTA");
        var ordFechaCoberturaDesde = reader.GetOrdinal("FECHA_COBERTURA_DESDE");
        var ordFechaCoberturaHasta = reader.GetOrdinal("FECHA_COBERTURA_HASTA");
        var ordFechaRegistro = reader.GetOrdinal("FECHA_REGISTRO");
        var ordEstado = reader.GetOrdinal("ESTADO");
        var ordCuotasCobradas = reader.GetOrdinal("CUOTAS_COBRADAS");
        var ordResponsableCancelacion = reader.GetOrdinal("RESPONSABLE_CANCELACION");
        var ordMotivoCancelacion = reader.GetOrdinal("MOTIVO_CANCELACION");
        var ordObservaciones = reader.GetOrdinal("OBSERVACIONES");
        var ordCanal = reader.GetOrdinal("CANAL");
        var ordIdClientePlanProducto = reader.GetOrdinal("ID_CLIENTE_PLAN_PRODUCTO");
        var ordIdPlanProducto = reader.GetOrdinal("ID_PLAN_PRODUCTO");
        var ordCmpPlanProducto = reader.GetOrdinal("CMP_PLAN_PRODUCTO");
        var ordIdProducto = reader.GetOrdinal("ID_PRODUCTO");
        var ordCmpProducto = reader.GetOrdinal("CMP_PRODUCTO");
        var ordIdGrupoProducto = reader.GetOrdinal("ID_GRUPO_PRODUCTO");
        var ordCmpNombreGrupoProducto = reader.GetOrdinal("CMP_NOMBRE_GRUPO_PRODUCTO");
        var ordIdTipoCancelacion = reader.GetOrdinal("ID_TIPO_CANCELACION");
        var ordIdJson = reader.GetOrdinal("ID_JSON");
        var ordDescripcionJson = reader.GetOrdinal("DESCRIPCION_JSON");

        while (await reader.ReadAsync(cancellationToken))
        {
            lista.Add(new CancelacionVistaRow
            {
                IdSponsor = LeerShortNullable(reader, ordIdSponsor),
                Sponsor = LeerString(reader, ordSponsor),
                IdVendedor = LeerShortNullable(reader, ordIdVendedor),
                IdentificacionVendedor = LeerString(reader, ordIdentificacionVendedor),
                NombreVendedor = LeerString(reader, ordNombreVendedor),
                IdCliente = LeerInt32Nullable(reader, ordIdCliente),
                IdentificacionTitular = LeerString(reader, ordIdentificacionTitular),
                NombreTitular = LeerString(reader, ordNombreTitular),
                NumeroCertificado = LeerString(reader, ordNumeroCertificado),
                FechaVenta = LeerDateTimeNullable(reader, ordFechaVenta),
                FechaCoberturaDesde = LeerDateTimeNullable(reader, ordFechaCoberturaDesde),
                FechaCoberturaHasta = LeerDateTimeNullable(reader, ordFechaCoberturaHasta),
                FechaRegistro = LeerDateTimeNullable(reader, ordFechaRegistro),
                Estado = LeerString(reader, ordEstado),
                CuotasCobradas = LeerInt64Nullable(reader, ordCuotasCobradas),
                ResponsableCancelacion = LeerString(reader, ordResponsableCancelacion),
                MotivoCancelacion = LeerString(reader, ordMotivoCancelacion),
                Observaciones = LeerString(reader, ordObservaciones),
                Canal = LeerString(reader, ordCanal),
                IdClientePlanProducto = LeerInt32Nullable(reader, ordIdClientePlanProducto),
                IdPlanProducto = LeerInt32Nullable(reader, ordIdPlanProducto),
                CmpPlanProducto = LeerString(reader, ordCmpPlanProducto),
                IdProducto = LeerInt32Nullable(reader, ordIdProducto),
                CmpProducto = LeerString(reader, ordCmpProducto),
                IdGrupoProducto = LeerShortNullable(reader, ordIdGrupoProducto),
                CmpNombreGrupoProducto = LeerString(reader, ordCmpNombreGrupoProducto),
                IdTipoCancelacion = LeerInt32Nullable(reader, ordIdTipoCancelacion),
                IdJson = LeerString(reader, ordIdJson),
                DescripcionJson = LeerString(reader, ordDescripcionJson)
            });
        }

        return lista;
    }

    private static string? LeerString(DbDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
    }

    private static short? LeerShortNullable(DbDataReader reader, int ordinal)
    {
        if (reader.IsDBNull(ordinal)) return null;
        var value = reader.GetValue(ordinal);
        return Convert.ToInt16(value);
    }

    private static int? LeerInt32Nullable(DbDataReader reader, int ordinal)
    {
        if (reader.IsDBNull(ordinal)) return null;
        var value = reader.GetValue(ordinal);
        return Convert.ToInt32(value);
    }

    private static long? LeerInt64Nullable(DbDataReader reader, int ordinal)
    {
        if (reader.IsDBNull(ordinal)) return null;
        var value = reader.GetValue(ordinal);
        return Convert.ToInt64(value);
    }

    private static DateTime? LeerDateTimeNullable(DbDataReader reader, int ordinal)
    {
        if (reader.IsDBNull(ordinal)) return null;
        return reader.GetDateTime(ordinal);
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
