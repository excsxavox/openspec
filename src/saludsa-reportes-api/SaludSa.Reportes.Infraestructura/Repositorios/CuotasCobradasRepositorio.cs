using Microsoft.EntityFrameworkCore;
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
using System.Text.Json;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Cuotas Cobradas usando Entity Framework Core con Microsoft Fabric
/// Usa la tabla pre-agregada sl_rp_cuotas_cobradas que contiene todos los datos necesarios
/// </summary>
public class CuotasCobradasRepositorio : ICuotasCobradasRepositorio
{
    private const string ClaveLogMensaje = "Mensaje";
    private const string ValorIdPorDefecto = "0";

    /// <summary>
    /// Tamaño de lote para exportación en paralelo (mismo orden de magnitud que digitalización / detalle con clave surrogate).
    /// </summary>
    private const int TamanoPaginaExportacionCuotasCobradas = 2000;

    /// <summary>
    /// Grado máximo de paralelismo al materializar lotes de exportación.
    /// </summary>
    private const int GradoParalelismoMaximoExportacionCuotasCobradas = 4;

    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el repositorio con la factoría de contexto y el logger.
    /// </summary>
    public CuotasCobradasRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILoggerPort loggerEventGrid)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Obtiene las opciones de filtros (sponsors, grupos de producto, productos, planes) desde la base de datos.
    /// </summary>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>DTO con todas las listas de opciones para los filtros</returns>
    public async Task<ReporteCuotasCobradasFiltrosDto> ObtenerFiltrosAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            // Obtener Sponsors desde la tabla de cuotas cobradas
            var sponsors = await context.CuotasCobradas
                .Where(c => c.IdSponsor != null && c.Sponsor != null)
                .Select(c => new { c.IdSponsor, c.Sponsor })
                .Distinct()
                .OrderBy(s => s.Sponsor)
                .Select(s => new SponsorFiltroDto(
                    s.IdSponsor!.Value.ToString(),
                    s.IdSponsor.Value.ToString(),
                    s.Sponsor!
                ))
                .ToListAsync(cancellationToken);

            // Obtener Grupos de Producto desde la tabla de cuotas cobradas
            var gruposProducto = await context.CuotasCobradas
                .Where(c => c.IdGrupoProducto != null && c.CmpNombreGrupoProducto != null)
                .Select(c => new
                {
                    c.IdGrupoProducto,
                    c.CmpNombreGrupoProducto,
                    c.IdSponsor
                })
                .Distinct()
                .OrderBy(g => g.CmpNombreGrupoProducto)
                .Select(g => new GrupoProductoFiltroDto(
                    g.IdGrupoProducto!.Value.ToString(),
                    g.IdGrupoProducto.Value.ToString(),
                    g.CmpNombreGrupoProducto!,
                    g.IdSponsor != null ? g.IdSponsor.ToString()! : ValorIdPorDefecto
                ))
                .ToListAsync(cancellationToken);

            // Obtener Productos desde la tabla de cuotas cobradas
            var productos = await context.CuotasCobradas
                .Where(c => c.IdProducto != null && c.CmpProducto != null)
                .Select(c => new
                {
                    c.IdProducto,
                    c.CmpProducto,
                    c.IdGrupoProducto,
                    c.IdSponsor
                })
                .Distinct()
                .OrderBy(p => p.CmpProducto)
                .Select(p => new ProductoFiltroDto(
                    p.IdProducto!.Value.ToString(),
                    p.IdProducto.Value.ToString(),
                    p.CmpProducto!,
                    p.IdGrupoProducto != null ? p.IdGrupoProducto.ToString()! : ValorIdPorDefecto
                ))
                .ToListAsync(cancellationToken);

            // Obtener Planes desde la tabla de cuotas cobradas
            var planesRaw = await context.CuotasCobradas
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
                    p.IdProducto != null ? p.IdProducto.ToString()! : ValorIdPorDefecto))
                .ToList();

            // Zonificaciones - Por ahora vacío, se debe obtener de forma dinámica según sponsor
            var zonificaciones = new List<ZonificacionFiltroDto>();

            return new ReporteCuotasCobradasFiltrosDto(
                Sponsors: sponsors,
                GruposProducto: gruposProducto,
                Productos: productos,
                Planes: planes,
                Zonificaciones: zonificaciones
            );
        }
        catch (Exception ex) when (ex is not OperationCanceledException && ex is not ArgumentException)
        {
            const string mensaje = "Error al obtener filtros";
            _loggerEventGrid.Error(
                mensaje,
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException(mensaje, ex);
        }
    }

    /// <summary>
    /// Consulta cuotas cobradas con los filtros especificados y paginación.
    /// </summary>
    /// <param name="request">Criterios de la consulta (sponsors, grupos, productos, planes, zonificación)</param>
    /// <param name="fechaDesde">Inicio del rango de cobertura (opcional)</param>
    /// <param name="fechaHasta">Fin del rango de cobertura</param>
    /// <param name="pagina">Página solicitada (base 1)</param>
    /// <param name="tamanoPagina">Cantidad de registros por página</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ítems y total de registros que coinciden con los filtros</returns>
    public async Task<(List<ReporteCuotasCobradasItemDto> Datos, int TotalRegistros)> ConsultarCuotasCobradasAsync(
        ReporteCuotasCobradasConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var query = ConstruirQueryCuotasCobradas(context, request, fechaDesde, fechaHasta);

            // Optimización: Usar helper centralizado para COUNT optimizado
            var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);

            // Paginación - Ordenar por FechaCoberturaDesde descendente (equivalente a FechaVenta)
            var resultados = await query
                .OrderByDescending(x => x.FechaCoberturaDesde)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            var datos = resultados.Select(r => MapearACuotasCobradasItemDto(r)).ToList();

            return (datos, totalRegistros);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && ex is not ArgumentException)
        {
            const string mensaje = "Error al consultar cuotas cobradas";
            _loggerEventGrid.Error(
                mensaje,
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException(mensaje, ex);
        }
    }

    /// <summary>
    /// Consulta todas las cuotas cobradas que coinciden con los filtros, sin paginación, para exportación.
    /// </summary>
    /// <param name="request">Criterios de la consulta (sponsors, grupos, productos, planes, zonificación)</param>
    /// <param name="fechaDesde">Inicio del rango de cobertura (opcional)</param>
    /// <param name="fechaHasta">Fin del rango de cobertura</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ítems para exportar</returns>
    public async Task<List<ReporteCuotasCobradasItemDto>> ConsultarCuotasCobradasParaExportarAsync(
        ReporteCuotasCobradasExportarRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var consultaRequest = new ReporteCuotasCobradasConsultaRequest(
                FechaHasta: Formato.DateTimeToString(fechaHasta) ?? string.Empty,
                FechaDesde: fechaDesde.HasValue ? (Formato.DateTimeToString(fechaDesde.Value) ?? null) : null,
                Sponsors: request.Sponsors,
                GruposProducto: request.GruposProducto,
                Productos: request.Productos,
                Planes: request.Planes,
                Zonificaciones: request.Zonificaciones
            )
            {
                FiltrosDinamicos = request.FiltrosDinamicos
            };

            List<CuotaCobrada> resultados;
            await using (var contextExport = await _dbContextFactory.CreateDbContextAsync(cancellationToken))
            {
                var query = ConstruirQueryCuotasCobradas(contextExport, consultaRequest, fechaDesde, fechaHasta);
                var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);
                if (totalRegistros == 0)
                    return new List<ReporteCuotasCobradasItemDto>();

                resultados = await ExportarCuotasCobradasPorLotesOffsetEnParaleloAsync(
                    consultaRequest,
                    fechaDesde,
                    fechaHasta,
                    totalRegistros,
                    cancellationToken);
            }

            return resultados.Select(r => MapearACuotasCobradasItemDto(r)).ToList();
        }
        catch (Exception ex) when (ex is not OperationCanceledException && ex is not ArgumentException)
        {
            const string mensaje = "Error al exportar cuotas cobradas";
            _loggerEventGrid.Error(
                mensaje,
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException(mensaje, ex);
        }
    }

    /// <summary>
    /// Materializa la exportación por ventanas <c>OFFSET</c>/<c>FETCH</c> disjuntas con paralelismo acotado y un contexto por lote.
    /// La entidad no expone identificador surrogate; el reparto por offset respeta el mismo <c>ORDER BY</c> que la exportación monolítica.
    /// </summary>
    /// <param name="consultaRequest">Criterios de consulta (equivalente al request de exportación).</param>
    /// <param name="fechaDesde">Inicio del rango de vigencia (opcional).</param>
    /// <param name="fechaHasta">Fin del rango de vigencia.</param>
    /// <param name="totalRegistros">Total ya calculado con los mismos filtros.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Filas en el mismo orden global que una única consulta ordenada por cobertura descendente.</returns>
    private async Task<List<CuotaCobrada>> ExportarCuotasCobradasPorLotesOffsetEnParaleloAsync(
        ReporteCuotasCobradasConsultaRequest consultaRequest,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        int totalRegistros,
        CancellationToken cancellationToken)
    {
        var numeroPaginas = (totalRegistros + TamanoPaginaExportacionCuotasCobradas - 1) / TamanoPaginaExportacionCuotasCobradas;
        var resultadosPorPagina = new List<CuotaCobrada>[numeroPaginas];
        var opcionesParalelas = new ParallelOptions
        {
            MaxDegreeOfParallelism = GradoParalelismoMaximoExportacionCuotasCobradas,
            CancellationToken = cancellationToken
        };

        await Parallel.ForEachAsync(
            Enumerable.Range(0, numeroPaginas),
            opcionesParalelas,
            async (indicePagina, ct) =>
            {
                var inicio = indicePagina * TamanoPaginaExportacionCuotasCobradas;
                var cantidad = Math.Min(TamanoPaginaExportacionCuotasCobradas, totalRegistros - inicio);

                await using var contextPagina = await _dbContextFactory.CreateDbContextAsync(ct);
                var queryPorVentana = ConstruirQueryCuotasCobradas(contextPagina, consultaRequest, fechaDesde, fechaHasta)
                    .OrderByDescending(x => x.FechaCoberturaDesde)
                    .Skip(inicio)
                    .Take(cantidad);

                resultadosPorPagina[indicePagina] = await queryPorVentana.ToListAsync(ct);
            });

        return resultadosPorPagina.SelectMany(static pagina => pagina).ToList();
    }

    // Métodos privados auxiliares

    /// <summary>
    /// Construye la query base para consultar cuotas cobradas aplicando todos los filtros.
    /// IMPORTANTE: La consulta incluye TODOS los registros independientemente del valor de CuotasCobradas
    /// (incluye registros con 0, 1 o más cuotas cobradas). No se aplica ningún filtro sobre el campo CuotasCobradas.
    /// </summary>
    /// <param name="context">Contexto de base de datos</param>
    /// <param name="request">Criterios de la consulta</param>
    /// <param name="fechaDesde">Inicio del rango de cobertura (opcional)</param>
    /// <param name="fechaHasta">Fin del rango de cobertura</param>
    /// <returns>Query configurada con todos los filtros aplicados</returns>
    private static IQueryable<CuotaCobrada> ConstruirQueryCuotasCobradas(
        ReportesDbContext context,
        ReporteCuotasCobradasConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta)
    {
        var query = context.CuotasCobradas
            .AsNoTracking()
            .AsQueryable();

        // Filtro por rango de fechas usando FECHA_VIGENCIA
        // Coincide con la consulta SQL confirmada por el usuario: WHERE FECHA_VIGENCIA >= fechaDesde AND FECHA_VIGENCIA < fechaHasta
        if (fechaDesde.HasValue)
        {
            query = query.Where(c =>
                c.FechaVigencia != null &&
                c.FechaVigencia.Value >= fechaDesde.Value &&
                c.FechaVigencia.Value <= fechaHasta);
        }
        else
        {
            query = query.Where(c =>
                c.FechaVigencia != null &&
                c.FechaVigencia.Value <= fechaHasta);
        }

        // NOTA: No se aplica ningún filtro sobre CuotasCobradas para incluir todos los registros
        // (0, 1 o más cuotas cobradas). Si la tabla solo contiene registros con 0 cuotas cobradas,
        // el problema está en la fuente de datos, no en esta consulta.

        // Aplicar filtros solo si NO están marcados como "Todos" en SeleccionadoTodos
        var seleccionadoTodos = request.SeleccionadoTodos ?? new List<string>();

        if (!seleccionadoTodos.Contains("sponsor", StringComparer.OrdinalIgnoreCase))
            query = AplicarFiltroSponsorsCuotas(query, request.Sponsors);

        if (!seleccionadoTodos.Contains("grupoProducto", StringComparer.OrdinalIgnoreCase))
            query = AplicarFiltroGruposProductoCuotas(query, request.GruposProducto);

        if (!seleccionadoTodos.Contains("producto", StringComparer.OrdinalIgnoreCase))
            query = AplicarFiltroProductosCuotas(query, request.Productos);

        if (!seleccionadoTodos.Contains("plan", StringComparer.OrdinalIgnoreCase))
            query = AplicarFiltroPlanesCuotas(query, request.Planes);

        // Los filtros dinámicos también deben respetar SeleccionadoTodos
        var filtrosDinamicosFiltrados = request.FiltrosDinamicos?
            .Where(f => !seleccionadoTodos.Contains(f.Key, StringComparer.OrdinalIgnoreCase))
            .ToDictionary(f => f.Key, f => f.Value);

        query = AplicarFiltrosDinamicosCuotas(query, filtrosDinamicosFiltrados);

        return query;
    }

    /// <summary>
    /// Mapea una entidad CuotaCobrada a su DTO correspondiente manteniendo compatibilidad con el frontend
    /// Los campos de zonificación (region, zona, agencia, etc.) se extraen del DESCRIPCION_JSON
    /// y se agregan como campos dinámicos que se serializan como propiedades directas del JSON
    /// </summary>
    /// <param name="r">Registro a mapear al DTO</param>
    /// <returns>DTO mapeado con todos los campos necesarios</returns>
    private static ReporteCuotasCobradasItemDto MapearACuotasCobradasItemDto(CuotaCobrada r)
    {
        var dto = new ReporteCuotasCobradasItemDto
        {
            // Usar FechaCoberturaDesde como FechaVenta para mantener compatibilidad con frontend
            FechaVenta = Formato.DateTimeToString(r.FechaCoberturaDesde),
            IdentificacionTitular = r.IdentificacionTitular,
            NombreTitular = r.NombreTitular,
            IdentificacionVendedor = r.IdentificacionVendedor,
            NombreVendedor = r.NombreVendedor,
            // Mapear CuotasCobradas directamente sin convertir null a 0 para preservar el valor real
            CuotasCobradas = r.CuotasCobradas,
            FechaCoberturaDesde = Formato.DateTimeToString(r.FechaCoberturaDesde),
            FechaCoberturaHasta = Formato.DateTimeToString(r.FechaCoberturaHasta),
            FechaPrimerPago = Formato.DateTimeToString(r.FechaPrimerPago),
            // Usar FechaUltimoPago como FechaRealUltimoPago
            FechaRealUltimoPago = Formato.DateTimeToString(r.FechaUltimoPago),
            // Mapear NumCitas directamente para preservar el valor real
            NumCitas = r.NumCitas,
            // Mapear Estado
            Estado = r.Estado,
            MotivoCancelacion = r.MotivoCancelacion,
            IdentificacionContratante = r.IdentificacionContratante,
            NombreContratante = r.NombreContratante,
            Producto = r.CmpProducto,
            Plan = r.Plan,
            GrupoProducto = r.CmpNombreGrupoProducto,
            DescripcionJson = r.DescripcionJson
        };

        // Parsear DESCRIPCION_JSON y agregar campos dinámicos (region, zona, agencia, etc.)
        // Estos campos se serializarán como propiedades directas del JSON gracias a [JsonExtensionData]
        // Ejemplo: {"region": "REGION 04", "zona": "ZONA SIERRA CENTRO", "agencia": "530 AG.ATAHUALPA"}
        // se serializa como: "region": "REGION 04", "zona": "ZONA SIERRA CENTRO", "agencia": "530 AG.ATAHUALPA"
        if (!string.IsNullOrWhiteSpace(r.DescripcionJson))
        {
            var camposParseados = DescripcionJsonHelper.ParsearCamposDinamicos(r.DescripcionJson, null);
            dto.CamposDinamicos = camposParseados;
            dto.ZonificacionSponsor = DescripcionJsonHelper.ConcatenarZonificacion(r.DescripcionJson, null);
        }

        return dto;
    }

    /// <summary>
    /// Parsea una lista de strings a una lista de enteros, filtrando valores inválidos
    /// </summary>
    /// <param name="valores">Strings a parsear (IDs como texto)</param>
    /// <returns>Lista de enteros parseados, lista vacía si no hay valores válidos</returns>
    private static List<int> ParsearIdsInt(List<string>? valores)
    {
        if (valores == null || valores.Count == 0)
        {
            return new List<int>();
        }

        return valores
            .Where(v => !string.IsNullOrWhiteSpace(v) && int.TryParse(v, out _))
            .Select(int.Parse)
            .ToList();
    }

    /// <summary>
    /// Parsea una lista de strings a una lista de shorts, filtrando valores inválidos
    /// </summary>
    /// <param name="valores">Strings a parsear (IDs como texto)</param>
    /// <returns>Lista de shorts parseados, lista vacía si no hay valores válidos</returns>
    private static List<short> ParsearIdsShort(List<string>? valores)
    {
        if (valores == null || valores.Count == 0)
        {
            return new List<short>();
        }

        return valores
            .Where(v => !string.IsNullOrWhiteSpace(v) && short.TryParse(v, out _))
            .Select(short.Parse)
            .ToList();
    }


    /// <summary>
    /// Aplica el filtro de sponsors a la query
    /// </summary>
    /// <param name="query">Query base</param>
    /// <param name="sponsors">Lista de IDs de sponsors a filtrar</param>
    /// <returns>Query con el filtro de sponsors aplicado</returns>
    private static IQueryable<CuotaCobrada> AplicarFiltroSponsorsCuotas(
        IQueryable<CuotaCobrada> query,
        List<string>? sponsors)
    {
        var idsSponsors = ParsearIdsShort(sponsors);
        if (idsSponsors.Count > 0)
        {
            query = query.Where(c => c.IdSponsor != null && idsSponsors.Contains(c.IdSponsor.Value));
        }

        return query;
    }

    /// <summary>
    /// Aplica el filtro de grupos de producto a la query
    /// </summary>
    /// <param name="query">Query base</param>
    /// <param name="gruposProducto">Lista de IDs de grupos de producto a filtrar</param>
    /// <returns>Query con el filtro de grupos de producto aplicado</returns>
    private static IQueryable<CuotaCobrada> AplicarFiltroGruposProductoCuotas(
        IQueryable<CuotaCobrada> query,
        List<string>? gruposProducto)
    {
        var idsGruposProducto = ParsearIdsShort(gruposProducto);
        if (idsGruposProducto.Count > 0)
        {
            query = query.Where(c => c.IdGrupoProducto != null && idsGruposProducto.Contains(c.IdGrupoProducto.Value));
        }

        return query;
    }

    /// <summary>
    /// Aplica el filtro de productos a la query
    /// </summary>
    /// <param name="query">Query base</param>
    /// <param name="productos">Lista de IDs de productos a filtrar</param>
    /// <returns>Query con el filtro de productos aplicado</returns>
    private static IQueryable<CuotaCobrada> AplicarFiltroProductosCuotas(
        IQueryable<CuotaCobrada> query,
        List<string>? productos)
    {
        var idsProductos = ParsearIdsInt(productos);
        if (idsProductos.Count > 0)
        {
            query = query.Where(c => c.IdProducto != null && idsProductos.Contains(c.IdProducto.Value));
        }

        return query;
    }

    /// <summary>
    /// Aplica el filtro de planes a la query
    /// </summary>
    /// <param name="query">Query base</param>
    /// <param name="planes">Lista de IDs de planes a filtrar</param>
    /// <returns>Query con el filtro de planes aplicado</returns>
    private static IQueryable<CuotaCobrada> AplicarFiltroPlanesCuotas(
        IQueryable<CuotaCobrada> query,
        List<string>? planes)
    {
        var idsPlanes = ParsearIdsInt(planes);
        if (idsPlanes.Count > 0)
        {
            query = query.Where(c => c.IdPlanProducto != null && idsPlanes.Contains(c.IdPlanProducto.Value));
        }

        return query;
    }

    /// <summary>
    /// Aplica filtros dinámicos basados en JSON a la query
    /// </summary>
    /// <param name="query">Query base</param>
    /// <param name="filtrosDinamicos">Diccionario con filtros dinámicos a aplicar</param>
    /// <returns>Query con los filtros dinámicos aplicados</returns>
    private static IQueryable<CuotaCobrada> AplicarFiltrosDinamicosCuotas(
        IQueryable<CuotaCobrada> query,
        Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        return FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, filtrosDinamicos, c => c.IdJson, null);
    }
}
