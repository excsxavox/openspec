using AutoMapper;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Helpers;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Utilities.Fecha;
using static Reportes.Aplicacion.DTOs.EstadoDocumentosFiltro;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de digitalización usando Entity Framework Core con Microsoft Fabric
/// </summary>
public class DigitalizacionRepositorio : IDigitalizacionRepositorio
{
    private const int TamanoPaginaExportacionDigitalizacion = 2000;
    private const int GradoParalelismoMaximoExportacionDigitalizacion = 4;

    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly IMapper _mapper;

    /// <summary>
    /// Inicializa el repositorio con la factoría de contexto y mapper.
    /// </summary>
    public DigitalizacionRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        IMapper mapper)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    /// <summary>
    /// Consulta digitalizaciones con los filtros especificados y paginación.
    /// </summary>
    public async Task<(List<ReporteDigitalizacionItemDto> Datos, int TotalRegistros)> ConsultarDigitalizacionAsync(
        ReporteDigitalizacionConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var filtros = CrearFiltrosConfig(request);
        var query = AplicarFiltrosDigitalizacion(context, filtros);

        // Optimización: Usar helper centralizado para COUNT optimizado
        var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);

        var resultados = await query
            .OrderByDescending(dd => dd.FechaVenta)
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .ToListAsync(cancellationToken);

        var datos = _mapper.Map<List<ReporteDigitalizacionItemDto>>(resultados);

        return (datos, totalRegistros);
    }

    /// <summary>
    /// Consulta todas las digitalizaciones que coinciden con los filtros, sin paginación, para exportación.
    /// </summary>
    public async Task<List<ReporteDigitalizacionItemDto>> ConsultarDigitalizacionParaExportarAsync(
        ReporteDigitalizacionExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        var filtros = CrearFiltrosConfig(request);

        List<DetalleDigitalizacion> listaDetalle;
        await using (var contextExport = await _dbContextFactory.CreateDbContextAsync(cancellationToken))
        {
            var query = AplicarFiltrosDigitalizacion(contextExport, filtros);
            var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);
            if (totalRegistros == 0)
                return new List<ReporteDigitalizacionItemDto>();

            var hayRegistrosSinId = await query.AnyAsync(dd => dd.IdClientePlanProducto == null, cancellationToken);

            var idsUnicos = (await query
                .Where(dd => dd.IdClientePlanProducto != null)
                .OrderByDescending(dd => dd.FechaVenta)
                .Select(dd => dd.IdClientePlanProducto!.Value)
                .ToListAsync(cancellationToken)).Distinct().ToList();

            var datosPorLotes = idsUnicos.Count > 0
                ? await ExportarDigitalizacionPorLotesEnParaleloAsync(filtros, idsUnicos, cancellationToken)
                : new List<DetalleDigitalizacion>();

            var sinId = hayRegistrosSinId
                ? await ConsultarDigitalizacionSinIdClientePlanProductoParaExportarAsync(filtros, cancellationToken)
                : new List<DetalleDigitalizacion>();

            listaDetalle = datosPorLotes.Concat(sinId)
                .OrderByDescending(dd => dd.FechaVenta)
                .ToList();
        }

        return _mapper.Map<List<ReporteDigitalizacionItemDto>>(listaDetalle);
    }

    /// <summary>
    /// Configuración de filtros para el reporte de digitalización
    /// </summary>
    private sealed class FiltrosDigitalizacionConfig
    {
        public string? FechaDesdeStr { get; set; }
        public string? FechaHastaStr { get; set; }
        /// <summary>IDs de producto (ID_PRODUCTO). Filtra por producto específico.</summary>
        public List<string>? ProductosIds { get; set; }
        /// <summary>IDs de grupo de producto (ID_GRUPO_PRODUCTO). Filtra por grupo de producto.</summary>
        public List<string>? GruposProductoIds { get; set; }
        public List<string>? Planes { get; set; }
        public List<string>? Sponsors { get; set; }
        public List<string>? Asesor { get; set; }
        public string? Estado { get; set; }
        public string? IdentificacionTitular { get; set; }
        public string? Documentos { get; set; }
        public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
    }

    private const string SeleccionadoTodosProductos = "productos";
    private const string SeleccionadoTodosGruposProducto = "gruposproducto";
    private const string SeleccionadoTodosGrupoProducto = "grupoproducto";

    private const string ClaveFiltroAsesor = "asesor";

    /// <summary>
    /// Crea la configuración de filtros desde un request de consulta o exportación.
    /// FiltrosDinamicos vía JsonExtensionData (patrón directo). Region, zona, agencia se aplican a ID_JSON.
    /// Asesor se extrae de FiltrosDinamicos y se filtra por ID_VENDEDOR.
    /// Si seleccionadoTodos contiene "región"/"zona"/"agencia"/"gruposProducto"/"asesor" no se aplica ese filtro.
    /// </summary>
    private static FiltrosDigitalizacionConfig CrearFiltrosConfig(ReporteDigitalizacionFiltrosRequest request)
    {
        var seleccionados = request.SeleccionadoTodos?
            .Select(s => s?.Trim().ToLowerInvariant())
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Cast<string>()
            .ToHashSet(StringComparer.OrdinalIgnoreCase) ?? new HashSet<string>();

        var filtrosDinamicos = request.FiltrosDinamicos != null
            ? new Dictionary<string, JsonElement>(request.FiltrosDinamicos)
            : new Dictionary<string, JsonElement>();

        // Quitar "asesor" de FiltrosDinamicos siempre: solo aplica a ID_VENDEDOR; si quedara, se filtraría mal por ID_JSON.
        List<string>? asesor = null;
        if (filtrosDinamicos.TryGetValue(ClaveFiltroAsesor, out var asesorElement))
        {
            if (!seleccionados.Contains(ClaveFiltroAsesor))
            {
                asesor = ExtraerListaDesdeJsonElement(asesorElement);
            }

            filtrosDinamicos.Remove(ClaveFiltroAsesor);
        }

        var productosTodos = seleccionados.Contains(SeleccionadoTodosProductos);
        var gruposProductoTodos = seleccionados.Contains(SeleccionadoTodosGruposProducto) || seleccionados.Contains(SeleccionadoTodosGrupoProducto);

        List<string>? productosIds = null;
        if (!productosTodos && request.Productos != null && request.Productos.Count > 0)
            productosIds = request.Productos;

        List<string>? gruposProductoIds = null;
        if (!gruposProductoTodos && request.GruposProducto != null && request.GruposProducto.Count > 0)
            gruposProductoIds = request.GruposProducto;

        return new FiltrosDigitalizacionConfig
        {
            FechaDesdeStr = request.FechaDesde,
            FechaHastaStr = request.FechaHasta,
            ProductosIds = productosIds,
            GruposProductoIds = gruposProductoIds,
            Planes = request.Planes,
            Sponsors = request.Sponsors,
            Asesor = asesor?.Count > 0 ? asesor : null,
            Estado = request.Estado,
            IdentificacionTitular = request.IdentificacionTitular,
            Documentos = request.Documentos,
            FiltrosDinamicos = filtrosDinamicos.Count > 0 ? filtrosDinamicos : null
        };
    }

    /// <summary>
    /// Extrae una lista de strings desde un JsonElement (string, number o array).
    /// </summary>
    private static List<string>? ExtraerListaDesdeJsonElement(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Null)
            return null;

        var lista = element.ValueKind switch
        {
            JsonValueKind.String => string.IsNullOrWhiteSpace(element.GetString()) ? null : new List<string> { element.GetString()! },
            JsonValueKind.Number => new List<string> { element.GetInt32().ToString() },
            JsonValueKind.Array => element.EnumerateArray()
                .Select(ConvertirElementoJsonAString)
                .OfType<string>()
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .ToList(),
            _ => null
        };

        return lista?.Count > 0 ? lista : null;
    }

    /// <summary>
    /// Convierte un JsonElement a string según su ValueKind (String, Number o null para otros tipos).
    /// </summary>
    private static string? ConvertirElementoJsonAString(JsonElement e)
    {
        return e.ValueKind switch
        {
            JsonValueKind.String => e.GetString(),
            JsonValueKind.Number => e.GetInt32().ToString(),
            _ => null
        };
    }

    /// <summary>
    /// Centraliza la lógica de filtrado para el reporte de digitalización.
    /// Cuando identificacionTitular tiene valor, no se aplica filtro de fechas (búsqueda solo por IDENTIFICACION_TITULAR).
    /// </summary>
    private static IQueryable<DetalleDigitalizacion> AplicarFiltrosDigitalizacion(
        ReportesDbContext context,
        FiltrosDigitalizacionConfig filtros)
    {
        var query = context.DetalleDigitalizaciones.AsNoTracking().AsQueryable();

        var buscaSoloPorIdentificacion = !string.IsNullOrWhiteSpace(filtros.IdentificacionTitular);
        if (!buscaSoloPorIdentificacion)
        {
            DateTime? fechaDesde = null;
            if (!string.IsNullOrWhiteSpace(filtros.FechaDesdeStr))
            {
                var parsed = Formato.StringToDateTime(filtros.FechaDesdeStr)
                    ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.");
                fechaDesde = parsed.Date;
            }

            var fechaHasta = Formato.StringToDateTime(filtros.FechaHastaStr)
                ?? throw new ArgumentException("El campo 'FechaHasta' es obligatorio cuando no se proporciona identificacionTitular.");
            query = AplicarFiltroFechaDigitalizacion(query, fechaDesde, fechaHasta);
        }
        query = AplicarFiltroProductosDigitalizacion(query, filtros.ProductosIds);
        query = AplicarFiltroGruposProductoDigitalizacion(query, filtros.GruposProductoIds);
        query = AplicarFiltroPlanesDigitalizacion(query, filtros.Planes);
        query = AplicarFiltroSponsorsDigitalizacion(query, filtros.Sponsors);
        query = AplicarFiltroAsesorDigitalizacion(query, filtros.Asesor);
        query = AplicarFiltroEstadoDigitalizacion(query, filtros.Estado);
        query = AplicarFiltroIdentificacionTitularDigitalizacion(query, filtros.IdentificacionTitular);
        query = AplicarFiltroDocumentosDigitalizacion(query, filtros.Documentos);
        query = AplicarFiltrosDinamicosDigitalizacion(query, filtros.FiltrosDinamicos);

        return query;
    }

    /// <summary>
    /// Aplica filtro por estado de documentos (columna DOCUMENTO_DIGITALIZADO).
    /// Valores: "digitalizados" (no null/vacío), "pendientes" (null o vacío), "todos" o null (sin filtro).
    /// </summary>
    private static IQueryable<DetalleDigitalizacion> AplicarFiltroDocumentosDigitalizacion(
        IQueryable<DetalleDigitalizacion> query,
        string? documentos)
    {
        var valor = documentos?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(valor) || valor == Todos)
            return query;

        return valor switch
        {
            Digitalizados => query.Where(dd => dd.DocumentoDigitalizado != null && dd.DocumentoDigitalizado != ""),
            Pendientes => query.Where(dd => dd.DocumentoDigitalizado == null || dd.DocumentoDigitalizado == ""),
            _ => query
        };
    }

    /// <summary>
    /// Aplica filtro por rango de fechas (FECHA_COBERTURA_DESDE entre fechaDesde y fechaHasta).
    /// </summary>
    private static IQueryable<DetalleDigitalizacion> AplicarFiltroFechaDigitalizacion(
        IQueryable<DetalleDigitalizacion> query,
        DateTime? fechaDesde,
        DateTime fechaHasta)
    {
        var fechaHastaExclusiva = FechaHelper.CalcularFechaHastaExclusiva(fechaHasta);
        
        if (fechaDesde.HasValue)
        {
            return query.Where(dd => dd.FechaVenta >= fechaDesde.Value && dd.FechaVenta < fechaHastaExclusiva);
        }
        else
        {
            return query.Where(dd => dd.FechaVenta < fechaHastaExclusiva);
        }
    }

    /// <summary>
    /// Filtra por IDs de producto (columna ID_PRODUCTO); si la lista es null o vacía no aplica filtro.
    /// </summary>
    private static IQueryable<DetalleDigitalizacion> AplicarFiltroProductosDigitalizacion(
        IQueryable<DetalleDigitalizacion> query,
        List<string>? productosIds)
    {
        var idsValidos = ParsearIdsInt(productosIds);
        if (idsValidos.Count == 0)
            return query;
        return query.Where(dd => dd.IdProducto != null && idsValidos.Contains(dd.IdProducto.Value));
    }

    /// <summary>
    /// Filtra por IDs de grupo de producto (columna ID_GRUPO_PRODUCTO); si la lista es null o vacía no aplica filtro.
    /// </summary>
    private static IQueryable<DetalleDigitalizacion> AplicarFiltroGruposProductoDigitalizacion(
        IQueryable<DetalleDigitalizacion> query,
        List<string>? gruposProductoIds)
    {
        var idsValidos = ParsearIdsShort(gruposProductoIds);
        if (idsValidos.Count == 0)
            return query;
        return query.Where(dd => dd.IdGrupoProducto != null && idsValidos.Contains(dd.IdGrupoProducto.Value));
    }

    /// <summary>
    /// Filtra por IDs de plan; si la lista es null o vacía no aplica filtro.
    /// </summary>
    private static IQueryable<DetalleDigitalizacion> AplicarFiltroPlanesDigitalizacion(
        IQueryable<DetalleDigitalizacion> query,
        List<string>? planes)
    {
        var idsValidos = ParsearIdsInt(planes);
        if (idsValidos.Count == 0)
            return query;
        return query.Where(dd => dd.IdPlan != null && idsValidos.Contains(dd.IdPlan.Value));
    }

    /// <summary>
    /// Filtra por IDs de sponsor; si la lista es null o vacía no aplica filtro.
    /// </summary>
    private static IQueryable<DetalleDigitalizacion> AplicarFiltroSponsorsDigitalizacion(
        IQueryable<DetalleDigitalizacion> query,
        List<string>? sponsors)
    {
        var idsValidos = ParsearIdsShort(sponsors);
        if (idsValidos.Count == 0)
            return query;
        return query.Where(dd => dd.IdSponsor != null && idsValidos.Contains(dd.IdSponsor.Value));
    }

    /// <summary>
    /// Filtra por IDs de asesor (columna ID_VENDEDOR); si la lista es null o vacía no aplica filtro.
    /// </summary>
    private static IQueryable<DetalleDigitalizacion> AplicarFiltroAsesorDigitalizacion(
        IQueryable<DetalleDigitalizacion> query,
        List<string>? asesor)
    {
        var idsValidos = ParsearIdsShort(asesor);
        if (idsValidos.Count == 0)
            return query;
        return query.Where(dd => dd.IdVendedor != null && idsValidos.Contains(dd.IdVendedor.Value));
    }

    /// <summary>
    /// Filtra por estado (columna ESTADO); si es null, vacío o "todos" no aplica filtro.
    /// </summary>
    private static IQueryable<DetalleDigitalizacion> AplicarFiltroEstadoDigitalizacion(
        IQueryable<DetalleDigitalizacion> query,
        string? estado)
    {
        if (string.IsNullOrWhiteSpace(estado))
            return query;
        if (estado.Trim().Equals(Todos, StringComparison.OrdinalIgnoreCase))
            return query;
        return query.Where(dd => dd.Estado != null && dd.Estado == estado);
    }

    /// <summary>
    /// Filtra por identificación del titular; si es null o vacío no aplica filtro (búsqueda exacta).
    /// </summary>
    private static IQueryable<DetalleDigitalizacion> AplicarFiltroIdentificacionTitularDigitalizacion(
        IQueryable<DetalleDigitalizacion> query,
        string? identificacionTitular)
    {
        if (string.IsNullOrWhiteSpace(identificacionTitular))
            return query;
        return query.Where(dd => dd.IdentificacionTitular != null && dd.IdentificacionTitular == identificacionTitular);
    }

    /// <summary>
    /// Parsea una lista de strings a enteros; omite valores vacíos o no numéricos.
    /// </summary>
    private static List<int> ParsearIdsInt(List<string>? valores)
    {
        return ParsearIds<int>(valores, int.TryParse);
    }

    /// <summary>
    /// Parsea una lista de strings a short; omite valores vacíos o no numéricos.
    /// </summary>
    private static List<short> ParsearIdsShort(List<string>? valores)
    {
        return ParsearIds<short>(valores, short.TryParse);
    }

    /// <summary>
    /// Método genérico para parsear una lista de strings a un tipo numérico usando un TryParse específico
    /// </summary>
    private static List<T> ParsearIds<T>(List<string>? valores, TryParseDelegate<T> tryParse) where T : struct
    {
        if (valores == null || valores.Count == 0)
            return new List<T>();

        return valores
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Select(v => tryParse(v, out var result) ? result : (T?)null)
            .Where(v => v.HasValue)
            .Select(v => v!.Value)
            .ToList();
    }

    /// <summary>
    /// Delegate para métodos TryParse
    /// </summary>
    private delegate bool TryParseDelegate<T>(string value, out T result) where T : struct;

    /// <summary>
    /// Construye los filtros dinámicos combinando los campos explícitos de zonificación con los filtros dinámicos existentes.
    /// Los campos explícitos tienen prioridad sobre los filtros dinámicos si ambos están presentes.
    /// </summary>

    /// <summary>
    /// Aplica filtros dinámicos de zonificación sobre ID_JSON.
    /// Usa patrón LIKE (preferirLike: true) para compatibilidad con Microsoft Fabric, donde JSON_VALUE
    /// puede generar SQL distinto al TRY_CAST(JSON_VALUE(...) AS INT) IN (...) que funciona en consultas directas.
    /// </summary>
    private static IQueryable<DetalleDigitalizacion> AplicarFiltrosDinamicosDigitalizacion(
        IQueryable<DetalleDigitalizacion> query,
        Dictionary<string, JsonElement>? filtrosDinamicos)
    {
        return FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, filtrosDinamicos, dd => dd.IdJson, null, preferirLike: true);
    }

    /// <summary>
    /// Filas de digitalización sin <c>IdClientePlanProducto</c> para exportación, orden por fecha de cobertura/venta.
    /// </summary>
    private async Task<List<DetalleDigitalizacion>> ConsultarDigitalizacionSinIdClientePlanProductoParaExportarAsync(
        FiltrosDigitalizacionConfig filtros,
        CancellationToken cancellationToken)
    {
        await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var query = AplicarFiltrosDigitalizacion(context, filtros);
        return await query
            .Where(dd => dd.IdClientePlanProducto == null)
            .OrderByDescending(dd => dd.FechaVenta)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Materializa la exportación en páginas de <see cref="TamanoPaginaExportacionDigitalizacion"/>,
    /// con hasta <see cref="GradoParalelismoMaximoExportacionDigitalizacion"/> consultas concurrentes y un contexto EF por lote.
    /// </summary>
    private async Task<List<DetalleDigitalizacion>> ExportarDigitalizacionPorLotesEnParaleloAsync(
        FiltrosDigitalizacionConfig filtros,
        List<int> idsOrdenadosUnicos,
        CancellationToken cancellationToken)
    {
        var numeroPaginas = (idsOrdenadosUnicos.Count + TamanoPaginaExportacionDigitalizacion - 1) / TamanoPaginaExportacionDigitalizacion;
        var resultadosPorPagina = new List<DetalleDigitalizacion>[numeroPaginas];
        var opcionesParalelas = new ParallelOptions
        {
            MaxDegreeOfParallelism = GradoParalelismoMaximoExportacionDigitalizacion,
            CancellationToken = cancellationToken
        };

        await Parallel.ForEachAsync(
            Enumerable.Range(0, numeroPaginas),
            opcionesParalelas,
            async (indicePagina, ct) =>
            {
                var inicio = indicePagina * TamanoPaginaExportacionDigitalizacion;
                var cantidad = Math.Min(TamanoPaginaExportacionDigitalizacion, idsOrdenadosUnicos.Count - inicio);
                var lote = idsOrdenadosUnicos.GetRange(inicio, cantidad);

                await using var contextPagina = await _dbContextFactory.CreateDbContextAsync(ct);
                var queryBase = AplicarFiltrosDigitalizacion(contextPagina, filtros);
                var queryPorIds = queryBase
                    .Where(dd => dd.IdClientePlanProducto != null && lote.Contains(dd.IdClientePlanProducto.Value))
                    .OrderByDescending(dd => dd.FechaVenta);
                resultadosPorPagina[indicePagina] = await queryPorIds.ToListAsync(ct);
            });

        return resultadosPorPagina.SelectMany(static p => p).ToList();
    }
}
