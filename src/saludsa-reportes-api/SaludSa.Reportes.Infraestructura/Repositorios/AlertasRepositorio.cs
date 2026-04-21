using AutoMapper;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text.Json;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Helpers;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Alertas usando Entity Framework Core con Microsoft Fabric
/// </summary>
public class AlertasRepositorio : IAlertasRepositorio
{
    private const string ClaveLogMensaje = "Mensaje";
    private const string MensajeRequestCamposRequeridos = "El request debe tener los campos requeridos especificados";

    /// <summary>
    /// Timeout de comando SQL (segundos) para consultas de cancelaciones cuota 0-1 contra Fabric (COUNT, página y exportación).
    /// El plan del motor puede ser mucho más lento con ciertos rangos de fechas que con otros aunque el volumen sea menor.
    /// </summary>
    private const int CommandTimeoutSegundosCancelacionesCuota01 = 120;

    /// <summary>
    /// Tamaño de lote para exportación en paralelo (reventas, cancelaciones cuota 0-1, vendedor, devoluciones).
    /// </summary>
    private const int TamanoPaginaExportacionAlertas = 2000;

    /// <summary>
    /// Grado máximo de paralelismo al materializar lotes de exportación de alertas.
    /// </summary>
    private const int GradoParalelismoMaximoExportacionAlertas = 4;

    /// <summary>
    /// Valores de CATEGORIA_CANCELACION usados en la agregación (misma lógica que el proveedor).
    /// </summary>
    private const string Categoria0_2 = "0-2 CUOTAS";
    private const string Categoria3Mas = "3+ CUOTAS";

    /// <summary>
    /// Valor del filtro sponsors que indica "Todos" (no filtrar por sponsor).
    /// </summary>
    private const string ValorSponsorTodos = "0";

    #region Helpers de parseo de filtros
    
    /// <summary>
    /// Parsea una lista de strings a una lista de shorts (para sponsors y grupos de producto)
    /// </summary>
    private static List<short> ParsearFiltrosShort(List<string>? filtros)
    {
        if (filtros == null || filtros.Count == 0)
            return new List<short>();
        
        return filtros
            .Where(s => short.TryParse(s, out _))
            .Select(short.Parse)
            .ToList();
    }

    /// <summary>
    /// Parsea una lista de strings a una lista de ints (para planes)
    /// </summary>
    private static List<int> ParsearFiltrosInt(List<string>? filtros)
    {
        if (filtros == null || filtros.Count == 0)
            return new List<int>();
        
        return filtros
            .Where(p => int.TryParse(p, out _))
            .Select(int.Parse)
            .ToList();
    }

    #endregion
    
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Tipo interno que representa el resultado del join para cancelaciones cuota 01
    /// </summary>
    [SuppressMessage(
        "Code Smell",
        "S1144:Unused private types or members should be removed",
        Justification = "Las propiedades con set son asignadas por Entity Framework Core al materializar el resultado de la consulta LINQ to SQL. Los setters son necesarios para el mapeo desde el join y no pueden eliminarse.")]
    [SuppressMessage(
        "Code Smell",
        "S3459:Unassigned members should be removed",
        Justification = "Los miembros son asignados por Entity Framework Core al materializar el resultado del join. No se asignan en código explícito pero son poblados por el ORM.")]
    private sealed class JoinResultCancelacionesCuota01
    {
        public HechoContrato hecho { get; set; } = null!;
        public DimCliente? cli { get; set; }
        public DimProducto? pro { get; set; }
        public DimEjecutivo? eje { get; set; }
        public MetricaPago? pag { get; set; }
    }

    /// <summary>
    /// Tipo interno que representa el resultado del join para cancelaciones vendedor
    /// </summary>
    [SuppressMessage(
        "Code Smell",
        "S1144:Unused private types or members should be removed",
        Justification = "Las propiedades con set son asignadas por Entity Framework Core al materializar el resultado de la consulta LINQ to SQL. Los setters son necesarios para el mapeo desde el join y no pueden eliminarse.")]
    [SuppressMessage(
        "Code Smell",
        "S3459:Unassigned members should be removed",
        Justification = "Los miembros son asignados por Entity Framework Core al materializar el resultado del join. No se asignan en código explícito pero son poblados por el ORM.")]
    private sealed class JoinResultCancelacionesVendedor
    {
        public HechoContrato hecho { get; set; } = null!;
        public DimProducto? pro { get; set; }
        public DimEjecutivo? eje { get; set; }
        public MetricaPago? pag { get; set; }
    }

    /// <summary>
    /// Tipo intermedio para proyección de devoluciones desde la tabla pre-agregada
    /// </summary>
    /// <summary>
    /// Tipo intermedio para proyección de contratos agrupados por ID_CLIENTE_PLAN_PRODUCTO
    /// </summary>
    private sealed class DevolucionContratoAgrupado
    {
        public int IdClientePlanProducto { get; set; }
        public short? IdSponsor { get; set; }
        public string? Sponsor { get; set; }
        public int? IdPlan { get; set; }
        public string? Plan { get; set; }
        public int? IdProducto { get; set; }
        public string? Producto { get; set; }
        public short? IdGrupoProducto { get; set; }
        public string? GrupoProducto { get; set; }
        public short? IdVendedor { get; set; }
        public string? IdentificacionVendedor { get; set; }
        public string? NombreVendedor { get; set; }
        public short? IdSucursal { get; set; }
        public string? Sucursal { get; set; }
        public string? IdentificacionTitular { get; set; }
        public string? NombreTitular { get; set; }
        public string? Estado { get; set; }
        public decimal ValorDevolucion { get; set; }
        public DateTime? FechaUltimaDevolucion { get; set; }
        public DateTime? FechaCancelacion { get; set; }
        public string? IdJson { get; set; }
        public string? DescripcionJson { get; set; }
    }

    /// <summary>
    /// Tipo intermedio para proyección de ventas (CTE ventas) en cancelaciones por vendedor.
    /// Equivalente a la proyección del CTE ventas del script SQL (CPP + joins).
    /// </summary>
    [SuppressMessage(
        "Code Smell",
        "S1144:Unused private types or members should be removed",
        Justification = "Las propiedades son usadas por Entity Framework Core para proyección LINQ.")]
    private sealed class VentaCancelacionVendedorFila
    {
        public int IdClientePlanProducto { get; set; }
        public short? IdSponsor { get; set; }
        public string? Sponsor { get; set; }
        public int? IdProducto { get; set; }
        public string? Producto { get; set; }
        public short? IdGrupoProducto { get; set; }
        public string? GrupoProducto { get; set; }
        public int? IdPlan { get; set; }
        public string? Plan { get; set; }
        public string? IdentificacionVendedor { get; set; }
        public string? NombreVendedor { get; set; }
        public short? IdSucursal { get; set; }
        public string? Sucursal { get; set; }
        public string? IdJson { get; set; }
        public string? DescripcionJson { get; set; }
    }

    /// <summary>
    /// Resultado del join CPP + PlanDetalle + PlanProducto + Producto + GrupoProducto + Empresa + Usuario + ZonaSucursal + ZonificacionJson.
    /// Usado para aplicar filtros y proyectar a VentaCancelacionVendedorFila.
    /// </summary>
    [SuppressMessage(
        "Code Smell",
        "S1144:Unused private types or members should be removed",
        Justification = "Las propiedades son usadas por Entity Framework Core para proyección LINQ.")]
    private sealed class VentasCancelacionesVendedorJoinRow
    {
        public ClientePlanProducto Cpp { get; set; } = null!;
        public PlanDetalle Pd { get; set; } = null!;
        public PlanProducto Pp { get; set; } = null!;
        public Producto P { get; set; } = null!;
        public GrupoProducto? Grp { get; set; }
        public Empresa? Emp { get; set; }
        public Usuario? Usu { get; set; }
        public ZonaSucursal? Zs { get; set; }
        public ZonificacionJson? Zj { get; set; }
    }

    /// <summary>
    /// Tipo intermedio para proyección de cancelaciones cuota 01
    /// </summary>
    private sealed class CancelacionesCuota01ProyeccionIntermedia
    {
        public string? GrupoProducto { get; set; }
        public string? Producto { get; set; }
        public string? Plan { get; set; }
        public string? IdentificacionTitular { get; set; }
        public string? NombreTitular { get; set; }
        public string? DireccionInmueble { get; set; }
        public DateTime? FechaVenta { get; set; }
        public DateTime? FechaCancelacion { get; set; }
        public decimal CuotasCobradas { get; set; }
        public string? IdentificacionVendedor { get; set; }
        public string? NombreVendedor { get; set; }
        public string? Estado { get; set; }
        public string? DescripcionJson { get; set; }
    }

    public AlertasRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    #region Filtros

    public async Task<ReporteAlertasFiltrosDto> ObtenerFiltrosAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            // Obtener Sponsors (Empresas)
            var sponsors = await context.DimProductos
                .Where(p => p.IdEmpresa != null && p.NombreEmpresa != null)
                .Select(p => new { p.IdEmpresa, p.NombreEmpresa })
                .Distinct()
                .OrderBy(s => s.NombreEmpresa)
                .Select(s => new SponsorFiltroDto(
                    s.IdEmpresa.ToString()!,
                    s.IdEmpresa.ToString()!,
                    s.NombreEmpresa!
                ))
                .ToListAsync(cancellationToken);

            // Obtener Grupos de Producto (desde CuotasCobradas, sl_rp_dim_producto no tiene CmpNombreGrupoProducto)
            var gruposProducto = await context.CuotasCobradas
                .AsNoTracking()
                .Where(c => c.IdGrupoProducto != null && c.CmpNombreGrupoProducto != null)
                .Select(c => new { c.IdGrupoProducto, c.CmpNombreGrupoProducto })
                .Distinct()
                .OrderBy(g => g.CmpNombreGrupoProducto)
                .Select(g => new TipoProductoFiltroDto(
                    g.IdGrupoProducto!.Value.ToString(),
                    g.CmpNombreGrupoProducto!
                ))
                .ToListAsync(cancellationToken);

            // Obtener Productos
            var productos = await context.DimProductos
                .Where(p => p.IdProducto != null && p.Producto != null)
                .Select(p => new
                {
                    p.IdProducto,
                    p.Producto,
                    p.IdGrupoProducto
                })
                .Distinct()
                .OrderBy(p => p.Producto)
                .Select(p => new ProductoFiltroDto(
                    p.IdProducto.ToString()!,
                    p.IdProducto.ToString()!,
                    p.Producto!,
                    p.IdGrupoProducto.ToString() ?? "0"
                ))
                .ToListAsync(cancellationToken);

            // Obtener Planes (desde CuotasCobradas, sl_rp_dim_producto no tiene IdPlanProducto/PlanProducto)
            var planesRaw = await context.CuotasCobradas
                .AsNoTracking()
                .Where(c => c.IdPlanProducto != null && c.Plan != null)
                .Select(c => new { c.IdPlanProducto, c.Plan, c.IdProducto, c.CmpProducto })
                .Distinct()
                .OrderBy(p => p.Plan)
                .ToListAsync(cancellationToken);

            var planes = planesRaw
                .Select(p => new PlanFiltroDto(
                    p.IdPlanProducto!.Value.ToString(),
                    p.IdPlanProducto.Value.ToString(),
                    PlanHelper.NormalizarPlanProducto(p.Plan, p.CmpProducto) ?? p.Plan ?? string.Empty,
                    p.IdProducto != null ? p.IdProducto.ToString()! : "0"))
                .ToList();

            // Obtener Vendedores
            var vendedores = await context.DimEjecutivos
                .Where(e => e.CedulaEjecutivo != null && e.EjecutivoSponsor != null)
                .Select(e => new
                {
                    e.IdVendedor,
                    e.CedulaEjecutivo,
                    e.EjecutivoSponsor,
                    e.CargoEjecutivo
                })
                .Distinct()
                .OrderBy(e => e.EjecutivoSponsor)
                .Take(1000) // Limitar a 1000 vendedores para performance
                .Select(e => new VendedorFiltroDto(
                    e.IdVendedor.ToString()!,
                    e.CedulaEjecutivo!,
                    e.EjecutivoSponsor!,
                    e.CargoEjecutivo
                ))
                .ToListAsync(cancellationToken);


            return new ReporteAlertasFiltrosDto(
                Sponsors: sponsors,
                GruposProducto: gruposProducto,
                Productos: productos,
                Planes: planes,
                Vendedores: vendedores
            );
        }
        catch (Exception ex) when (ex is not OperationCanceledException && ex is not ArgumentException)
        {
            _loggerEventGrid.Error(
                "Error al obtener filtros de Alertas",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException("Error al obtener filtros de Alertas", ex);
        }
    }

    #endregion

    #region Re-ventas

    public async Task<(List<ReporteAlertasReventasItemDto> Datos, int TotalRegistros)> ConsultarReventasAsync(
        ReporteAlertasReventasConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var queryBase = ConstruirQueryReventas(context, request, fechaDesde, fechaHasta);
            
            var totalRegistros = await queryBase.CountAsync(cancellationToken);
            
            // Obtener datos con DescripcionJson para procesar zonificación
            // Ordenar por IdentificacionTitular y FechaVenta como en el SQL
            var datosConJson = await queryBase
                .OrderBy(x => x.IdentificacionTitular ?? string.Empty)
                .ThenBy(x => x.FechaVenta)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .Select(x => new { 
                    Dto = new ReporteAlertasReventasItemDto
                    {
                        GrupoProducto = x.GrupoProducto,
                        Producto = x.Producto,
                        Plan = x.Plan,
                        IdentificacionTitular = x.IdentificacionTitular,
                        NombreTitular = x.NombreTitular,
                        DireccionInmueble = x.DireccionInmueble,
                        FechaVenta = x.FechaVenta.HasValue ? Formato.DateTimeToString(x.FechaVenta.Value) : null,
                        FechaCancelacion = x.FechaCancelacion.HasValue ? Formato.DateTimeToString(x.FechaCancelacion.Value) : null,
                        CuotasCobradas = x.CuotasCobradas.HasValue ? (int)x.CuotasCobradas.Value : 0,
                        IdentificacionVendedor = x.IdentificacionVendedor,
                        NombreVendedor = x.NombreVendedor,
                        Sucursal = x.Sucursal,
                        Estado = x.Estado
                    },
                    DescripcionJson = x.DescripcionJson
                })
                .ToListAsync(cancellationToken);
            
            var datos = ProcesarReventasConZonificacion(
                datosConJson.Select(x => (x.Dto, x.DescripcionJson)).ToList());

            return (datos, totalRegistros);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && ex is not ArgumentException)
        {
            _loggerEventGrid.Error(
                "Error al consultar Re-ventas",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException("Error al consultar Re-ventas", ex);
        }
    }

    public async Task<List<ReporteAlertasReventasItemDto>> ConsultarReventasParaExportarAsync(
        ReporteAlertasReventasExportarRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (request.FechaHasta == null)
            {
                throw new ArgumentException(MensajeRequestCamposRequeridos, nameof(request));
            }

            var consultaRequest = new ReporteAlertasReventasConsultaRequest(
                TipoReporte: request.TipoReporte,
                request.FechaHasta,
                request.FechaDesde,
                request.Sponsors,
                request.GruposProducto,
                request.Productos,
                request.Planes)
            {
                FiltrosDinamicos = request.FiltrosDinamicos
            };

            List<(ReporteAlertasReventasItemDto Dto, string? DescripcionJson)> datosConJson;
            await using (var contextExport = await _dbContextFactory.CreateDbContextAsync(cancellationToken))
            {
                var queryBase = ConstruirQueryReventas(contextExport, consultaRequest, fechaDesde, fechaHasta);
                var totalRegistros = await queryBase.CountOptimizadoAsync(cancellationToken);
                if (totalRegistros == 0)
                    return new List<ReporteAlertasReventasItemDto>();

                datosConJson = await ExportarReventasPorLotesParaleloAsync(
                    consultaRequest,
                    fechaDesde,
                    fechaHasta,
                    totalRegistros,
                    cancellationToken);
            }

            return ProcesarReventasConZonificacion(datosConJson);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && ex is not ArgumentException)
        {
            _loggerEventGrid.Error(
                "Error al consultar Re-ventas para exportar",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException("Error al consultar Re-ventas para exportar", ex);
        }
    }

    /// <summary>
    /// Materializa reventas para exportación en ventanas paralelas; mismo orden que la consulta monolítica.
    /// </summary>
    private async Task<List<(ReporteAlertasReventasItemDto Dto, string? DescripcionJson)>> ExportarReventasPorLotesParaleloAsync(
        ReporteAlertasReventasConsultaRequest consultaRequest,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        int totalRegistros,
        CancellationToken cancellationToken)
    {
        var numeroPaginas = (totalRegistros + TamanoPaginaExportacionAlertas - 1) / TamanoPaginaExportacionAlertas;
        var resultadosPorPagina = new List<(ReporteAlertasReventasItemDto, string?)>[numeroPaginas];
        var opcionesParalelas = new ParallelOptions
        {
            MaxDegreeOfParallelism = GradoParalelismoMaximoExportacionAlertas,
            CancellationToken = cancellationToken
        };

        await Parallel.ForEachAsync(
            Enumerable.Range(0, numeroPaginas),
            opcionesParalelas,
            async (indicePagina, ct) =>
            {
                var inicio = indicePagina * TamanoPaginaExportacionAlertas;
                var cantidad = Math.Min(TamanoPaginaExportacionAlertas, totalRegistros - inicio);

                await using var contextPagina = await _dbContextFactory.CreateDbContextAsync(ct);
                var queryPorVentana = ConstruirQueryReventas(contextPagina, consultaRequest, fechaDesde, fechaHasta)
                    .OrderBy(x => x.IdentificacionTitular ?? string.Empty)
                    .ThenBy(x => x.FechaVenta)
                    .Skip(inicio)
                    .Take(cantidad);

                var filaVentana = await queryPorVentana
                    .Select(x => new
                    {
                        Dto = new ReporteAlertasReventasItemDto
                        {
                            GrupoProducto = x.GrupoProducto,
                            Producto = x.Producto,
                            Plan = x.Plan,
                            IdentificacionTitular = x.IdentificacionTitular,
                            NombreTitular = x.NombreTitular,
                            DireccionInmueble = x.DireccionInmueble,
                            FechaVenta = x.FechaVenta.HasValue ? Formato.DateTimeToString(x.FechaVenta.Value) : null,
                            FechaCancelacion = x.FechaCancelacion.HasValue ? Formato.DateTimeToString(x.FechaCancelacion.Value) : null,
                            CuotasCobradas = x.CuotasCobradas.HasValue ? (int)x.CuotasCobradas.Value : 0,
                            IdentificacionVendedor = x.IdentificacionVendedor,
                            NombreVendedor = x.NombreVendedor,
                            Sucursal = x.Sucursal,
                            Estado = x.Estado
                        },
                        DescripcionJson = x.DescripcionJson
                    })
                    .ToListAsync(ct);

                resultadosPorPagina[indicePagina] = filaVentana.Select(f => (f.Dto, f.DescripcionJson)).ToList();
            });

        return resultadosPorPagina.SelectMany(static pagina => pagina).ToList();
    }

    private static IQueryable<AlertaVentaRepetida> ConstruirQueryReventas(
        ReportesDbContext context,
        ReporteAlertasReventasConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta)
    {
        // Paso 1: Filtrar contratos del período (equivalente a contratos_periodo CTE)
        var contratosPeriodo = context.AlertasVentasRepetidas.AsNoTracking().AsQueryable();

        // Aplicar filtros de fecha (usando < fechaHasta como en el SQL)
        if (fechaDesde.HasValue)
        {
            contratosPeriodo = contratosPeriodo.Where(x => x.FechaVenta >= fechaDesde.Value);
        }
        contratosPeriodo = contratosPeriodo.Where(x => x.FechaVenta < fechaHasta);

        // Aplicar filtros usando helpers
        var sponsorIds = ParsearFiltrosShort(request.Sponsors);
        if (sponsorIds.Count > 0)
            contratosPeriodo = contratosPeriodo.Where(x => x.IdSponsor != null && sponsorIds.Contains(x.IdSponsor.Value));

        var grupoIds = ParsearFiltrosShort(request.GruposProducto);
        if (grupoIds.Count > 0)
            contratosPeriodo = contratosPeriodo.Where(x => x.IdGrupoProducto != null && grupoIds.Contains(x.IdGrupoProducto.Value));

        var planIds = ParsearFiltrosInt(request.Planes);
        if (planIds.Count > 0)
            contratosPeriodo = contratosPeriodo.Where(x => x.IdPlan != null && planIds.Contains(x.IdPlan.Value));

        // Aplicar filtros dinámicos de zonificación
        contratosPeriodo = AplicarFiltrosDinamicos(contratosPeriodo, request.FiltrosDinamicos, x => x.IdJson);

        // Paso 2: Identificar repetidos agrupando por ID_CLIENTE e ID_PLAN_DETALLE (equivalente a repetidos CTE)
        // Usamos una subconsulta para identificar los pares (IdCliente, IdPlanDetalle) que aparecen más de una vez
        var repetidosQuery = contratosPeriodo
            .Where(x => x.IdCliente != null && x.IdPlanDetalle != null)
            .GroupBy(x => new { x.IdCliente, x.IdPlanDetalle })
            .Where(g => g.Count() > 1)
            .Select(g => new { g.Key.IdCliente, g.Key.IdPlanDetalle });

        // Paso 3: Filtrar solo los contratos que pertenecen a grupos repetidos (equivalente al INNER JOIN del SQL)
        // Incluye TODAS las ventas del grupo repetido (primera venta + reventas)
        var query = from c in contratosPeriodo
                    join r in repetidosQuery
                    on new { c.IdCliente, c.IdPlanDetalle }
                    equals new { r.IdCliente, r.IdPlanDetalle }
                    select c;

        return query;
    }

    /// <summary>
    /// Aplica filtros dinámicos de zonificación a una query.
    /// Soporta múltiples valores en arrays aplicando condiciones OR.
    /// </summary>
    private static IQueryable<T> AplicarFiltrosDinamicos<T>(
        IQueryable<T> query,
        Dictionary<string, JsonElement>? filtrosDinamicos,
        System.Linq.Expressions.Expression<Func<T, string?>> idJsonSelector) where T : class
    {
        return FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, filtrosDinamicos, idJsonSelector, null);
    }

    /// <summary>
    /// Procesa los DTOs de reventas después de materializar para agregar campos dinámicos y zonificación concatenada
    /// </summary>
    private static List<ReporteAlertasReventasItemDto> ProcesarReventasConZonificacion(
        List<(ReporteAlertasReventasItemDto Dto, string? DescripcionJson)> datosConJson)
    {
        return datosConJson.Select(item =>
        {
            if (!string.IsNullOrWhiteSpace(item.DescripcionJson))
            {
                item.Dto.CamposDinamicos = DescripcionJsonHelper.ParsearCamposDinamicos(item.DescripcionJson, null);
                item.Dto.ZonificacionSponsor = DescripcionJsonHelper.ConcatenarZonificacion(item.DescripcionJson, null);
            }
            return item.Dto;
        }).ToList();
    }

    #endregion

    #region Cancelaciones Cuota 0 y 1

    public async Task<(List<ReporteAlertasCancelacionesCuota01ItemDto> Datos, int TotalRegistros)> ConsultarCancelacionesCuota01Async(
        ReporteAlertasCancelacionesCuota01ConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
            var timeoutComandoAnterior = context.Database.GetCommandTimeout();
            context.Database.SetCommandTimeout(CommandTimeoutSegundosCancelacionesCuota01);
            try
            {
                var queryBase = ConstruirQueryCancelacionesCuota01(context, request, fechaDesde, fechaHasta)
                    .TagWith("Reportes:Alertas:CancelacionesCuota01:paginado");

                var totalRegistros = await queryBase.CountOptimizadoAsync(cancellationToken);

                // Obtener datos con DescripcionJson para procesar zonificación
                var datosConJson = await queryBase
                    .OrderByDescending(x => x.FechaCancelacion)
                    .Skip((pagina - 1) * tamanoPagina)
                    .Take(tamanoPagina)
                    .Select(x => new
                    {
                        Dto = new ReporteAlertasCancelacionesCuota01ItemDto
                        {
                            GrupoProducto = x.GrupoProducto,
                            Producto = x.Producto,
                            Plan = x.Plan,
                            IdentificacionTitular = x.IdentificacionTitular,
                            NombreTitular = x.NombreTitular,
                            DireccionInmueble = x.DireccionInmueble,
                            FechaVenta = x.FechaVenta.HasValue ? Formato.DateTimeToString(x.FechaVenta.Value) : null,
                            FechaCancelacion = x.FechaCancelacion.HasValue ? Formato.DateTimeToString(x.FechaCancelacion.Value) : null,
                            CuotasCobradas = x.CuotasCobradas.HasValue ? (int)x.CuotasCobradas.Value : 0,
                            IdentificacionVendedor = x.IdentificacionVendedor,
                            NombreVendedor = x.NombreVendedor,
                            Sucursal = x.Sucursal,
                            Estado = x.Estado
                        },
                        DescripcionJson = x.DescripcionJson
                    })
                    .ToListAsync(cancellationToken);

                var datos = ProcesarCancelacionesCuota01ConZonificacion(
                    datosConJson.Select(x => (x.Dto, x.DescripcionJson)).ToList());

                return (datos, totalRegistros);
            }
            finally
            {
                context.Database.SetCommandTimeout(timeoutComandoAnterior);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException && ex is not ArgumentException)
        {
            _loggerEventGrid.Error(
                "Error al consultar Cancelaciones Cuota 0-1",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException("Error al consultar Cancelaciones Cuota 0-1", ex);
        }
    }

    public async Task<List<ReporteAlertasCancelacionesCuota01ItemDto>> ConsultarCancelacionesCuota01ParaExportarAsync(
        ReporteAlertasCancelacionesCuota01ExportarRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (request.FechaHasta == null)
            {
                throw new ArgumentException(MensajeRequestCamposRequeridos, nameof(request));
            }

            var consultaRequest = new ReporteAlertasCancelacionesCuota01ConsultaRequest(
                TipoReporte: request.TipoReporte,
                request.FechaHasta,
                request.FechaDesde,
                request.Sponsors,
                request.GruposProducto,
                request.Productos,
                request.Planes)
            {
                FiltrosDinamicos = request.FiltrosDinamicos
            };

            List<(ReporteAlertasCancelacionesCuota01ItemDto Dto, string? DescripcionJson)> datosConJson;
            await using (var contextExport = await _dbContextFactory.CreateDbContextAsync(cancellationToken))
            {
                var timeoutExportAnterior = contextExport.Database.GetCommandTimeout();
                contextExport.Database.SetCommandTimeout(CommandTimeoutSegundosCancelacionesCuota01);
                try
                {
                    var queryBase = ConstruirQueryCancelacionesCuota01(contextExport, consultaRequest, fechaDesde, fechaHasta)
                        .TagWith("Reportes:Alertas:CancelacionesCuota01:exportacion:count");
                    var totalRegistros = await queryBase.CountOptimizadoAsync(cancellationToken);
                    if (totalRegistros == 0)
                        return new List<ReporteAlertasCancelacionesCuota01ItemDto>();

                    datosConJson = await ExportarCancelacionesCuota01PorLotesParaleloAsync(
                        consultaRequest,
                        fechaDesde,
                        fechaHasta,
                        totalRegistros,
                        cancellationToken);
                }
                finally
                {
                    contextExport.Database.SetCommandTimeout(timeoutExportAnterior);
                }
            }

            return ProcesarCancelacionesCuota01ConZonificacion(datosConJson);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && ex is not ArgumentException)
        {
            _loggerEventGrid.Error(
                "Error al consultar Cancelaciones Cuota 0-1 para exportar",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException("Error al consultar Cancelaciones Cuota 0-1 para exportar", ex);
        }
    }

    /// <summary>
    /// Materializa cancelaciones cuota 0-1 para exportación en ventanas paralelas.
    /// </summary>
    private async Task<List<(ReporteAlertasCancelacionesCuota01ItemDto Dto, string? DescripcionJson)>> ExportarCancelacionesCuota01PorLotesParaleloAsync(
        ReporteAlertasCancelacionesCuota01ConsultaRequest consultaRequest,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        int totalRegistros,
        CancellationToken cancellationToken)
    {
        var numeroPaginas = (totalRegistros + TamanoPaginaExportacionAlertas - 1) / TamanoPaginaExportacionAlertas;
        var resultadosPorPagina = new List<(ReporteAlertasCancelacionesCuota01ItemDto, string?)>[numeroPaginas];
        var opcionesParalelas = new ParallelOptions
        {
            MaxDegreeOfParallelism = GradoParalelismoMaximoExportacionAlertas,
            CancellationToken = cancellationToken
        };

        await Parallel.ForEachAsync(
            Enumerable.Range(0, numeroPaginas),
            opcionesParalelas,
            async (indicePagina, ct) =>
            {
                var inicio = indicePagina * TamanoPaginaExportacionAlertas;
                var cantidad = Math.Min(TamanoPaginaExportacionAlertas, totalRegistros - inicio);

                await using var contextPagina = await _dbContextFactory.CreateDbContextAsync(ct);
                var timeoutPaginaAnterior = contextPagina.Database.GetCommandTimeout();
                contextPagina.Database.SetCommandTimeout(CommandTimeoutSegundosCancelacionesCuota01);
                try
                {
                    var queryPorVentana = ConstruirQueryCancelacionesCuota01(contextPagina, consultaRequest, fechaDesde, fechaHasta)
                        .TagWith("Reportes:Alertas:CancelacionesCuota01:exportacion:lote")
                        .OrderByDescending(x => x.FechaCancelacion)
                        .Skip(inicio)
                        .Take(cantidad);

                    var filaVentana = await queryPorVentana
                        .Select(x => new
                        {
                            Dto = new ReporteAlertasCancelacionesCuota01ItemDto
                            {
                                GrupoProducto = x.GrupoProducto,
                                Producto = x.Producto,
                                Plan = x.Plan,
                                IdentificacionTitular = x.IdentificacionTitular,
                                NombreTitular = x.NombreTitular,
                                DireccionInmueble = x.DireccionInmueble,
                                FechaVenta = x.FechaVenta.HasValue ? Formato.DateTimeToString(x.FechaVenta.Value) : null,
                                FechaCancelacion = x.FechaCancelacion.HasValue ? Formato.DateTimeToString(x.FechaCancelacion.Value) : null,
                                CuotasCobradas = x.CuotasCobradas.HasValue ? (int)x.CuotasCobradas.Value : 0,
                                IdentificacionVendedor = x.IdentificacionVendedor,
                                NombreVendedor = x.NombreVendedor,
                                Sucursal = x.Sucursal,
                                Estado = x.Estado
                            },
                            DescripcionJson = x.DescripcionJson
                        })
                        .ToListAsync(ct);

                    resultadosPorPagina[indicePagina] = filaVentana.Select(f => (f.Dto, f.DescripcionJson)).ToList();
                }
                finally
                {
                    contextPagina.Database.SetCommandTimeout(timeoutPaginaAnterior);
                }
            });

        return resultadosPorPagina.SelectMany(static pagina => pagina).ToList();
    }

    private static IQueryable<AlertaCancelacionCuota01> ConstruirQueryCancelacionesCuota01(
        ReportesDbContext context,
        ReporteAlertasCancelacionesCuota01ConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta)
    {
        var query = context.AlertasCancelacionesCuota01.AsNoTracking().AsQueryable();

        // Aplicar filtro de cuotas, es fijo por diposicion de SALUDSA
        query = query.Where(x => x.CuotasCobradas <= 1);

        // Aplicar filtros de fecha
        if (fechaDesde.HasValue)
            query = query.Where(x => x.FechaCancelacion >= fechaDesde.Value);
        query = query.Where(x => x.FechaCancelacion <= fechaHasta);

        // Aplicar filtros usando helpers
        var sponsorIds = ParsearFiltrosShort(request.Sponsors);
        if (sponsorIds.Count > 0)
            query = query.Where(x => x.IdSponsor.HasValue && sponsorIds.Contains(x.IdSponsor.Value));

        var grupoIds = ParsearFiltrosShort(request.GruposProducto);
        if (grupoIds.Count > 0)
            query = query.Where(x => x.IdGrupoProducto != null && grupoIds.Contains(x.IdGrupoProducto.Value));

        var planIds = ParsearFiltrosInt(request.Planes);
        if (planIds.Count > 0)
            query = query.Where(x => x.IdPlan != null && planIds.Contains(x.IdPlan.Value));

        // Aplicar filtros dinámicos de zonificación
        query = AplicarFiltrosDinamicos(query, request.FiltrosDinamicos, x => x.IdJson);

        return query;
    }

    /// <summary>
    /// Proyecta los datos de cancelaciones cuota 01 desde el resultado del join a la estructura intermedia.
    /// Nota: La alta complejidad cognitiva se debe a las múltiples verificaciones null necesarias
    /// para entidades relacionadas (pro, cli, pag, eje) que son requeridas por Entity Framework Core
    /// para traducir correctamente las expresiones LINQ a SQL. Estas verificaciones no pueden simplificarse
    /// sin afectar la traducción de EF Core a consultas SQL eficientes.
    /// </summary>
    [SuppressMessage(
        "Major Code Smell",
        "S3776:Cognitive Complexity of methods should not be too high",
        Justification = "La complejidad se debe a múltiples verificaciones null necesarias para entidades relacionadas en LINQ to SQL. Estas verificaciones son requeridas por Entity Framework Core para traducir correctamente las expresiones a consultas SQL eficientes y no pueden simplificarse sin afectar la funcionalidad.")]
    private static IQueryable<CancelacionesCuota01ProyeccionIntermedia> ProyectarCancelacionesCuota01Intermedia(IQueryable<JoinResultCancelacionesCuota01> queryBaseTyped)
    {
        return queryBaseTyped.Select(x => new CancelacionesCuota01ProyeccionIntermedia
        {
            GrupoProducto = x.hecho.GrupoProducto ?? (x.pro != null ? x.pro.CmpNombreGrupoProducto : null),
            Producto = x.pro != null ? x.pro.Producto : null,
            Plan = x.pro != null ? x.pro.PlanProducto : null,
            IdentificacionTitular = x.cli != null ? x.cli.Identificacion : null,
            NombreTitular = x.cli != null ? x.cli.NombresApellidos : null,
            DireccionInmueble = x.cli != null ? x.cli.Ciudad : null,
            FechaVenta = x.hecho.CmpFechaVenta,
            FechaCancelacion = x.hecho.FechaCancelacion,
            CuotasCobradas = (decimal)(x.pag!.CuotasCobradas ?? 0),
            IdentificacionVendedor = x.eje != null ? x.eje.CedulaEjecutivo : null,
            NombreVendedor = x.eje != null ? x.eje.EjecutivoSponsor : null,
            Estado = x.hecho.Estado,
            DescripcionJson = x.hecho.DescripcionJson
        });
    }

    /// <summary>
    /// Procesa los DTOs de cancelaciones cuota 01 después de materializar para agregar campos dinámicos y zonificación concatenada
    /// </summary>
    private static List<ReporteAlertasCancelacionesCuota01ItemDto> ProcesarCancelacionesCuota01ConZonificacion(
        List<(ReporteAlertasCancelacionesCuota01ItemDto Dto, string? DescripcionJson)> datosConJson)
    {
        return datosConJson.Select(item =>
        {
            if (!string.IsNullOrWhiteSpace(item.DescripcionJson))
            {
                item.Dto.CamposDinamicos = DescripcionJsonHelper.ParsearCamposDinamicos(item.DescripcionJson, null);
                item.Dto.ZonificacionSponsor = DescripcionJsonHelper.ConcatenarZonificacion(item.DescripcionJson, null);
            }
            return item.Dto;
        }).ToList();
    }

    #endregion

    #region Cancelaciones por Vendedor

    public async Task<(List<ReporteAlertasCancelacionesVendedorItemDto> Datos, int TotalRegistros)> ConsultarCancelacionesVendedorAsync(
        ReporteAlertasCancelacionesVendedorConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var resultados = await ConstruirQueryCancelacionesVendedor(context, request, fechaDesde, fechaHasta, cancellationToken);

            var totalRegistros = resultados.Count;

            var datos = resultados
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToList();

            return (datos, totalRegistros);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && ex is not ArgumentException)
        {
            _loggerEventGrid.Error(
                "Error al consultar Cancelaciones por Vendedor",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException("Error al consultar Cancelaciones por Vendedor", ex);
        }
    }

    public async Task<List<ReporteAlertasCancelacionesVendedorItemDto>> ConsultarCancelacionesVendedorParaExportarAsync(
        ReporteAlertasCancelacionesVendedorExportarRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (request.FechaHasta == null)
            {
                throw new ArgumentException(MensajeRequestCamposRequeridos, nameof(request));
            }

            var consultaRequest = new ReporteAlertasCancelacionesVendedorConsultaRequest(
                TipoReporte: request.TipoReporte,
                request.FechaHasta,
                request.FechaDesde,
                request.Sponsors,
                request.GruposProducto,
                request.Productos,
                request.Planes,
                request.Vendedores)
            {
                FiltrosDinamicos = request.FiltrosDinamicos
            };

            await using (var contextConteo = await _dbContextFactory.CreateDbContextAsync(cancellationToken))
            {
                var totalVentas = await ConstruirQueryBaseVentasCancelacionesVendedor(
                        contextConteo,
                        consultaRequest,
                        fechaDesde,
                        fechaHasta)
                    .CountOptimizadoAsync(cancellationToken);

                if (totalVentas == 0)
                    return new List<ReporteAlertasCancelacionesVendedorItemDto>();

                return await ExportarCancelacionesVendedorPorLotesParaleloAsync(
                    consultaRequest,
                    fechaDesde,
                    fechaHasta,
                    totalVentas,
                    cancellationToken);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException && ex is not ArgumentException)
        {
            _loggerEventGrid.Error(
                "Error al consultar Cancelaciones por Vendedor para exportar",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException("Error al consultar Cancelaciones por Vendedor para exportar", ex);
        }
    }

    /// <summary>
    /// Construye la query base de ventas (CTE ventas): CPP + joins a PlanDetalle, PlanProducto, Producto,
    /// GrupoProducto, Empresa, Usuario, ZonaSucursal, ZonificacionJson. Filtra por FECHA_VIGENCIA y filtros opcionales.
    /// </summary>
    private static IQueryable<VentaCancelacionVendedorFila> ConstruirQueryBaseVentasCancelacionesVendedor(
        ReportesDbContext context,
        ReporteAlertasCancelacionesVendedorConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta)
    {
        var fechaDesdeDate = fechaDesde?.Date ?? DateTime.MinValue;
        var fechaHastaExclusiva = fechaHasta.Date;
        var sponsorIds = ParsearFiltrosShort(request.Sponsors);
        var vendedorIds = ParsearFiltrosShort(request.Vendedores);
        var productoIds = ParsearFiltrosInt(request.Productos);
        var grupoIds = ParsearFiltrosShort(request.GruposProducto);
        var planIds = ParsearFiltrosInt(request.Planes);

        var joinQuery = ConstruirJoinsVentasCancelacionesVendedor(context, fechaDesdeDate, fechaHastaExclusiva);
        joinQuery = AplicarFiltrosOpcionalesVentasVendedor(joinQuery, sponsorIds, vendedorIds, productoIds, grupoIds, planIds);
        var ventasQuery = ProyectarAVentaCancelacionVendedorFila(joinQuery);

        return AplicarFiltrosDinamicos(ventasQuery, request.FiltrosDinamicos, x => x.IdJson);
    }

    /// <summary>
    /// Construye los joins CPP + PlanDetalle + PlanProducto + Producto + GrupoProducto + Empresa + Usuario + ZonaSucursal + ZonificacionJson
    /// con filtro por FECHA_VIGENCIA.
    /// </summary>
    private static IQueryable<VentasCancelacionesVendedorJoinRow> ConstruirJoinsVentasCancelacionesVendedor(
        ReportesDbContext context,
        DateTime fechaDesdeDate,
        DateTime fechaHastaExclusiva)
    {
        return from cpp in context.ClientesPlanProducto.AsNoTracking()
               join pd in context.PlanesDetalle on cpp.IdPlanDetalle equals pd.IdPlanDetalle
               join pp in context.PlanesProducto on pd.IdPlanProducto equals pp.IdPlanProducto
               join p in context.Productos on pp.IdProducto equals p.IdProducto
               join grp in context.GruposProducto on p.IdGrupoProducto equals grp.IdGrupoProducto into grpGroup
               from grp in grpGroup.DefaultIfEmpty()
               join emp in context.Empresas on p.IdEmpresa equals emp.IdEmpresa into empGroup
               from emp in empGroup.DefaultIfEmpty()
               join usu in context.Usuarios on cpp.IdVendedor equals usu.IdUsuario into usuGroup
               from usu in usuGroup.DefaultIfEmpty()
               join zs in context.ZonasSucursal on cpp.IdAgencia equals zs.IdZonaSucursal into zsGroup
               from zs in zsGroup.DefaultIfEmpty()
               join zj in context.ZonificacionesJson
                   on new { Hoja = cpp.IdAgencia, Empresa = p.IdEmpresa }
                   equals new { Hoja = zj.IdZonaSucursalHoja, Empresa = zj.IdEmpresa }
                   into zjGroup
               from zj in zjGroup.DefaultIfEmpty()
               where cpp.FechaVigencia != null
                     && cpp.FechaVigencia >= fechaDesdeDate
                     && cpp.FechaVigencia <= fechaHastaExclusiva
               select new VentasCancelacionesVendedorJoinRow
               {
                   Cpp = cpp,
                   Pd = pd,
                   Pp = pp,
                   P = p,
                   Grp = grp,
                   Emp = emp,
                   Usu = usu,
                   Zs = zs,
                   Zj = zj
               };
    }

    /// <summary>
    /// Aplica los filtros opcionales de sponsor, vendedor, producto, grupo y plan.
    /// </summary>
    private static IQueryable<VentasCancelacionesVendedorJoinRow> AplicarFiltrosOpcionalesVentasVendedor(
        IQueryable<VentasCancelacionesVendedorJoinRow> query,
        IReadOnlyList<short> sponsorIds,
        IReadOnlyList<short> vendedorIds,
        IReadOnlyList<int> productoIds,
        IReadOnlyList<short> grupoIds,
        IReadOnlyList<int> planIds)
    {
        query = AplicarFiltroSponsorVentasVendedor(query, sponsorIds);
        query = AplicarFiltroVendedorVentasVendedor(query, vendedorIds);
        query = AplicarFiltroProductoVentasVendedor(query, productoIds);
        query = AplicarFiltroGrupoVentasVendedor(query, grupoIds);
        query = AplicarFiltroPlanVentasVendedor(query, planIds);
        return query;
    }

    private static IQueryable<VentasCancelacionesVendedorJoinRow> AplicarFiltroSponsorVentasVendedor(
        IQueryable<VentasCancelacionesVendedorJoinRow> query,
        IReadOnlyList<short> ids)
    {
        if (ids.Count == 0)
            return query;
        return query.Where(x => x.P.IdEmpresa.HasValue && ids.Contains(x.P.IdEmpresa!.Value));
    }

    private static IQueryable<VentasCancelacionesVendedorJoinRow> AplicarFiltroVendedorVentasVendedor(
        IQueryable<VentasCancelacionesVendedorJoinRow> query,
        IReadOnlyList<short> ids)
    {
        if (ids.Count == 0)
            return query;
        return query.Where(x => x.Cpp.IdVendedor.HasValue && ids.Contains(x.Cpp.IdVendedor!.Value));
    }

    private static IQueryable<VentasCancelacionesVendedorJoinRow> AplicarFiltroProductoVentasVendedor(
        IQueryable<VentasCancelacionesVendedorJoinRow> query,
        IReadOnlyList<int> ids)
    {
        if (ids.Count == 0)
            return query;
        return query.Where(x => x.Pp.IdProducto.HasValue && ids.Contains(x.Pp.IdProducto!.Value));
    }

    private static IQueryable<VentasCancelacionesVendedorJoinRow> AplicarFiltroGrupoVentasVendedor(
        IQueryable<VentasCancelacionesVendedorJoinRow> query,
        IReadOnlyList<short> ids)
    {
        if (ids.Count == 0)
            return query;
        return query.Where(x => x.P.IdGrupoProducto.HasValue && ids.Contains(x.P.IdGrupoProducto!.Value));
    }

    private static IQueryable<VentasCancelacionesVendedorJoinRow> AplicarFiltroPlanVentasVendedor(
        IQueryable<VentasCancelacionesVendedorJoinRow> query,
        IReadOnlyList<int> ids)
    {
        if (ids.Count == 0)
            return query;
        return query.Where(x => x.Pd.IdPlanProducto.HasValue && ids.Contains(x.Pd.IdPlanProducto!.Value));
    }

    /// <summary>
    /// Proyecta el resultado del join a VentaCancelacionVendedorFila.
    /// La alta complejidad cognitiva se debe a las verificaciones null necesarias para entidades relacionadas
    /// (Emp, Grp, Pp, Usu, Zs, Zj) requeridas por Entity Framework Core para traducir correctamente a SQL.
    /// </summary>
    [SuppressMessage(
        "Major Code Smell",
        "S3776:Cognitive Complexity of methods should not be too high",
        Justification = "Las verificaciones null son requeridas por Entity Framework Core para traducir las expresiones LINQ a SQL. No pueden simplificarse sin afectar la traducción.")]
    private static IQueryable<VentaCancelacionVendedorFila> ProyectarAVentaCancelacionVendedorFila(
        IQueryable<VentasCancelacionesVendedorJoinRow> query)
    {
        return query.Select(x => new VentaCancelacionVendedorFila
        {
            IdClientePlanProducto = x.Cpp.IdClientePlanProducto,
            IdSponsor = x.P.IdEmpresa,
            Sponsor = x.Emp != null ? x.Emp.CmpNombreEmpresa : null,
            IdProducto = x.P.IdProducto,
            Producto = x.P.CmpProducto,
            IdGrupoProducto = x.P.IdGrupoProducto,
            GrupoProducto = x.Grp != null ? x.Grp.CmpNombreGrupoProducto : null,
            IdPlan = x.Pd.IdPlanProducto,
            Plan = x.Pp != null ? x.Pp.CmpPlanProducto : null,
            IdentificacionVendedor = x.Usu != null ? x.Usu.CmpIdentificacionUsuario : null,
            NombreVendedor = x.Usu != null ? x.Usu.CmpNickUsuario : null,
            IdSucursal = x.Cpp.IdAgencia,
            Sucursal = x.Zs != null ? x.Zs.CmpZonaSucursal : null,
            IdJson = x.Zj != null ? x.Zj.ZonificacionJsonCol : null,
            DescripcionJson = x.Zj != null ? x.Zj.ZonificacionDescripcionJson : null
        });
    }

    /// <summary>
    /// Agrega en memoria ventas + categorías de cancelación (misma lógica que el script SQL).
    /// </summary>
    private static async Task<List<CancelacionesVendedorAgregado>> CalcularAgregadosCancelacionesVendedorDesdeVentasAsync(
        ReportesDbContext context,
        List<VentaCancelacionVendedorFila> ventas,
        CancellationToken cancellationToken)
    {
        if (ventas.Count == 0)
            return new List<CancelacionesVendedorAgregado>();

        var idsVentas = ventas.Select(v => v.IdClientePlanProducto).Distinct().ToHashSet();
        var cancelacionesDict = await context.AlertasCancelacionesAsesor
            .AsNoTracking()
            .Where(c => c.IdClientePlanProducto != null && idsVentas.Contains(c.IdClientePlanProducto.Value))
            .Select(c => new { c.IdClientePlanProducto, c.CategoriaCancelacion })
            .ToListAsync(cancellationToken);

        var catPorId = cancelacionesDict
            .Where(c => c.IdClientePlanProducto.HasValue)
            .GroupBy(c => c.IdClientePlanProducto!.Value)
            .ToDictionary(g => g.Key, g => g.First().CategoriaCancelacion);

        return ventas
            .Select(v => new
            {
                Venta = v,
                CategoriaCancelacion = catPorId.TryGetValue(v.IdClientePlanProducto, out var cat) ? cat : null
            })
            .GroupBy(x => new
            {
                x.Venta.IdSponsor,
                x.Venta.Sponsor,
                x.Venta.IdProducto,
                x.Venta.Producto,
                IdentificacionVendedor = x.Venta.IdentificacionVendedor ?? string.Empty,
                NombreVendedor = x.Venta.NombreVendedor ?? string.Empty,
                x.Venta.IdSucursal,
                Sucursal = x.Venta.Sucursal ?? string.Empty,
                IdJson = x.Venta.IdJson ?? string.Empty,
                DescripcionJson = x.Venta.DescripcionJson ?? string.Empty
            })
            .Select(g => new CancelacionesVendedorAgregado
            {
                IdSponsor = g.Key.IdSponsor,
                Sponsor = g.Key.Sponsor,
                IdProducto = g.Key.IdProducto,
                Producto = g.Key.Producto,
                IdGrupoProducto = g.Max(x => x.Venta.IdGrupoProducto),
                GrupoProducto = g.Select(x => x.Venta.GrupoProducto).FirstOrDefault(x => !string.IsNullOrEmpty(x)),
                IdPlan = g.Max(x => x.Venta.IdPlan),
                Plan = g.Select(x => x.Venta.Plan).FirstOrDefault(x => !string.IsNullOrEmpty(x)),
                IdentificacionVendedor = g.Key.IdentificacionVendedor,
                NombreVendedor = g.Key.NombreVendedor,
                IdSucursal = g.Key.IdSucursal,
                Sucursal = g.Key.Sucursal,
                IdJson = string.IsNullOrEmpty(g.Key.IdJson) ? null : g.Key.IdJson,
                DescripcionJson = string.IsNullOrEmpty(g.Key.DescripcionJson) ? null : g.Key.DescripcionJson,
                NumeroVentas = g.Count(),
                NumeroCancelacionesCon02 = g.Count(x => x.CategoriaCancelacion == Categoria0_2),
                NumeroCancelacionesCon3Mas = g.Count(x => x.CategoriaCancelacion == Categoria3Mas)
            })
            .ToList();
    }

    /// <summary>
    /// Construye el resultado completo de cancelaciones por vendedor siguiendo el script:
    /// ventas (CPP+joins) → LEFT JOIN cancelaciones → agregación → DTOs.
    /// </summary>
    private static async Task<List<ReporteAlertasCancelacionesVendedorItemDto>> ConstruirQueryCancelacionesVendedor(
        ReportesDbContext context,
        ReporteAlertasCancelacionesVendedorConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken)
    {
        var ventas = await ConstruirQueryBaseVentasCancelacionesVendedor(context, request, fechaDesde, fechaHasta)
            .ToListAsync(cancellationToken);

        var agregados = await CalcularAgregadosCancelacionesVendedorDesdeVentasAsync(context, ventas, cancellationToken);

        return agregados
            .OrderBy(x => x.NombreVendedor)
            .Select(MapearAgregadoAVendedorDto)
            .ToList();
    }

    /// <summary>
    /// Exportación: ventas ordenadas por CPP en lotes paralelos, agregación parcial y fusión por la misma clave que el GROUP BY.
    /// </summary>
    private async Task<List<ReporteAlertasCancelacionesVendedorItemDto>> ExportarCancelacionesVendedorPorLotesParaleloAsync(
        ReporteAlertasCancelacionesVendedorConsultaRequest consultaRequest,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        int totalVentas,
        CancellationToken cancellationToken)
    {
        var numeroPaginas = (totalVentas + TamanoPaginaExportacionAlertas - 1) / TamanoPaginaExportacionAlertas;
        var agregadosPorPagina = new List<CancelacionesVendedorAgregado>[numeroPaginas];
        var opcionesParalelas = new ParallelOptions
        {
            MaxDegreeOfParallelism = GradoParalelismoMaximoExportacionAlertas,
            CancellationToken = cancellationToken
        };

        await Parallel.ForEachAsync(
            Enumerable.Range(0, numeroPaginas),
            opcionesParalelas,
            async (indicePagina, ct) =>
            {
                var inicio = indicePagina * TamanoPaginaExportacionAlertas;
                var cantidad = Math.Min(TamanoPaginaExportacionAlertas, totalVentas - inicio);

                await using var contextPagina = await _dbContextFactory.CreateDbContextAsync(ct);
                var ventasLote = await ConstruirQueryBaseVentasCancelacionesVendedor(
                        contextPagina,
                        consultaRequest,
                        fechaDesde,
                        fechaHasta)
                    .OrderBy(v => v.IdClientePlanProducto)
                    .Skip(inicio)
                    .Take(cantidad)
                    .ToListAsync(ct);

                agregadosPorPagina[indicePagina] =
                    await CalcularAgregadosCancelacionesVendedorDesdeVentasAsync(contextPagina, ventasLote, ct);
            });

        var fusionados = FusionarAgregadosCancelacionesVendedorParciales(agregadosPorPagina.SelectMany(static p => p));
        return fusionados
            .OrderBy(x => x.NombreVendedor)
            .Select(MapearAgregadoAVendedorDto)
            .ToList();
    }

    private readonly record struct ClaveFusionAgregadoVendedor(
        short? IdSponsor,
        string Sponsor,
        int? IdProducto,
        string Producto,
        string IdentificacionVendedor,
        string NombreVendedor,
        short? IdSucursal,
        string Sucursal,
        string IdJson,
        string DescripcionJson);

    private static ClaveFusionAgregadoVendedor ObtenerClaveFusionAgregadoVendedor(CancelacionesVendedorAgregado x) =>
        new(
            x.IdSponsor,
            x.Sponsor ?? string.Empty,
            x.IdProducto,
            x.Producto ?? string.Empty,
            x.IdentificacionVendedor ?? string.Empty,
            x.NombreVendedor ?? string.Empty,
            x.IdSucursal,
            x.Sucursal ?? string.Empty,
            x.IdJson ?? string.Empty,
            x.DescripcionJson ?? string.Empty);

    private static CancelacionesVendedorAgregado FusionarParAgregadosVendedor(
        CancelacionesVendedorAgregado a,
        CancelacionesVendedorAgregado b)
    {
        return new CancelacionesVendedorAgregado
        {
            IdSponsor = a.IdSponsor ?? b.IdSponsor,
            Sponsor = string.IsNullOrEmpty(a.Sponsor) ? b.Sponsor : a.Sponsor,
            IdProducto = a.IdProducto ?? b.IdProducto,
            Producto = string.IsNullOrEmpty(a.Producto) ? b.Producto : a.Producto,
            IdGrupoProducto = MaxNullableShort(a.IdGrupoProducto, b.IdGrupoProducto),
            GrupoProducto = string.IsNullOrEmpty(a.GrupoProducto) ? b.GrupoProducto : a.GrupoProducto,
            IdPlan = MaxNullableInt(a.IdPlan, b.IdPlan),
            Plan = string.IsNullOrEmpty(a.Plan) ? b.Plan : a.Plan,
            IdentificacionVendedor = string.IsNullOrEmpty(a.IdentificacionVendedor) ? b.IdentificacionVendedor : a.IdentificacionVendedor,
            NombreVendedor = string.IsNullOrEmpty(a.NombreVendedor) ? b.NombreVendedor : a.NombreVendedor,
            IdSucursal = a.IdSucursal ?? b.IdSucursal,
            Sucursal = string.IsNullOrEmpty(a.Sucursal) ? b.Sucursal : a.Sucursal,
            IdJson = string.IsNullOrEmpty(a.IdJson) ? b.IdJson : a.IdJson,
            DescripcionJson = string.IsNullOrEmpty(a.DescripcionJson) ? b.DescripcionJson : a.DescripcionJson,
            NumeroVentas = a.NumeroVentas + b.NumeroVentas,
            NumeroCancelacionesCon02 = a.NumeroCancelacionesCon02 + b.NumeroCancelacionesCon02,
            NumeroCancelacionesCon3Mas = a.NumeroCancelacionesCon3Mas + b.NumeroCancelacionesCon3Mas
        };
    }

    private static short? MaxNullableShort(short? a, short? b)
    {
        if (a == null)
            return b;
        if (b == null)
            return a;
        return Math.Max(a.Value, b.Value);
    }

    private static int? MaxNullableInt(int? a, int? b)
    {
        if (a == null)
            return b;
        if (b == null)
            return a;
        return Math.Max(a.Value, b.Value);
    }

    private static List<CancelacionesVendedorAgregado> FusionarAgregadosCancelacionesVendedorParciales(
        IEnumerable<CancelacionesVendedorAgregado> parciales)
    {
        var dict = new Dictionary<ClaveFusionAgregadoVendedor, CancelacionesVendedorAgregado>();
        foreach (var x in parciales)
        {
            var clave = ObtenerClaveFusionAgregadoVendedor(x);
            if (dict.TryGetValue(clave, out var existente))
                dict[clave] = FusionarParAgregadosVendedor(existente, x);
            else
                dict[clave] = x;
        }

        return dict.Values.ToList();
    }

    /// <summary>
    /// Resultado de la agregación por vendedor (GROUP BY); los porcentajes se calculan después.
    /// </summary>
    [SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Usado por proyección y agregación en memoria")]
    private sealed class CancelacionesVendedorAgregado
    {
        public short? IdSponsor { get; set; }
        public string? Sponsor { get; set; }
        public int? IdProducto { get; set; }
        public string? Producto { get; set; }
        public short? IdGrupoProducto { get; set; }
        public string? GrupoProducto { get; set; }
        public int? IdPlan { get; set; }
        public string? Plan { get; set; }
        public string? IdentificacionVendedor { get; set; }
        public string? NombreVendedor { get; set; }
        public short? IdSucursal { get; set; }
        public string? Sucursal { get; set; }
        /// <summary>Coincide con la clave de agrupación (zonificación JSON).</summary>
        public string? IdJson { get; set; }
        public string? DescripcionJson { get; set; }
        public int NumeroVentas { get; set; }
        public int NumeroCancelacionesCon02 { get; set; }
        public int NumeroCancelacionesCon3Mas { get; set; }
    }

    /// <summary>
    /// Mapea una fila agregada a DTO y calcula los porcentajes (misma lógica que el proveedor:
    /// si total > 0 entonces ROUND(count*100/total, 2)% sino '0%').
    /// </summary>
    private static ReporteAlertasCancelacionesVendedorItemDto MapearAgregadoAVendedorDto(CancelacionesVendedorAgregado x)
    {
        var total = x.NumeroVentas;
        var porcentaje02Str = total > 0
            ? $"{Math.Round(x.NumeroCancelacionesCon02 * 100.0 / total, 2)}%"
            : "0%";
        var porcentaje3MasStr = total > 0
            ? $"{Math.Round(x.NumeroCancelacionesCon3Mas * 100.0 / total, 2)}%"
            : "0%";

        var dto = new ReporteAlertasCancelacionesVendedorItemDto
        {
            GrupoProducto = x.GrupoProducto,
            Producto = x.Producto,
            Plan = x.Plan,
            IdentificacionVendedor = x.IdentificacionVendedor,
            NombreVendedor = x.NombreVendedor,
            Sucursal = x.Sucursal,
            NumVentas = x.NumeroVentas,
            CancelacionesCuota02 = x.NumeroCancelacionesCon02,
            CancelacionesCuota3Mas = x.NumeroCancelacionesCon3Mas,
            PorcentajeCancelacionesCuota02 = ParsearPorcentaje(porcentaje02Str),
            PorcentajeCancelacionesCuota3Mas = ParsearPorcentaje(porcentaje3MasStr)
        };

        if (!string.IsNullOrWhiteSpace(x.DescripcionJson))
        {
            dto.CamposDinamicos = DescripcionJsonHelper.ParsearCamposDinamicos(x.DescripcionJson, null);
            dto.ZonificacionSponsor = DescripcionJsonHelper.ConcatenarZonificacion(x.DescripcionJson, null);
        }

        return dto;
    }

    /// <summary>
    /// Parsea un porcentaje desde formato string (ej: "100.00%") a decimal
    /// </summary>
    private static decimal ParsearPorcentaje(string? porcentajeString)
    {
        if (string.IsNullOrWhiteSpace(porcentajeString))
            return 0;

        // Remover el símbolo % y espacios
        var limpio = porcentajeString.Trim().Replace("%", "").Trim();
        
        if (decimal.TryParse(limpio, out var resultado))
            return resultado;

        return 0;
    }

    #endregion

    #region Devoluciones

    public async Task<(List<ReporteAlertasDevolucionesItemDto> Datos, int TotalRegistros)> ConsultarDevolucionesAsync(
        ReporteAlertasDevolucionesConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var resultados = await ConstruirQueryDevoluciones(context, request, fechaDesde, fechaHasta, cancellationToken);
            
            var totalRegistros = resultados.Count;
            
            // Aplicar paginación
            var datos = resultados
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToList();

            return (datos, totalRegistros);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && ex is not ArgumentException)
        {
            _loggerEventGrid.Error(
                "Error al consultar Devoluciones",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException("Error al consultar Devoluciones", ex);
        }
    }

    public async Task<List<ReporteAlertasDevolucionesItemDto>> ConsultarDevolucionesParaExportarAsync(
        ReporteAlertasDevolucionesExportarRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (request.FechaHasta == null)
            {
                throw new ArgumentException(MensajeRequestCamposRequeridos, nameof(request));
            }

            var consultaRequest = new ReporteAlertasDevolucionesConsultaRequest(
                TipoReporte: request.TipoReporte,
                request.FechaHasta,
                request.FechaDesde,
                request.Sponsors,
                request.GruposProducto,
                request.Productos,
                request.Planes)
            {
                FiltrosDinamicos = request.FiltrosDinamicos
            };

            return await ExportarDevolucionesPorIdClientePlanProductoParaleloAsync(
                consultaRequest,
                fechaDesde,
                fechaHasta,
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && ex is not ArgumentException)
        {
            _loggerEventGrid.Error(
                "Error al consultar Devoluciones para exportar",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException("Error al consultar Devoluciones para exportar", ex);
        }
    }

    /// <summary>
    /// Exportación por lotes disjuntos de <c>ID_CLIENTE_PLAN_PRODUCTO</c> (misma lógica de agregación por lote que el flujo monolítico).
    /// </summary>
    private async Task<List<ReporteAlertasDevolucionesItemDto>> ExportarDevolucionesPorIdClientePlanProductoParaleloAsync(
        ReporteAlertasDevolucionesConsultaRequest consultaRequest,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken)
    {
        List<int> idsClientePlanProducto;
        await using (var contextIds = await _dbContextFactory.CreateDbContextAsync(cancellationToken))
        {
            var pagosBase = ConstruirQueryBaseDevoluciones(contextIds, consultaRequest, fechaDesde, fechaHasta);
            idsClientePlanProducto = await pagosBase
                .Where(x => x.IdClientePlanProducto != null)
                .Select(x => x.IdClientePlanProducto!.Value)
                .Distinct()
                .OrderBy(x => x)
                .ToListAsync(cancellationToken);
        }

        if (idsClientePlanProducto.Count == 0)
            return new List<ReporteAlertasDevolucionesItemDto>();

        var numeroPaginas = (idsClientePlanProducto.Count + TamanoPaginaExportacionAlertas - 1) / TamanoPaginaExportacionAlertas;
        var resultadosPorPagina = new List<ReporteAlertasDevolucionesItemDto>[numeroPaginas];
        var opcionesParalelas = new ParallelOptions
        {
            MaxDegreeOfParallelism = GradoParalelismoMaximoExportacionAlertas,
            CancellationToken = cancellationToken
        };

        await Parallel.ForEachAsync(
            Enumerable.Range(0, numeroPaginas),
            opcionesParalelas,
            async (indicePagina, ct) =>
            {
                var inicio = indicePagina * TamanoPaginaExportacionAlertas;
                var cantidad = Math.Min(TamanoPaginaExportacionAlertas, idsClientePlanProducto.Count - inicio);
                var idsLote = new HashSet<int>(idsClientePlanProducto.GetRange(inicio, cantidad));

                await using var contextPagina = await _dbContextFactory.CreateDbContextAsync(ct);
                var pagosFiltrados = ConstruirQueryBaseDevoluciones(contextPagina, consultaRequest, fechaDesde, fechaHasta)
                    .Where(x => x.IdClientePlanProducto != null && idsLote.Contains(x.IdClientePlanProducto.Value));

                resultadosPorPagina[indicePagina] =
                    await MaterializarDevolucionesDesdePagosPeriodoAsync(pagosFiltrados, contextPagina, ct);
            });

        return resultadosPorPagina
            .SelectMany(static pagina => pagina)
            .OrderBy(x => x.IdentificacionTitular)
            .ToList();
    }

    /// <summary>
    /// Pasos 2–5 de la agregación de devoluciones sobre un <see cref="IQueryable{AlertaDevolucion}"/> ya filtrado.
    /// </summary>
    private static async Task<List<ReporteAlertasDevolucionesItemDto>> MaterializarDevolucionesDesdePagosPeriodoAsync(
        IQueryable<AlertaDevolucion> pagosPeriodo,
        ReportesDbContext context,
        CancellationToken cancellationToken)
    {
        var conteoPorFecha = await pagosPeriodo
            .Where(x => x.IdClientePlanProducto != null && x.FechaPago != null)
            .GroupBy(x => new
            {
                x.IdClientePlanProducto,
                FechaPago = x.FechaPago!.Value.Date
            })
            .Select(g => new
            {
                g.Key.IdClientePlanProducto,
                g.Key.FechaPago,
                Cantidad = g.Count()
            })
            .ToListAsync(cancellationToken);

        var fechasFormateadas = conteoPorFecha
            .GroupBy(x => x.IdClientePlanProducto)
            .Select(g => new
            {
                IdClientePlanProducto = g.Key,
                FechasDevolucion = string.Join(" - ", g.OrderBy(x => x.FechaPago)
                    .Select(x => $"{x.FechaPago:dd/MM/yyyy} ({x.Cantidad})"))
            })
            .ToDictionary(x => x.IdClientePlanProducto!.Value, x => x.FechasDevolucion);

        var contratosAgrupados = await (from pp in pagosPeriodo
                                       join cc in context.ClientesPlanProducto
                                       on pp.IdClientePlanProducto equals cc.IdClientePlanProducto
                                       into ccGroup
                                       from cc in ccGroup.DefaultIfEmpty()
                                       where pp.IdClientePlanProducto != null
                                       group new { pp, cc } by pp.IdClientePlanProducto!.Value into g
                                       select new DevolucionContratoAgrupado
                                       {
                                           IdClientePlanProducto = g.Key,
                                           IdSponsor = g.Max(x => x.pp.IdSponsor),
                                           Sponsor = g.Max(x => x.pp.Sponsor),
                                           IdPlan = g.Max(x => x.pp.IdPlan),
                                           Plan = g.Max(x => x.pp.Plan),
                                           IdProducto = g.Max(x => x.pp.IdProducto),
                                           Producto = g.Max(x => x.pp.Producto),
                                           IdGrupoProducto = g.Max(x => x.pp.IdGrupoProducto),
                                           GrupoProducto = g.Max(x => x.pp.GrupoProducto),
                                           IdVendedor = g.Max(x => x.pp.IdVendedor),
                                           IdentificacionVendedor = g.Max(x => x.pp.IdentificacionVendedor),
                                           NombreVendedor = g.Max(x => x.pp.NombreVendedor),
                                           IdSucursal = g.Max(x => x.pp.IdSucursal),
                                           Sucursal = g.Max(x => x.pp.Sucursal),
                                           IdentificacionTitular = g.Max(x => x.pp.IdentificacionTitular),
                                           NombreTitular = g.Max(x => x.pp.NombreTitular),
                                           Estado = g.Max(x => x.pp.Estado),
                                           ValorDevolucion = g.Sum(x => x.pp.Monto ?? 0m),
                                           FechaUltimaDevolucion = g.Max(x => x.pp.FechaPago),
                                           FechaCancelacion = g.Max(x => x.cc != null ? x.cc.CmpFechaCancelacion : null),
                                           IdJson = g.Max(x => x.pp.IdJson),
                                           DescripcionJson = g.Max(x => x.pp.DescripcionJson)
                                       })
            .ToListAsync(cancellationToken);

        return contratosAgrupados
            .Select(c => new ReporteAlertasDevolucionesItemDto
            {
                IdentificacionTitular = c.IdentificacionTitular,
                NombreTitular = c.NombreTitular,
                ValoresDevueltos = c.ValorDevolucion,
                Estado = c.Estado,
                FechaCancelacion = c.FechaCancelacion.HasValue
                    ? Formato.DateTimeToString(c.FechaCancelacion.Value)
                    : null,
                IdentificacionVendedor = c.IdentificacionVendedor,
                NombreVendedor = c.NombreVendedor,
                Sucursal = c.Sucursal,
                FechaUltimaDevolucion = fechasFormateadas.TryGetValue(c.IdClientePlanProducto, out var fechas)
                    ? fechas
                    : null,
                CamposDinamicos = !string.IsNullOrWhiteSpace(c.DescripcionJson)
                    ? DescripcionJsonHelper.ParsearCamposDinamicos(c.DescripcionJson, null)
                    : null,
                ZonificacionSponsor = !string.IsNullOrWhiteSpace(c.DescripcionJson)
                    ? DescripcionJsonHelper.ConcatenarZonificacion(c.DescripcionJson, null)
                    : null
            })
            .ToList();
    }

    /// <summary>
    /// Construye la query de devoluciones con la lógica completa de agregación:
    /// 1. Filtra pagos del período por FECHA_PAGO
    /// 2. Agrupa por ID_CLIENTE_PLAN_PRODUCTO y FECHA_PAGO para contar
    /// 3. Formatea fechas como "dd/MM/yyyy (cantidad)" y las concatena
    /// 4. Agrupa por ID_CLIENTE_PLAN_PRODUCTO usando MAX y SUM(MONTO)
    /// 5. Hace LEFT JOIN con las fechas formateadas
    /// </summary>
    private static async Task<List<ReporteAlertasDevolucionesItemDto>> ConstruirQueryDevoluciones(
        ReportesDbContext context,
        ReporteAlertasDevolucionesConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken = default)
    {
        var pagosPeriodo = ConstruirQueryBaseDevoluciones(context, request, fechaDesde, fechaHasta);
        var filas = await MaterializarDevolucionesDesdePagosPeriodoAsync(pagosPeriodo, context, cancellationToken);
        return filas.OrderBy(x => x.IdentificacionTitular).ToList();
    }

    private static IQueryable<AlertaDevolucion> ConstruirQueryBaseDevoluciones(
        ReportesDbContext context,
        ReporteAlertasDevolucionesConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta)
    {
        var query = context.AlertasDevoluciones.AsNoTracking().AsQueryable();

        // Aplicar filtros de fecha basados en FECHA_PAGO (según lógica del SQL)
        query = AplicarFiltrosFechaDevoluciones(query, fechaDesde, fechaHasta);

        // Aplicar filtros de sponsors
        query = AplicarFiltroSponsorsDevoluciones(query, request.Sponsors);

        // Aplicar filtros de grupos de producto
        query = AplicarFiltroGruposProductoDevoluciones(query, request.GruposProducto);

        // Aplicar filtros de productos
        query = AplicarFiltroProductosDevoluciones(query, request.Productos);

        // Aplicar filtros de planes
        query = AplicarFiltroPlanesDevoluciones(query, request.Planes);

        // Aplicar filtros dinámicos de zonificación
        query = AplicarFiltrosDinamicosDevoluciones(query, request.FiltrosDinamicos);

        return query;
    }

    /// <summary>
    /// Aplica filtros de fecha basados en FECHA_PAGO (según lógica del SQL).
    /// Rango inclusivo-exclusivo: [fechaDesde 00:00:00, fechaHasta 00:00:00).
    /// El límite superior exclusivo (FECHA_PAGO &lt; fechaHasta.Date) excluye el día entero de fechaHasta.
    /// </summary>
    [SuppressMessage(
        "Maintainability",
        "S1135:Track uses of TODO tags",
        Justification = "Implementación completa. No existe TODO; el comentario describe el rango exclusivo de fechas.")]
    private static IQueryable<AlertaDevolucion> AplicarFiltrosFechaDevoluciones(
        IQueryable<AlertaDevolucion> query,
        DateTime? fechaDesde,
        DateTime fechaHasta)
    {
        if (fechaDesde.HasValue)
        {
            var fechaDesdeInicio = fechaDesde.Value.Date;
            query = query.Where(x => x.FechaPago != null && x.FechaPago >= fechaDesdeInicio);
        }

        var fechaHastaExclusiva = fechaHasta.Date;
        query = query.Where(x => x.FechaPago != null && x.FechaPago < fechaHastaExclusiva);

        return query;
    }

    private static IQueryable<AlertaDevolucion> AplicarFiltroSponsorsDevoluciones(
        IQueryable<AlertaDevolucion> query,
        List<string>? sponsors)
    {
        if (sponsors == null || sponsors.Count == 0)
            return query;

        if (sponsors.Contains(ValorSponsorTodos))
            return query;

        var sponsorIds = sponsors
            .Where(s => short.TryParse(s, out _))
            .Select(short.Parse)
            .ToList();

        if (sponsorIds.Count == 0)
            return query;

        return query.Where(x => x.IdSponsor != null && sponsorIds.Contains(x.IdSponsor.Value));
    }

    private static IQueryable<AlertaDevolucion> AplicarFiltroGruposProductoDevoluciones(
        IQueryable<AlertaDevolucion> query,
        List<string>? gruposProducto)
    {
        if (gruposProducto == null || gruposProducto.Count == 0)
            return query;

        var grupoIds = gruposProducto
            .Where(g => short.TryParse(g, out _))
            .Select(short.Parse)
            .ToList();

        if (grupoIds.Count == 0)
            return query;

        return query.Where(x => x.IdGrupoProducto != null && grupoIds.Contains(x.IdGrupoProducto.Value));
    }

    /// <summary>
    /// Aplica el filtro de productos a la query
    /// </summary>
    private static IQueryable<AlertaDevolucion> AplicarFiltroProductosDevoluciones(
        IQueryable<AlertaDevolucion> query,
        List<string>? productos)
    {
        if (productos == null || productos.Count == 0)
            return query;

        var productoIds = productos
            .Where(p => int.TryParse(p, out _))
            .Select(int.Parse)
            .ToList();

        if (productoIds.Count == 0)
            return query;

        return query.Where(x => x.IdProducto != null && productoIds.Contains(x.IdProducto.Value));
    }

    /// <summary>
    /// Aplica el filtro de planes a la query
    /// </summary>
    private static IQueryable<AlertaDevolucion> AplicarFiltroPlanesDevoluciones(
        IQueryable<AlertaDevolucion> query,
        List<string>? planes)
    {
        if (planes == null || planes.Count == 0)
            return query;

        var planIds = planes
            .Where(p => int.TryParse(p, out _))
            .Select(int.Parse)
            .ToList();

        if (planIds.Count == 0)
            return query;

        return query.Where(x => x.IdPlan != null && planIds.Contains(x.IdPlan.Value));
    }

    private static IQueryable<AlertaDevolucion> AplicarFiltrosDinamicosDevoluciones(
        IQueryable<AlertaDevolucion> query,
        Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        return FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, filtrosDinamicos, x => x.IdJson, null);
    }


    #endregion

}

