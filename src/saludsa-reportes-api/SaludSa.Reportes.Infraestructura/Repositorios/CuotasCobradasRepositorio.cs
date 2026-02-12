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
            var planes = await context.CuotasCobradas
                .Where(c => c.IdPlanProducto != null && c.Plan != null)
                .Select(c => new
                {
                    c.IdPlanProducto,
                    c.Plan,
                    c.IdProducto
                })
                .Distinct()
                .OrderBy(p => p.Plan)
                .Select(p => new PlanFiltroDto(
                    p.IdPlanProducto!.Value.ToString(),
                    p.IdPlanProducto.Value.ToString(),
                    p.Plan!,
                    p.IdProducto != null ? p.IdProducto.ToString()! : ValorIdPorDefecto
                ))
                .ToListAsync(cancellationToken);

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
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener filtros",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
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
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar cuotas cobradas",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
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
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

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

            var query = ConstruirQueryCuotasCobradas(context, consultaRequest, fechaDesde, fechaHasta);

            // Sin límite para exportación
            var resultados = await query
                .OrderByDescending(x => x.FechaCoberturaDesde)
                .ToListAsync(cancellationToken);

            var datos = resultados.Select(r => MapearACuotasCobradasItemDto(r)).ToList();

            return datos;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al exportar cuotas cobradas",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    // Métodos privados auxiliares

    /// <summary>
    /// Construye la query base para consultar cuotas cobradas aplicando todos los filtros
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

        // Filtro por rango de fechas: incluir registros donde el rango completo de cobertura esté dentro del rango solicitado
        // Un registro se incluye si:
        // - FechaCoberturaDesde >= fechaDesde (el inicio de la cobertura está dentro o después del inicio del rango) - solo si fechaDesde viene
        // - FechaCoberturaHasta <= fechaHasta (el fin de la cobertura está dentro o antes del fin del rango)
        // Esta lógica coincide con la consulta SQL: WHERE FECHA_COBERTURA_DESDE >= fechaDesde AND FECHA_COBERTURA_HASTA <= fechaHasta
        if (fechaDesde.HasValue)
        {
            query = query.Where(c => 
                c.FechaCoberturaDesde != null &&
                c.FechaCoberturaDesde.Value >= fechaDesde.Value &&
                c.FechaCoberturaHasta != null &&
                c.FechaCoberturaHasta.Value <= fechaHasta);
        }
        else
        {
            query = query.Where(c => 
                c.FechaCoberturaHasta != null &&
                c.FechaCoberturaHasta.Value <= fechaHasta);
        }

        // Aplicar filtros
        query = AplicarFiltroSponsorsCuotas(query, request.Sponsors);
        query = AplicarFiltroGruposProductoCuotas(query, request.GruposProducto);
        query = AplicarFiltroProductosCuotas(query, request.Productos);
        query = AplicarFiltroPlanesCuotas(query, request.Planes);
        query = AplicarFiltrosDinamicosCuotas(query, request.FiltrosDinamicos);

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
            // Estado no está en la nueva tabla, dejar null
            Estado = null,
            MotivoCancelacion = r.MotivoCancelacion,
            IdentificacionContratante = r.IdentificacionContratante,
            NombreContratante = r.NombreContratante,
            Producto = r.CmpProducto,
            Plan = r.Plan,
            GrupoProducto = r.CmpNombreGrupoProducto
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
            
            // Extraer campos específicos de zonificación como propiedades separadas
            if (camposParseados != null)
            {
                // Buscar "region" (case-insensitive gracias a StringComparer.OrdinalIgnoreCase en ParsearCamposDinamicos)
                dto.Region = camposParseados.TryGetValue("region", out var region) ? region?.ToString() : null;
                
                // Buscar "zona" (case-insensitive)
                dto.Zona = camposParseados.TryGetValue("zona", out var zona) ? zona?.ToString() : null;
                
                // Buscar "sucursal" (case-insensitive)
                dto.Sucursal = camposParseados.TryGetValue("sucursal", out var sucursal) ? sucursal?.ToString() : null;
            }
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
        if (filtrosDinamicos == null || filtrosDinamicos.Count == 0)
        {
            return query;
        }

        foreach (var filtro in filtrosDinamicos)
        {
            var pattern = FiltrosDinamicosHelper.ProcesarFiltro(filtro, null);
            if (pattern != null)
            {
                query = query.Where(c => c.IdJson != null && EF.Functions.Like(c.IdJson, pattern));
            }
        }

        return query;
    }
}
