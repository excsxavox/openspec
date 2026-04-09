using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Infraestructura.DbContext;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Venta
/// </summary>
public class VentaRepositorio : IVentaRepositorio
{
    private const string ClaveLogMensaje = "Mensaje";
    private const string LogKeyIdCompania = "IdCompania";
    private const string ClaveLogAccionUnionCub = "Accion";
    private const string ValorLogAccionUnionCub = "UnionVentasTempHisCubPrimerCuota";
    private const string ClaveLogFechaVentaDesdeInclusive = "FechaVentaDesdeInclusive";
    private const string ClaveLogFechaVentaHastaExclusive = "FechaVentaHastaExclusive";
    private const string ClaveLogIdsLugarFiltro = "IdsLugarFiltroCount";
    private const string ClaveLogTotalFilasJoin = "TotalFilasJoin";
    private const string ClaveLogMuestraFilas = "MuestraPrimerasFilas";
    private const string ClaveLogMuestraNota = "MuestraNota";
    private const int CantidadMaximaFilasMuestraLogUnionCub = 25;

    /// <summary>
    /// Tamaño máximo de IDs por consulta con <c>IN</c> / <c>Contains</c> para no superar el límite de 2100 parámetros de SQL Server
    /// junto al resto de predicados de la misma sentencia.
    /// </summary>
    private const int TamanoLoteContainsSqlServer = 500;

    /// <summary>Venta del mes con <c>IdContratoAffinity</c> y primera cuota pagada en CUB en ese mismo mes calendario.</summary>
    private readonly record struct VentaMesCubPrimeraCuotaFila(
        Guid IdVentas,
        Guid IdLugar,
        Guid IdVendedor,
        int IdPlan,
        Guid? IdVentasPadre);

    private static int CalcularConteoVendedoresDistintosCubDesdeFilas(IEnumerable<VentaMesCubPrimeraCuotaFila> filas) =>
        filas
            .GroupBy(f => f.IdVentas)
            .Select(g => g.First().IdVendedor)
            .Where(id => id != Guid.Empty)
            .Distinct()
            .Count();

    private static Dictionary<Guid, int> CalcularConteoVendedoresDistintosCubPorLugarDesdeFilas(
        IEnumerable<VentaMesCubPrimeraCuotaFila> filas,
        IReadOnlyCollection<Guid> idsLugar)
    {
        var idsSet = idsLugar as HashSet<Guid> ?? idsLugar.ToHashSet();
        var resultado = idsSet.ToDictionary(id => id, _ => 0);
        foreach (var porLugar in filas.GroupBy(f => f.IdLugar))
        {
            if (!idsSet.Contains(porLugar.Key))
            {
                continue;
            }

            resultado[porLugar.Key] = CalcularConteoVendedoresDistintosCubDesdeFilas(porLugar);
        }

        return resultado;
    }

    private static Dictionary<Guid, int> CompletarConteosPorLugares(
        IReadOnlyCollection<Guid> idsLugar,
        Dictionary<Guid, int> conteosParciales)
    {
        var ids = idsLugar as HashSet<Guid> ?? idsLugar.ToHashSet();
        return ids.ToDictionary(id => id, id => conteosParciales.TryGetValue(id, out var v) ? v : 0);
    }

    private readonly VentasDbContext _context;
    private readonly ILoggerPort _loggerEventGrid;
    /// <summary>Opcional: logging a consola/host (ILogger). <see cref="ILoggerPort"/> va a Event Grid/cola, no a la terminal.</summary>
    private readonly ILogger<VentaRepositorio>? _logger;

    public VentaRepositorio(
        VentasDbContext context,
        ILoggerPort loggerEventGrid,
        ILogger<VentaRepositorio>? logger = null)
    {
        _context = context;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _logger = logger;
    }

    public async Task<VentaEstadoActual?> ObtenerEstadoActualAsync(
        Guid ventaId,
        CancellationToken cancellationToken)
    {
        try
        {
            if (_context == null)
            {
                return null;
            }

            var venta = await _context.Ventas
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.IdVentas == ventaId, cancellationToken);

            if (venta == null)
            {
                return null;
            }

            return new VentaEstadoActual
            {
                VentaId = venta.IdVentas,
                EstadoActual = venta.IdCatEstado, // IdCatEstado es string
                FechaCambio = venta.FechaModificacion, // Usar FechaModificacion directamente ya que siempre tiene valor
                EstadoAnterior = null
            };
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar estado de venta",
                ex,
                new Dictionary<string, string>
                {
                    { "VentaId", ventaId.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException("Error al consultar estado de venta", ex);
        }
    }

    public async Task<bool> ActualizarEstadoAsync(
        Guid ventaId,
        string nuevoEstado,
        int usuarioId,
        string? observacion,
        long? idContratoAffinity = null,
        string? idCatTipoVenta = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (_context == null)
            {
                return false;
            }

            var venta = await _context.Ventas
                .FirstOrDefaultAsync(v => v.IdVentas == ventaId, cancellationToken);

            if (venta == null)
            {
                return false;
            }

            // Asignar directamente el string a IdCatEstado
            if (!string.IsNullOrWhiteSpace(nuevoEstado))
            {
                venta.IdCatEstado = nuevoEstado;
            }

            // Al marcar como COMPLETADO, registrar FechaVenta con la fecha/hora actual si aún no tiene valor
            if (string.Equals(nuevoEstado, "COMPLETADO", StringComparison.OrdinalIgnoreCase) && !venta.FechaVenta.HasValue)
            {
                venta.FechaVenta = DateTime.UtcNow;
            }

            // Actualizar IdContratoAffinity si se proporciona
            if (idContratoAffinity.HasValue)
            {
                venta.IdContratoAffinity = idContratoAffinity.Value;
            }

            // Registrar IdCatTipoVenta (GUID del catálogo CLASIFICACION_TIPO_VENTA) si se proporciona
            if (!string.IsNullOrWhiteSpace(idCatTipoVenta))
            {
                venta.IdCatTipoVenta = idCatTipoVenta.Trim();
            }

            // Si está vacío, mantener el estado actual
            venta.MarcarModificacion(usuarioId.ToString());

            await _context.SaveChangesAsync(cancellationToken);

            return true;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al actualizar estado de venta",
                ex,
                new Dictionary<string, string>
                {
                    { "VentaId", ventaId.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException("Error al actualizar estado de venta", ex);
        }
    }

    public async Task<(List<Venta> Datos, int TotalRegistros)> ConsultarAsync(
        ConsultarVentasFiltros filtros,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = _context.Ventas.AsNoTracking();

            if (filtros.SoloVentasActivas)
            {
                query = query.Where(v => v.Activo);
            }

            // Aplicar filtros
            query = AplicarFiltros(query, filtros);

            if (filtros.SoloVentasConDocumentoConNumeroCertificado == true)
            {
                query = query.Where(v => _context.Documentos
                    .Any(d => d.IdVentas == v.IdVentas && d.NumeroCertificado != null && d.NumeroCertificado != ""));
            }

            if (filtros.SoloVentasPendientesDigitalizacion == true)
            {
                query = query.Where(v => _context.Documentos.Any(d => d.IdVentas == v.IdVentas && d.NumeroCertificado != null && d.NumeroCertificado != "")
                    && !_context.Documentos.Any(d => d.IdVentas == v.IdVentas && d.CodigoDigitalizacion != null && d.CodigoDigitalizacion != ""));
            }

            if (filtros.SoloVentasDigitalizadas == true)
            {
                query = query.Where(v => _context.Documentos
                    .Any(d => d.IdVentas == v.IdVentas && d.CodigoDigitalizacion != null && d.CodigoDigitalizacion != ""));
            }

            // Logging de filtros aplicados (sin COUNT costoso)
            _loggerEventGrid.Info("ConsultarAsync - Filtros aplicados", new Dictionary<string, string>
            {
                { LogKeyIdCompania, filtros.IdCompania?.ToString() ?? "null" },
                { "IdCatEstado", filtros.IdCatEstado ?? "null" },
                { "Pagina", pagina.ToString() },
                { "TamanoPagina", tamanoPagina.ToString() },
                { "IdsClientesCount", filtros.IdsClientes?.Count().ToString() ?? "0" }
            });

            // Contar total (optimizado)
            var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);
            
            _loggerEventGrid.Info("ConsultarAsync - Después de filtros", new Dictionary<string, string>
            {
                { "TotalRegistros", totalRegistros.ToString() }
            });

            // Aplicar ordenamiento y paginación
            var resultados = await query
                .OrderByDescending(v => v.FechaCreacion)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            _loggerEventGrid.Info("ConsultarAsync - Resultados finales", new Dictionary<string, string>
            {
                { "TotalRegistros", totalRegistros.ToString() },
                { "TotalResultados", resultados.Count.ToString() }
            });

            return (resultados, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar ventas",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException("Error al consultar ventas", ex);
        }
    }

    public async Task<List<Venta>> ConsultarTodosAsync(
        ConsultarVentasFiltros filtros,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = _context.Ventas.AsNoTracking();

            if (filtros.SoloVentasActivas)
            {
                query = query.Where(v => v.Activo);
            }

            // Aplicar filtros antes de cualquier operación costosa
            query = AplicarFiltros(query, filtros);

            if (filtros.SoloVentasConDocumentoConNumeroCertificado == true)
            {
                query = query.Where(v => _context.Documentos
                    .Any(d => d.IdVentas == v.IdVentas && d.NumeroCertificado != null && d.NumeroCertificado != ""));
            }

            if (filtros.SoloVentasPendientesDigitalizacion == true)
            {
                query = query.Where(v => _context.Documentos.Any(d => d.IdVentas == v.IdVentas && d.NumeroCertificado != null && d.NumeroCertificado != "")
                    && !_context.Documentos.Any(d => d.IdVentas == v.IdVentas && d.CodigoDigitalizacion != null && d.CodigoDigitalizacion != ""));
            }

            if (filtros.SoloVentasDigitalizadas == true)
            {
                query = query.Where(v => _context.Documentos
                    .Any(d => d.IdVentas == v.IdVentas && d.CodigoDigitalizacion != null && d.CodigoDigitalizacion != ""));
            }

            // Logging de filtros aplicados (sin COUNT costoso)
            _loggerEventGrid.Info("ConsultarTodosAsync - Filtros aplicados", new Dictionary<string, string>
            {
                { LogKeyIdCompania, filtros.IdCompania?.ToString() ?? "null" },
                { "IdCatEstado", filtros.IdCatEstado ?? "null" },
                { "IdsClientesCount", filtros.IdsClientes?.Count().ToString() ?? "0" }
            });

            // Aplicar ordenamiento y retornar entidades completas.
            // Materializar sin Select para que EF Core cargue todas las propiedades, incluidas
            // FechaCreacion (auditoría) y FechaVenta, requeridas para exportación Excel (pendientes y realizadas).
            var resultados = await query
                .OrderByDescending(v => v.FechaCreacion)
                .ToListAsync(cancellationToken);

            return resultados;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar todas las ventas",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException("Error al consultar todas las ventas", ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<VentaConDocumentoPrincipal>> ConsultarVentasConDocumentoPrincipalAsync(
        ConsultarVentasFiltros filtros,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = _context.Ventas.AsNoTracking();

            if (filtros.SoloVentasActivas)
            {
                query = query.Where(v => v.Activo);
            }

            query = AplicarFiltros(query, filtros);

            if (filtros.SoloVentasConDocumentoConNumeroCertificado == true)
            {
                query = query.Where(v => _context.Documentos
                    .Any(d => d.IdVentas == v.IdVentas && d.NumeroCertificado != null && d.NumeroCertificado != ""));
            }

            // Incluir documentos activos que tengan CodigoDigitalizacion o NumeroCertificado (para mostrar certificado en ficha cliente).
            // Documento principal: preferir el que tenga NumeroCertificado; si ninguno, el más reciente por FechaCreacion.
            var ventas = await query
                .Include(v => v.Documentos.Where(d => d.Activo
                    && ((d.CodigoDigitalizacion != null && d.CodigoDigitalizacion != "")
                        || (d.NumeroCertificado != null && d.NumeroCertificado != ""))))
                .OrderByDescending(v => v.FechaCreacion)
                .ToListAsync(cancellationToken);

            return ventas
                .Select(v =>
                {
                    var docsOrdenados = v.Documentos.OrderByDescending(d => d.FechaCreacion).ToList();
                    var docConCertificado = docsOrdenados.FirstOrDefault(d => !string.IsNullOrWhiteSpace(d.NumeroCertificado));
                    var documentoPrincipal = docConCertificado ?? docsOrdenados.FirstOrDefault();
                    return new VentaConDocumentoPrincipal(v, documentoPrincipal);
                })
                .ToList();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar ventas con documento principal",
                ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            throw new ErrorOperacionException("Error al consultar ventas con documento principal", ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<Guid>> ObtenerIdsClientesUnicosVentasCompletadasAsync(
        Guid idSponsor,
        IEnumerable<string> idsCatEstadoCompletado,
        CancellationToken cancellationToken = default)
    {
        if (idsCatEstadoCompletado == null)
        {
            return new List<Guid>();
        }

        var estadosLista = idsCatEstadoCompletado
            .Where(e => !string.IsNullOrWhiteSpace(e))
            .Select(e => e!.Trim())
            .Distinct()
            .ToList();
        if (estadosLista.Count == 0)
        {
            return new List<Guid>();
        }

        try
        {
            var queryBase = _context.Ventas
                .AsNoTracking()
                .Where(v => v.Activo && v.IdCompania == idSponsor && v.IdCatEstado != null && estadosLista.Contains(v.IdCatEstado));

            // Solo proyectar IDs en BD (sin materializar entidades completas)
            var idsContratantes = await queryBase
                .Where(v => v.IdClienteTipoContratante != Guid.Empty)
                .Select(v => v.IdClienteTipoContratante)
                .Distinct()
                .ToListAsync(cancellationToken);

            var idsTitulares = await queryBase
                .Where(v => v.IdClienteTipoTitular != Guid.Empty)
                .Select(v => v.IdClienteTipoTitular)
                .Distinct()
                .ToListAsync(cancellationToken);

            return idsContratantes.Union(idsTitulares).ToList();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener IDs de clientes únicos en ventas completadas",
                ex,
                new Dictionary<string, string>
                {
                    { LogKeyIdCompania, idSponsor.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException("Error al obtener IDs de clientes en ventas completadas", ex);
        }
    }

    /// <inheritdoc />
    public async Task<(List<Guid> Ids, int TotalRegistros)> ObtenerIdsClientesUnicosVentasCompletadasPaginadoAsync(
        Guid idSponsor,
        IEnumerable<string> idsCatEstadoCompletado,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        if (idsCatEstadoCompletado == null)
        {
            return (new List<Guid>(), 0);
        }

        var estadosLista = idsCatEstadoCompletado
            .Where(e => !string.IsNullOrWhiteSpace(e))
            .Select(e => e!.Trim())
            .Distinct()
            .ToList();
        if (estadosLista.Count == 0 || pagina < 1 || tamanoPagina < 1)
        {
            return (new List<Guid>(), 0);
        }

        try
        {
            var queryBase = _context.Ventas
                .AsNoTracking()
                .Where(v => v.Activo && v.IdCompania == idSponsor && v.IdCatEstado != null && estadosLista.Contains(v.IdCatEstado));

            var qContratantes = queryBase
                .Where(v => v.IdClienteTipoContratante != Guid.Empty)
                .Select(v => v.IdClienteTipoContratante);
            var qTitulares = queryBase
                .Where(v => v.IdClienteTipoTitular != Guid.Empty)
                .Select(v => v.IdClienteTipoTitular);
            var union = qContratantes.Union(qTitulares);

            var totalRegistros = await union.CountAsync(cancellationToken);
            if (totalRegistros == 0)
            {
                return (new List<Guid>(), 0);
            }

            var ids = await union
                .OrderBy(id => id)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            return (ids, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener IDs de clientes únicos paginados en ventas completadas",
                ex,
                new Dictionary<string, string>
                {
                    { LogKeyIdCompania, idSponsor.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException("Error al obtener IDs de clientes paginados en ventas completadas", ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<VentaRolMinimo>> ObtenerVentasRolMinimoParaClientesAsync(
        IEnumerable<Guid> idsClientes,
        Guid? idCompania,
        IEnumerable<string> idsCatEstadoCompletado,
        CancellationToken cancellationToken = default)
    {
        var idsList = idsClientes?.ToList() ?? new List<Guid>();
        if (idsList.Count == 0)
        {
            return new List<VentaRolMinimo>();
        }

        if (idsCatEstadoCompletado == null)
        {
            return new List<VentaRolMinimo>();
        }

        var estadosLista = idsCatEstadoCompletado
            .Where(e => !string.IsNullOrWhiteSpace(e))
            .Select(e => e!.Trim())
            .Distinct()
            .ToList();
        if (estadosLista.Count == 0)
        {
            return new List<VentaRolMinimo>();
        }

        try
        {
            var queryBase = _context.Ventas
                .AsNoTracking()
                .Where(v => v.Activo && v.IdCatEstado != null && estadosLista.Contains(v.IdCatEstado));

            if (idCompania.HasValue)
            {
                queryBase = queryBase.Where(v => v.IdCompania == idCompania.Value);
            }

            // La venta define el rol: IdClienteTipoContratante e IdClienteTipoTitular relacionan IdCliente con su rol en esa venta (pueden ser la misma persona o dos distintas).
            queryBase = queryBase.Where(v =>
                (v.IdClienteTipoContratante != Guid.Empty && idsList.Contains(v.IdClienteTipoContratante)) ||
                (v.IdClienteTipoTitular != Guid.Empty && idsList.Contains(v.IdClienteTipoTitular)));

            var contratantes = await queryBase
                .Where(v => v.IdClienteTipoContratante != Guid.Empty && idsList.Contains(v.IdClienteTipoContratante))
                .Select(v => new VentaRolMinimo(v.IdClienteTipoContratante, v.IdCompania, false, true))
                .ToListAsync(cancellationToken);

            var titulares = await queryBase
                .Where(v => v.IdClienteTipoTitular != Guid.Empty && idsList.Contains(v.IdClienteTipoTitular))
                .Select(v => new VentaRolMinimo(v.IdClienteTipoTitular, v.IdCompania, true, false))
                .ToListAsync(cancellationToken);

            var resultado = new List<VentaRolMinimo>(contratantes.Count + titulares.Count);
            resultado.AddRange(contratantes);
            resultado.AddRange(titulares);
            return resultado;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener ventas rol mínimo para clientes",
                ex,
                new Dictionary<string, string>
                {
                    { LogKeyIdCompania, idCompania?.ToString() ?? "null" },
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException("Error al obtener ventas rol mínimo para clientes", ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<Guid>> ObtenerIdsClientesVinculadosTitularContratanteEnVentasAsync(
        IReadOnlyList<Guid> idsClientesSemilla,
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        if (idsClientesSemilla == null || idsClientesSemilla.Count == 0)
        {
            return new List<Guid>();
        }

        try
        {
            var listaSemilla = idsClientesSemilla.Distinct().ToList();

            var query = _context.Ventas
                .AsNoTracking()
                .Where(v => v.Activo && v.IdCompania == idCompania &&
                    (listaSemilla.Contains(v.IdClienteTipoTitular) || listaSemilla.Contains(v.IdClienteTipoContratante)));

            var pares = await query
                .Select(v => new { v.IdClienteTipoTitular, v.IdClienteTipoContratante })
                .ToListAsync(cancellationToken);

            var resultado = new HashSet<Guid>(listaSemilla);
            foreach (var p in pares)
            {
                if (p.IdClienteTipoTitular != Guid.Empty)
                {
                    resultado.Add(p.IdClienteTipoTitular);
                }

                if (p.IdClienteTipoContratante != Guid.Empty)
                {
                    resultado.Add(p.IdClienteTipoContratante);
                }
            }

            return resultado.ToList();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener IDs de clientes vinculados titular/contratante en ventas",
                ex,
                new Dictionary<string, string>
                {
                    { LogKeyIdCompania, idCompania.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException("Error al obtener IDs de clientes vinculados en ventas para métodos de pago", ex);
        }
    }

    /// <summary>
    /// Aplica los filtros de búsqueda a la consulta de ventas
    /// </summary>
    private static IQueryable<Venta> AplicarFiltros(
        IQueryable<Venta> query,
        ConsultarVentasFiltros filtros)
    {
        // Este método ya no se usa directamente, se aplican los filtros paso a paso en ConsultarAsync
        query = AplicarFiltrosIds(query, filtros);
        query = AplicarFiltrosCatalogos(query, filtros);
        query = AplicarFiltrosMontos(query, filtros);
        query = AplicarFiltrosFechas(query, filtros);
        return query;
    }

    private static IQueryable<Venta> AplicarFiltrosIds(
        IQueryable<Venta> query,
        ConsultarVentasFiltros filtros)
    {
        query = AplicarFiltroIdCompania(query, filtros);
        query = AplicarFiltroIdVentas(query, filtros);
        query = AplicarFiltroIdCliente(query, filtros);
        query = AplicarFiltroIdsClientes(query, filtros);
        query = AplicarFiltroIdInterviniente(query, filtros);
        query = AplicarFiltroIdVendedor(query, filtros);
        query = AplicarFiltroIdGrupoProducto(query, filtros);
        query = AplicarFiltroIdProducto(query, filtros);
        query = AplicarFiltroIdPlan(query, filtros);
        query = AplicarFiltroIdJerarquiaZona(query, filtros);
        query = AplicarFiltroIdsJerarquiaZona(query, filtros);
        query = AplicarFiltroIdLugar(query, filtros);
        query = AplicarFiltroIdsLugares(query, filtros);
        return query;
    }

    /// <summary>
    /// Aplica filtro por IdCompania (IdTenant del token) para aislar ventas por compañía.
    /// </summary>
    private static IQueryable<Venta> AplicarFiltroIdCompania(IQueryable<Venta> query, ConsultarVentasFiltros filtros)
    {
        if (filtros.IdsCompania != null)
        {
            var ids = filtros.IdsCompania.Where(id => id != Guid.Empty).Distinct().ToList();
            if (ids.Count == 0)
            {
                return query.Where(_ => false);
            }

            return query.Where(v => ids.Contains(v.IdCompania));
        }

        if (!filtros.IdCompania.HasValue)
        {
            return query;
        }

        return query.Where(v => v.IdCompania == filtros.IdCompania!.Value);
    }

    private static IQueryable<Venta> AplicarFiltroIdVentas(IQueryable<Venta> query, ConsultarVentasFiltros filtros)
    {
        if (!filtros.IdVentas.HasValue) return query;
        return query.Where(v => v.IdVentas == filtros.IdVentas!.Value);
    }

    private static IQueryable<Venta> AplicarFiltroIdCliente(IQueryable<Venta> query, ConsultarVentasFiltros filtros)
    {
        if (!filtros.IdCliente.HasValue) return query;
        var idCliente = filtros.IdCliente.Value;
        return query.Where(v => v.IdClienteTipoContratante == idCliente || v.IdClienteTipoTitular == idCliente);
    }

    /// <summary>
    /// Aplica filtro por múltiples clientes (contratante O titular en la lista).
    /// </summary>
    private static IQueryable<Venta> AplicarFiltroIdsClientes(IQueryable<Venta> query, ConsultarVentasFiltros filtros)
    {
        if (filtros.IdsClientes == null || !filtros.IdsClientes.Any()) return query;
        var idsClientesList = filtros.IdsClientes.ToList();
        return query.Where(v =>
            idsClientesList.Contains(v.IdClienteTipoContratante) ||
            idsClientesList.Contains(v.IdClienteTipoTitular));
    }

    private static IQueryable<Venta> AplicarFiltroIdInterviniente(IQueryable<Venta> query, ConsultarVentasFiltros filtros)
    {
        if (!filtros.IdInterviniente.HasValue) return query;
        return query.Where(v => v.IdIntervinienteTipoFacturacion == filtros.IdInterviniente!.Value);
    }

    private static IQueryable<Venta> AplicarFiltroIdVendedor(IQueryable<Venta> query, ConsultarVentasFiltros filtros)
    {
        if (filtros.IdsVendedores != null && filtros.IdsVendedores.Any())
        {
            var ids = filtros.IdsVendedores.ToList();
            return query.Where(v => ids.Contains(v.IdVendedor));
        }
        if (!filtros.IdVendedor.HasValue) return query;
        return query.Where(v => v.IdVendedor == filtros.IdVendedor!.Value);
    }

    private static IQueryable<Venta> AplicarFiltroIdGrupoProducto(IQueryable<Venta> query, ConsultarVentasFiltros filtros)
    {
        if (filtros.IdsGrupoProducto != null && filtros.IdsGrupoProducto.Any())
        {
            var lista = filtros.IdsGrupoProducto.Where(x => x > 0).Distinct().ToList();
            if (lista.Count > 0)
                return query.Where(v => lista.Contains(v.IdGrupoProducto));
        }
        if (filtros.IdGrupoProducto.HasValue && filtros.IdGrupoProducto.Value > 0)
            return query.Where(v => v.IdGrupoProducto == filtros.IdGrupoProducto!.Value);
        return query;
    }

    private static IQueryable<Venta> AplicarFiltroIdProducto(IQueryable<Venta> query, ConsultarVentasFiltros filtros)
    {
        if (filtros.IdsProducto != null && filtros.IdsProducto.Any())
        {
            var lista = filtros.IdsProducto.Where(x => x > 0).Distinct().ToList();
            if (lista.Count > 0)
                return query.Where(v => lista.Contains(v.IdProducto));
        }
        if (filtros.IdProducto.HasValue && filtros.IdProducto.Value > 0)
            return query.Where(v => v.IdProducto == filtros.IdProducto!.Value);
        return query;
    }

    private static IQueryable<Venta> AplicarFiltroIdPlan(IQueryable<Venta> query, ConsultarVentasFiltros filtros)
    {
        if (filtros.IdsPlan != null && filtros.IdsPlan.Any())
        {
            var lista = filtros.IdsPlan.Where(x => x > 0).Distinct().ToList();
            if (lista.Count > 0)
                return query.Where(v => lista.Contains(v.IdPlan));
        }
        if (filtros.IdPlan.HasValue && filtros.IdPlan.Value > 0)
            return query.Where(v => v.IdPlan == filtros.IdPlan!.Value);
        return query;
    }

    private static IQueryable<Venta> AplicarFiltroIdJerarquiaZona(IQueryable<Venta> query, ConsultarVentasFiltros filtros)
    {
        if (!filtros.IdJerarquiaZona.HasValue || filtros.IdJerarquiaZona.Value == Guid.Empty) return query;
        return query.Where(v => v.IdJerarquiaZona == filtros.IdJerarquiaZona!.Value);
    }

    /// <summary>
    /// Aplica filtro por múltiples zonas (jerarquía: zona del usuario + zonas hijas).
    /// Si se pasa una lista vacía (ej. solo zonas hijas sin hijos), no se devuelve ninguna venta.
    /// </summary>
    private static IQueryable<Venta> AplicarFiltroIdsJerarquiaZona(IQueryable<Venta> query, ConsultarVentasFiltros filtros)
    {
        if (filtros.IdsJerarquiaZona == null) return query;
        var ids = filtros.IdsJerarquiaZona.Where(id => id != Guid.Empty).ToList();
        if (ids.Count == 0) return query.Where(_ => false);
        return query.Where(v => ids.Contains(v.IdJerarquiaZona));
    }

    private static IQueryable<Venta> AplicarFiltroIdLugar(IQueryable<Venta> query, ConsultarVentasFiltros filtros)
    {
        if (filtros.IdsLugares != null && filtros.IdsLugares.Any())
            return query;
        if (!filtros.IdLugar.HasValue || filtros.IdLugar.Value == Guid.Empty) return query;
        return query.Where(v => v.IdLugar == filtros.IdLugar!.Value);
    }

    /// <summary>
    /// Aplica filtro por múltiples lugares (ej. lugar + sucursales hijas).
    /// Si IdsLugares está vacío pero no es null (ej. "solo lugares hijos" sin hijos), no devuelve ninguna venta.
    /// </summary>
    private static IQueryable<Venta> AplicarFiltroIdsLugares(IQueryable<Venta> query, ConsultarVentasFiltros filtros)
    {
        if (filtros.IdsLugares == null) return query;
        var ids = filtros.IdsLugares.Where(id => id != Guid.Empty).ToList();
        if (ids.Count == 0)
            return query.Where(_ => false);
        return query.Where(v => ids.Contains(v.IdLugar));
    }

    private static IQueryable<Venta> AplicarFiltrosCatalogos(
        IQueryable<Venta> query,
        ConsultarVentasFiltros filtros)
    {
        if (!string.IsNullOrWhiteSpace(filtros.IdCatEtapa))
        {
            query = query.Where(v => v.IdCatEtapa == filtros.IdCatEtapa);
        }

        if (filtros.EstadosAffinity != null && filtros.EstadosAffinity.Any())
        {
            var estadosAffinityLista = filtros.EstadosAffinity
                .Where(e => !string.IsNullOrWhiteSpace(e))
                .Select(e => e!.Trim())
                .Distinct()
                .ToList();
            if (estadosAffinityLista.Count > 0)
            {
                query = query.Where(v => v.EstadoAffinity != null && estadosAffinityLista.Contains(v.EstadoAffinity));
            }
        }
        else if (filtros.IdsCatEstado != null && filtros.IdsCatEstado.Any())
        {
            var estadosLista = filtros.IdsCatEstado
                .Where(e => !string.IsNullOrWhiteSpace(e))
                .Select(e => e!.Trim())
                .Distinct()
                .ToList();
            if (estadosLista.Count > 0)
            {
                query = query.Where(v => v.IdCatEstado != null && estadosLista.Contains(v.IdCatEstado));
            }
        }
        else if (!string.IsNullOrWhiteSpace(filtros.IdCatEstado))
        {
            var estadoBuscado = filtros.IdCatEstado.Trim().ToUpper();
#pragma warning disable CA1862
            query = query.Where(v => v.IdCatEstado != null &&
                v.IdCatEstado.ToUpper() == estadoBuscado);
#pragma warning restore CA1862
        }

        if (!string.IsNullOrWhiteSpace(filtros.IdCatTipoVenta))
        {
            query = query.Where(v => v.IdCatTipoVenta == filtros.IdCatTipoVenta);
        }

        return query;
    }

    private static IQueryable<Venta> AplicarFiltrosMontos(
        IQueryable<Venta> query,
        ConsultarVentasFiltros filtros)
    {
        if (filtros.MontoMinimo.HasValue)
            query = query.Where(v => v.Monto >= filtros.MontoMinimo.Value);

        if (filtros.MontoMaximo.HasValue)
            query = query.Where(v => v.Monto <= filtros.MontoMaximo.Value);

        return query;
    }

    private static IQueryable<Venta> AplicarFiltrosFechas(
        IQueryable<Venta> query,
        ConsultarVentasFiltros filtros)
    {
        // Filtros por FechaCreacion
        if (filtros.FechaCreacionDesde.HasValue)
            query = query.Where(v => v.FechaCreacion >= filtros.FechaCreacionDesde.Value);

        if (filtros.FechaCreacionHasta.HasValue)
            query = query.Where(v => v.FechaCreacion <= filtros.FechaCreacionHasta.Value);

        // Filtros por FechaVenta (campo usado para el filtrado de fechas desde/hasta)
        // Si FechaVenta es null, usar FechaCreacion como alternativa
        if (filtros.FechaVentaDesde.HasValue)
        {
            // Incluir desde el inicio del día: desde las 00:00:00 del día especificado
            var fechaDesdeInclusive = filtros.FechaVentaDesde.Value.Date;
            query = query.Where(v => 
                (v.FechaVenta.HasValue && v.FechaVenta.Value >= fechaDesdeInclusive) ||
                (!v.FechaVenta.HasValue && v.FechaCreacion >= fechaDesdeInclusive));
        }

        if (filtros.FechaVentaHasta.HasValue)
        {
            // Incluir el día completo: hasta las 23:59:59.999 del día especificado
            var fechaHastaInclusive = filtros.FechaVentaHasta.Value.Date.AddDays(1).AddTicks(-1);
            query = query.Where(v => 
                (v.FechaVenta.HasValue && v.FechaVenta.Value <= fechaHastaInclusive) ||
                (!v.FechaVenta.HasValue && v.FechaCreacion <= fechaHastaInclusive));
        }

        return query;
    }

    public async Task<Venta?> ObtenerPorIdAsync(
        Guid idVentas,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.Ventas
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.IdVentas == idVentas && v.Activo, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener venta por ID",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException("Error al obtener venta por ID", ex);
        }
    }

    /// <inheritdoc />
    public async Task<Venta?> ObtenerPorIdContratoAffinityAsync(
        long idContratoAffinity,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.Ventas
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.IdContratoAffinity == idContratoAffinity && v.Activo, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener venta por IdContratoAffinity", ex);
            throw new ErrorOperacionException("Error al obtener venta por IdContratoAffinity", ex);
        }
    }

    public async Task<Venta?> ObtenerPorIdConTrackingAsync(
        Guid idVentas,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.Ventas
                .FirstOrDefaultAsync(v => v.IdVentas == idVentas && v.Activo, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener venta por ID con tracking",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException("Error al obtener venta por ID con tracking", ex);
        }
    }

    public async Task<Venta> CrearAsync(
        Venta venta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _context.Ventas.AddAsync(venta, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
            return venta;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al crear venta",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException("Error al crear venta", ex);
        }
    }

    public async Task<Venta> ActualizarAsync(
        Venta venta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var entry = _context.Entry(venta);
            
            if (entry.State == EntityState.Detached)
            {
                _context.Ventas.Attach(venta);
                entry.State = EntityState.Modified;
            }
            else if (entry.State == EntityState.Unchanged)
            {
                entry.State = EntityState.Modified;
            }
            
            await _context.SaveChangesAsync(cancellationToken);
            return venta;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al actualizar venta",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException("Error al actualizar venta", ex);
        }
    }

    public async Task<int> ContarVentasCompletadasAsync(
        Guid idVendedor,
        DateTime fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Estado "COMPLETADO" (con 'O') o similar para ventas finalizadas
            return await _context.Ventas
                .AsNoTracking()
                .Where(v => v.Activo &&
                            v.IdVendedor == idVendedor &&
                            v.FechaCreacion >= fechaDesde &&
                            v.FechaCreacion <= fechaHasta &&
                            (v.IdCatEstado == "COMPLETADO" || v.IdCatEstado == "APROBADO"))
                .CountAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al contar ventas completadas",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException("Error al contar ventas completadas", ex);
        }
    }

    /// <inheritdoc />
    public async Task<int> ContarVentasCompletadasConContratoAffinityPorLugaresYMesAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid> idsLugar,
        DateTime primerDiaMes,
        CancellationToken cancellationToken = default,
        Guid? excluirIdVendedor = null)
    {
        if (idsLugar == null || idsLugar.Count == 0)
        {
            return 0;
        }

        try
        {
            var inicioMes = primerDiaMes.Date;
            var inicioMesSiguiente = inicioMes.AddMonths(1);
            var estadosCompletado = VentaConsultaHelper.IdsCatEstadoCompletado;

            return await _context.Ventas
                .AsNoTracking()
                .Where(v =>
                    v.Activo
                    && v.IdCompania == idCompania
                    && idsLugar.Contains(v.IdLugar)
                    && v.IdContratoAffinity != null
                    && v.IdContratoAffinity > 0
                    && v.FechaVenta.HasValue
                    && v.FechaVenta >= inicioMes
                    && v.FechaVenta < inicioMesSiguiente
                    && estadosCompletado.Contains(v.IdCatEstado)
                    && (!excluirIdVendedor.HasValue
                        || excluirIdVendedor.Value == Guid.Empty
                        || v.IdVendedor != excluirIdVendedor.Value))
                .CountAsync(cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al contar ventas completadas con IdContratoAffinity por lugares y mes",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message },
                    { LogKeyIdCompania, idCompania.ToString() }
                });
            throw new ErrorOperacionException(
                "Error al contar ventas completadas con contrato Affinity por agencia y mes",
                ex);
        }
    }

    /// <inheritdoc />
    public async Task<int> ContarVentasCompletadasConContratoAffinityPorVendedorYMesAsync(
        Guid idCompania,
        Guid idVendedor,
        DateTime primerDiaMes,
        CancellationToken cancellationToken = default)
    {
        if (idVendedor == Guid.Empty)
        {
            return 0;
        }

        try
        {
            var inicioMes = primerDiaMes.Date;
            var inicioMesSiguiente = inicioMes.AddMonths(1);
            var estadosCompletado = VentaConsultaHelper.IdsCatEstadoCompletado;

            return await _context.Ventas
                .AsNoTracking()
                .Where(v =>
                    v.Activo
                    && v.IdCompania == idCompania
                    && v.IdVendedor == idVendedor
                    && v.IdContratoAffinity != null
                    && v.IdContratoAffinity > 0
                    && v.FechaVenta.HasValue
                    && v.FechaVenta >= inicioMes
                    && v.FechaVenta < inicioMesSiguiente
                    && estadosCompletado.Contains(v.IdCatEstado))
                .CountAsync(cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al contar ventas completadas con IdContratoAffinity por vendedor y mes",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message },
                    { LogKeyIdCompania, idCompania.ToString() }
                });
            throw new ErrorOperacionException(
                "Error al contar ventas completadas con contrato Affinity por vendedor y mes",
                ex);
        }
    }

    /// <inheritdoc />
    public async Task<Dictionary<Guid, int>> ContarVentasAffinityCompletadasPorCadaLugarEnMesAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid> idsLugar,
        DateTime primerDiaMes,
        CancellationToken cancellationToken = default)
    {
        if (idsLugar == null || idsLugar.Count == 0)
        {
            return new Dictionary<Guid, int>();
        }

        try
        {
            var inicioMes = primerDiaMes.Date;
            var inicioMesSiguiente = inicioMes.AddMonths(1);
            var estadosCompletado = VentaConsultaHelper.IdsCatEstadoCompletado;
            var idsSet = idsLugar as HashSet<Guid> ?? idsLugar.ToHashSet();

            var parcial = await _context.Ventas
                .AsNoTracking()
                .Where(v =>
                    v.Activo
                    && v.IdCompania == idCompania
                    && idsSet.Contains(v.IdLugar)
                    && v.IdContratoAffinity != null
                    && v.IdContratoAffinity > 0
                    && v.FechaVenta.HasValue
                    && v.FechaVenta >= inicioMes
                    && v.FechaVenta < inicioMesSiguiente
                    && estadosCompletado.Contains(v.IdCatEstado))
                .GroupBy(v => v.IdLugar)
                .Select(g => new { IdLugar = g.Key, Cnt = g.Count() })
                .ToDictionaryAsync(x => x.IdLugar, x => x.Cnt, cancellationToken)
                .ConfigureAwait(false);

            return CompletarConteosPorLugares(idsLugar, parcial);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al contar ventas Affinity por cada lugar y mes",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message },
                    { LogKeyIdCompania, idCompania.ToString() }
                });
            throw new ErrorOperacionException(
                "Error al contar ventas completadas con contrato Affinity por agencia y mes (por lugar)",
                ex);
        }
    }

    /// <inheritdoc />
    public async Task<int> ContarVendedoresDistintosPorVentasCompletadasConAffinityPorLugaresYMesAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid> idsLugar,
        DateTime primerDiaMes,
        CancellationToken cancellationToken = default)
    {
        if (idsLugar == null || idsLugar.Count == 0)
        {
            return 0;
        }

        try
        {
            var inicioMes = primerDiaMes.Date;
            var inicioMesSiguiente = inicioMes.AddMonths(1);
            var estadosCompletado = VentaConsultaHelper.IdsCatEstadoCompletado;
            var idsSet = idsLugar as HashSet<Guid> ?? idsLugar.ToHashSet();

            return await _context.Ventas
                .AsNoTracking()
                .Where(v =>
                    v.Activo
                    && v.IdCompania == idCompania
                    && idsSet.Contains(v.IdLugar)
                    && v.IdContratoAffinity != null
                    && v.IdContratoAffinity > 0
                    && v.FechaVenta.HasValue
                    && v.FechaVenta >= inicioMes
                    && v.FechaVenta < inicioMesSiguiente
                    && estadosCompletado.Contains(v.IdCatEstado)
                    && v.IdVendedor != Guid.Empty)
                .Select(v => v.IdVendedor)
                .Distinct()
                .CountAsync(cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al contar vendedores distintos por ventas completadas con contrato Affinity por lugares y mes",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message },
                    { LogKeyIdCompania, idCompania.ToString() }
                });
            throw new ErrorOperacionException(
                "Error al contar ejecutivos por ventas del mes (sin zonificación)",
                ex);
        }
    }

    /// <inheritdoc />
    public async Task<int> ContarVendedoresDistintosPorVentasCompletadasConAffinityYCubPrimeraCuotaPorLugaresYMesAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid> idsLugar,
        DateTime primerDiaMes,
        CancellationToken cancellationToken = default)
    {
        if (idsLugar == null || idsLugar.Count == 0)
        {
            return 0;
        }

        try
        {
            var filas = await ConsultarFilasVentasMesConPrimeraCuotaCubAsync(
                    idCompania,
                    idsLugar,
                    primerDiaMes,
                    cancellationToken)
                .ConfigureAwait(false);
            return CalcularConteoVendedoresDistintosCubDesdeFilas(filas);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _loggerEventGrid.Error(
                "Error al contar vendedores distintos con CUB primera cuota por lugares y mes",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message },
                    { LogKeyIdCompania, idCompania.ToString() }
                });
            throw new ErrorOperacionException(
                "Error al contar ejecutivos alineados a puntos cobrados (CUB) del mes",
                ex);
        }
    }

    /// <inheritdoc />
    public async Task<Dictionary<Guid, int>> ContarVendedoresDistintosCubPorCadaLugarEnMesAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid> idsLugar,
        DateTime primerDiaMes,
        CancellationToken cancellationToken = default)
    {
        if (idsLugar == null || idsLugar.Count == 0)
        {
            return new Dictionary<Guid, int>();
        }

        var filas = await ConsultarFilasVentasMesConPrimeraCuotaCubAsync(
                idCompania,
                idsLugar,
                primerDiaMes,
                cancellationToken)
            .ConfigureAwait(false);
        return CalcularConteoVendedoresDistintosCubPorLugarDesdeFilas(filas, idsLugar);
    }

    /// <inheritdoc />
    public async Task<int> ContarVentasCompletadasConContratoAffinityYDocumentoDigitalizadoPorLugaresYMesAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid> idsLugar,
        DateTime primerDiaMes,
        CancellationToken cancellationToken = default)
    {
        if (idsLugar == null || idsLugar.Count == 0)
        {
            return 0;
        }

        var inicioMes = primerDiaMes.Date;
        var inicioMesSiguiente = inicioMes.AddMonths(1);
        var estadosCompletado = VentaConsultaHelper.IdsCatEstadoCompletado;
        var idsSet = idsLugar as HashSet<Guid> ?? idsLugar.ToHashSet();
        var documentos = _context.Documentos.AsNoTracking();

        return await _context.Ventas
            .AsNoTracking()
            .Where(v =>
                v.Activo
                && v.IdCompania == idCompania
                && idsSet.Contains(v.IdLugar)
                && v.IdContratoAffinity != null
                && v.IdContratoAffinity > 0
                && v.FechaVenta.HasValue
                && v.FechaVenta >= inicioMes
                && v.FechaVenta < inicioMesSiguiente
                && estadosCompletado.Contains(v.IdCatEstado))
            .Where(v => documentos.Any(d =>
                d.IdVentas == v.IdVentas
                && d.Activo
                && d.CodigoDigitalizacion != null
                && d.CodigoDigitalizacion.Trim().Length > 0))
            .CountAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<Dictionary<Guid, int>> ContarVentasAffinityDigitalizadasPorCadaLugarEnMesAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid> idsLugar,
        DateTime primerDiaMes,
        CancellationToken cancellationToken = default)
    {
        if (idsLugar == null || idsLugar.Count == 0)
        {
            return new Dictionary<Guid, int>();
        }

        var inicioMes = primerDiaMes.Date;
        var inicioMesSiguiente = inicioMes.AddMonths(1);
        var estadosCompletado = VentaConsultaHelper.IdsCatEstadoCompletado;
        var idsSet = idsLugar as HashSet<Guid> ?? idsLugar.ToHashSet();
        var documentos = _context.Documentos.AsNoTracking();

        var parcial = await _context.Ventas
            .AsNoTracking()
            .Where(v =>
                v.Activo
                && v.IdCompania == idCompania
                && idsSet.Contains(v.IdLugar)
                && v.IdContratoAffinity != null
                && v.IdContratoAffinity > 0
                && v.FechaVenta.HasValue
                && v.FechaVenta >= inicioMes
                && v.FechaVenta < inicioMesSiguiente
                && estadosCompletado.Contains(v.IdCatEstado))
            .Where(v => documentos.Any(d =>
                d.IdVentas == v.IdVentas
                && d.Activo
                && d.CodigoDigitalizacion != null
                && d.CodigoDigitalizacion.Trim().Length > 0))
            .GroupBy(v => v.IdLugar)
            .Select(g => new { IdLugar = g.Key, Cnt = g.Count() })
            .ToDictionaryAsync(x => x.IdLugar, x => x.Cnt, cancellationToken)
            .ConfigureAwait(false);

        return CompletarConteosPorLugares(idsLugar, parcial);
    }

    /// <summary>
    /// Ventas del mes con <c>IdContratoAffinity</c> y evidencia de primera cuota pagada en CUB en ese mismo mes
    /// en <c>TEMP_HIS_CUB_PRIMER_CUOTA</c> (<c>ID_CLIENTE_PLAN_PRODUCTO</c>, <c>CMP_FECHA_PAGADA</c>).
    /// El join se expresa con <c>TEMP_HIS_CUB_PRIMER_CUOTA</c> como origen y <c>Ventas</c> enlazada por contrato;
    /// <c>Distinct</c> evita duplicar ventas si hay varias filas CUB por contrato en el mes.
    /// </summary>
    private IQueryable<Venta> CrearConsultaVentasMesConAffinityYPrimeraCuotaPagadaEnCub(
        Guid idCompania,
        IReadOnlyCollection<Guid> idsLugar,
        DateTime primerDiaMes)
    {
        var inicioMes = primerDiaMes.Date;
        var finExclusivoMes = inicioMes.AddMonths(1);
        var estadosCompletado = VentaConsultaHelper.IdsCatEstadoCompletado;
        var idsSet = idsLugar as HashSet<Guid> ?? idsLugar.ToHashSet();

        var cubDelMes = _context.TempHisCubPrimerCuotas.AsNoTracking()
            .Where(c =>
                c.IdClientePlanProducto > 0
                && c.CmpFechaPagada != null
                && c.CmpFechaPagada >= inicioMes
                && c.CmpFechaPagada < finExclusivoMes);

        IQueryable<Venta> ventasDelMes = _context.Ventas.AsNoTracking()
            .Where(v =>
                v.Activo
                && v.IdCompania == idCompania
                && idsSet.Contains(v.IdLugar)
                && v.IdContratoAffinity != null
                && v.IdContratoAffinity > 0
                && v.FechaVenta.HasValue
                && v.FechaVenta >= inicioMes
                && v.FechaVenta < finExclusivoMes
                && estadosCompletado.Contains(v.IdCatEstado));

        return (
                from filaCub in cubDelMes
                join venta in ventasDelMes
                    on filaCub.IdClientePlanProducto equals venta.IdContratoAffinity
                select venta)
            .Distinct();
    }

    private async Task<List<VentaMesCubPrimeraCuotaFila>> ConsultarFilasVentasMesConPrimeraCuotaCubAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid> idsLugar,
        DateTime primerDiaMes,
        CancellationToken cancellationToken)
    {
        var raw = await CrearConsultaVentasMesConAffinityYPrimeraCuotaPagadaEnCub(idCompania, idsLugar, primerDiaMes)
            .Select(v => new { v.IdVentas, v.IdLugar, v.IdVendedor, v.IdPlan, v.IdVentasPadre })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return raw.ConvertAll(x => new VentaMesCubPrimeraCuotaFila(
            x.IdVentas,
            x.IdLugar,
            x.IdVendedor,
            x.IdPlan,
            x.IdVentasPadre));
    }

    /// <inheritdoc />
    public async Task<int> ContarVentasCompletadasConAffinityYPrimeraCuotaCubPagadaEnMesPorLugaresAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid> idsLugar,
        DateTime primerDiaMes,
        CancellationToken cancellationToken = default)
    {
        if (idsLugar == null || idsLugar.Count == 0)
        {
            return 0;
        }

        try
        {
            return await CrearConsultaVentasMesConAffinityYPrimeraCuotaPagadaEnCub(idCompania, idsLugar, primerDiaMes)
                .CountAsync(cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _loggerEventGrid.Error(
                "Error al contar ventas con primera cuota pagada en CUB por lugares y mes",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message },
                    { LogKeyIdCompania, idCompania.ToString() }
                });
            throw new ErrorOperacionException(
                "Error al contar ventas cobradas (CUB) por agencia y mes",
                ex);
        }
    }

    /// <inheritdoc />
    public async Task<int> ContarVentasCompletadasConAffinityYPrimeraCuotaCubPagadaEnMesPorVendedorAsync(
        Guid idCompania,
        Guid idVendedor,
        DateTime primerDiaMes,
        CancellationToken cancellationToken = default)
    {
        if (idVendedor == Guid.Empty)
        {
            return 0;
        }

        try
        {
            var inicioMes = primerDiaMes.Date;
            var finExclusivoMes = inicioMes.AddMonths(1);
            var estadosCompletado = VentaConsultaHelper.IdsCatEstadoCompletado;

            return await _context.Ventas
                .AsNoTracking()
                .Where(v =>
                    v.Activo
                    && v.IdCompania == idCompania
                    && v.IdVendedor == idVendedor
                    && v.IdContratoAffinity != null
                    && v.IdContratoAffinity > 0
                    && v.FechaVenta.HasValue
                    && v.FechaVenta >= inicioMes
                    && v.FechaVenta < finExclusivoMes
                    && estadosCompletado.Contains(v.IdCatEstado))
                .Where(v =>
                    _context.TempHisCubPrimerCuotas.Any(c =>
                        c.IdClientePlanProducto > 0
                        && c.IdClientePlanProducto == v.IdContratoAffinity
                        && c.CmpFechaPagada != null
                        && c.CmpFechaPagada >= inicioMes
                        && c.CmpFechaPagada < finExclusivoMes))
                .CountAsync(cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _loggerEventGrid.Error(
                "Error al contar ventas con primera cuota pagada en CUB por vendedor y mes",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message },
                    { LogKeyIdCompania, idCompania.ToString() },
                    { "IdVendedor", idVendedor.ToString() }
                });
            throw new ErrorOperacionException(
                "Error al contar ventas cobradas (CUB) por vendedor y mes",
                ex);
        }
    }

    /// <inheritdoc />
    public async Task<Dictionary<Guid, int>> ContarVentasCubPagadasEnMesPorCadaLugarAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid> idsLugar,
        DateTime primerDiaMes,
        CancellationToken cancellationToken = default)
    {
        if (idsLugar == null || idsLugar.Count == 0)
        {
            return new Dictionary<Guid, int>();
        }

        try
        {
            var parcial = await CrearConsultaVentasMesConAffinityYPrimeraCuotaPagadaEnCub(idCompania, idsLugar, primerDiaMes)
                .GroupBy(v => v.IdLugar)
                .Select(g => new { IdLugar = g.Key, Cnt = g.Count() })
                .ToDictionaryAsync(x => x.IdLugar, x => x.Cnt, cancellationToken)
                .ConfigureAwait(false);

            return CompletarConteosPorLugares(idsLugar, parcial);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _loggerEventGrid.Error(
                "Error al contar ventas CUB pagadas por cada lugar y mes",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message },
                    { LogKeyIdCompania, idCompania.ToString() }
                });
            throw new ErrorOperacionException(
                "Error al contar ventas cobradas (CUB) por agencia y mes (por lugar)",
                ex);
        }
    }

    /// <inheritdoc />
    public async Task<Dictionary<long, PrimeraCuotaPorContratoAffinityLectura>> ObtenerPrimeraCuotaPorContratosAffinityAsync(
        IReadOnlyCollection<long> idsContratoAffinity,
        CancellationToken cancellationToken = default)
    {
        if (idsContratoAffinity == null || idsContratoAffinity.Count == 0)
        {
            return new Dictionary<long, PrimeraCuotaPorContratoAffinityLectura>();
        }

        try
        {
            var idsList = idsContratoAffinity.Distinct().ToList();
            var dictPrincipalGlobal = new Dictionary<long, DateTime?>();
            var idsConPrincipalGlobal = new HashSet<long>();

            foreach (var chunk in idsList.Chunk(TamanoLoteContainsSqlServer))
            {
                var lote = chunk.ToArray();
                var desdePrincipal = await _context.TempHisCubPrimerCuotas.AsNoTracking()
                    .Where(c => lote.Contains(c.IdClientePlanProducto))
                    .GroupBy(c => c.IdClientePlanProducto)
                    .Select(g => new
                    {
                        Id = g.Key,
                        MaxPagada = g.Max(x => x.CmpFechaPagada)
                    })
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false);

                foreach (var row in desdePrincipal)
                {
                    var id = (long)row.Id;
                    idsConPrincipalGlobal.Add(id);
                    dictPrincipalGlobal[id] = row.MaxPagada;
                }
            }

            var resultado = new Dictionary<long, PrimeraCuotaPorContratoAffinityLectura>();
            foreach (var id in idsList)
            {
                if (!idsConPrincipalGlobal.Contains(id))
                {
                    continue;
                }

                dictPrincipalGlobal.TryGetValue(id, out var maxPrincipal);
                resultado[id] = new PrimeraCuotaPorContratoAffinityLectura(
                    id,
                    true,
                    maxPrincipal,
                    false,
                    null);
            }

            return resultado;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _loggerEventGrid.Error(
                "Error al obtener agregados de primera cuota CUB por contratos Affinity",
                ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            throw new ErrorOperacionException(
                "Error al obtener primera cuota CUB por contratos Affinity",
                ex);
        }
    }

    /// <inheritdoc />
    public async Task<HashSet<Guid>> ObtenerIdsVentasConCodigoDigitalizacionAsync(
        IReadOnlyCollection<Guid> idsVentas,
        CancellationToken cancellationToken = default)
    {
        if (idsVentas == null || idsVentas.Count == 0)
        {
            return new HashSet<Guid>();
        }

        try
        {
            var idsDistintos = (idsVentas as HashSet<Guid> ?? idsVentas.ToHashSet()).ToList();
            var resultado = new HashSet<Guid>();
            foreach (var chunk in idsDistintos.Chunk(TamanoLoteContainsSqlServer))
            {
                var lote = chunk.ToHashSet();
                var ids = await _context.Documentos.AsNoTracking()
                    .Where(d =>
                        lote.Contains(d.IdVentas)
                        && d.Activo
                        && d.CodigoDigitalizacion != null
                        && d.CodigoDigitalizacion.Trim().Length > 0)
                    .Select(d => d.IdVentas)
                    .Distinct()
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false);

                foreach (var id in ids)
                {
                    resultado.Add(id);
                }
            }

            return resultado;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _loggerEventGrid.Error(
                "Error al consultar ventas con código de digitalización",
                ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            throw new ErrorOperacionException(
                "Error al consultar ventas digitalizadas por identificadores",
                ex);
        }
    }

    /// <inheritdoc />
    public async Task<HashSet<Guid>> ObtenerIdsVentasConNumeroCertificadoEnDocumentosActivosAsync(
        IReadOnlyCollection<Guid> idsVentas,
        CancellationToken cancellationToken = default)
    {
        if (idsVentas == null || idsVentas.Count == 0)
        {
            return new HashSet<Guid>();
        }

        try
        {
            var idsDistintos = (idsVentas as HashSet<Guid> ?? idsVentas.ToHashSet()).ToList();
            var resultado = new HashSet<Guid>();
            foreach (var chunk in idsDistintos.Chunk(TamanoLoteContainsSqlServer))
            {
                var lote = chunk.ToHashSet();
                var ids = await _context.Documentos.AsNoTracking()
                    .Where(d =>
                        lote.Contains(d.IdVentas)
                        && d.Activo
                        && d.NumeroCertificado != null
                        && d.NumeroCertificado.Trim().Length > 0)
                    .Select(d => d.IdVentas)
                    .Distinct()
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false);

                foreach (var id in ids)
                {
                    resultado.Add(id);
                }
            }

            return resultado;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _loggerEventGrid.Error(
                "Error al consultar ventas con número de certificado en documentos",
                ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            throw new ErrorOperacionException(
                "Error al consultar ventas con número de certificado por identificadores",
                ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<Venta>> ListarVentasParaDetallePuntosPorMesEnLugaresAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid> idsLugar,
        DateTime primerDiaMes,
        CancellationToken cancellationToken = default)
    {
        if (idsLugar == null || idsLugar.Count == 0)
        {
            return new List<Venta>();
        }

        try
        {
            return await CrearConsultaVentasMesConAffinityYPrimeraCuotaPagadaEnCub(idCompania, idsLugar, primerDiaMes)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _loggerEventGrid.Error(
                "Error al listar ventas para detalle de puntos por mes y lugares",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message },
                    { LogKeyIdCompania, idCompania.ToString() }
                });
            throw new ErrorOperacionException(
                "Error al listar ventas para detalle de puntos realizados por mes",
                ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<VentasPrimeraCuotaCubPorMesLectura>> ListarVentasConPrimeraCuotaCubPorRangoFechaVentaAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid>? idsLugar,
        DateTime fechaVentaDesde,
        DateTime fechaVentaHastaInclusive,
        CancellationToken cancellationToken = default,
        Guid? idVendedor = null)
    {
        var (inicioInclusivo, finExclusivo) = VentaPrimeraCuotaCubRangoFechasHelper.NormalizarRangoPorFechaVentaInclusive(
            fechaVentaDesde,
            fechaVentaHastaInclusive);

        if (inicioInclusivo >= finExclusivo)
        {
            return new List<VentasPrimeraCuotaCubPorMesLectura>();
        }

        try
        {
            var estadosCompletado = VentaConsultaHelper.IdsCatEstadoCompletado;
            IQueryable<Venta> consultaVentas = _context.Ventas.AsNoTracking()
                .Where(v =>
                    v.Activo
                    && v.IdCompania == idCompania
                    && v.IdContratoAffinity.HasValue
                    && v.IdContratoAffinity.Value > 0
                    && v.FechaVenta.HasValue
                    && v.FechaVenta >= inicioInclusivo
                    && v.FechaVenta < finExclusivo
                    && estadosCompletado.Contains(v.IdCatEstado));

            if (idsLugar != null && idsLugar.Count > 0)
            {
                var idsLugarSet = idsLugar as HashSet<Guid> ?? idsLugar.ToHashSet();
                consultaVentas = consultaVentas.Where(v => idsLugarSet.Contains(v.IdLugar));
            }

            if (idVendedor.HasValue && idVendedor.Value != Guid.Empty)
            {
                var idV = idVendedor.Value;
                consultaVentas = consultaVentas.Where(v => v.IdVendedor == idV);
            }

            // Tabla principal: TEMP_HIS_CUB_PRIMER_CUOTA; join solo con contrato Affinity válido (> 0) en ambos lados.
            var cub = _context.TempHisCubPrimerCuotas.AsNoTracking()
                .Where(c => c.IdClientePlanProducto > 0);
            var filasPlanas = await (
                    from filaCub in cub
                    join venta in consultaVentas
                        on filaCub.IdClientePlanProducto equals venta.IdContratoAffinity
                    select new VentaConPrimeraCuotaCubPorRangoLectura(
                        venta.IdVentas,
                        venta.IdCompania,
                        venta.IdLugar,
                        venta.IdContratoAffinity!.Value,
                        venta.FechaVenta,
                        venta.IdPlan,
                        venta.IdVendedor,
                        venta.IdCatEstado,
                        venta.IdVentasPadre,
                        filaCub.IdClientePlanProducto,
                        filaCub.CmpFechaPagada,
                        filaCub.IdEstadoDePago,
                        venta.IdGrupoProducto))
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            var filasPlanasSinDuplicadosPorVenta = DeduplicarFilasCubPorIdVentasPreferiendoFechaPagoMasReciente(filasPlanas);

            var agrupadasPorMes = VentaPrimeraCuotaCubPorRangoAgrupacionPorMesHelper.AgruparPorMesCalendarioFechaVenta(filasPlanasSinDuplicadosPorVenta);

            RegistrarLogUnionVentasTempHisCubPrimerCuota(
                idCompania,
                idsLugar,
                inicioInclusivo,
                finExclusivo,
                filasPlanasSinDuplicadosPorVenta);

            return agrupadasPorMes;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _loggerEventGrid.Error(
                "Error al listar ventas con primera cuota CUB por rango de fecha de venta",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message },
                    { LogKeyIdCompania, idCompania.ToString() }
                });
            throw new ErrorOperacionException(
                "Error al listar ventas con primera cuota CUB por rango de fecha de venta",
                ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<VentasPrimeraCuotaCubPorMesLectura>> AgruparVentasCompletadasConContratoAffinityPorRangoFechaVentaAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid>? idsLugar,
        DateTime fechaVentaDesde,
        DateTime fechaVentaHastaInclusive,
        CancellationToken cancellationToken = default)
    {
        var (inicioInclusivo, finExclusivo) = VentaPrimeraCuotaCubRangoFechasHelper.NormalizarRangoPorFechaVentaInclusive(
            fechaVentaDesde,
            fechaVentaHastaInclusive);

        if (inicioInclusivo >= finExclusivo)
        {
            return new List<VentasPrimeraCuotaCubPorMesLectura>();
        }

        try
        {
            var estadosCompletado = VentaConsultaHelper.IdsCatEstadoCompletado;
            IQueryable<Venta> consultaVentas = _context.Ventas.AsNoTracking()
                .Where(v =>
                    v.Activo
                    && v.IdCompania == idCompania
                    && v.IdContratoAffinity.HasValue
                    && v.IdContratoAffinity.Value > 0
                    && v.FechaVenta.HasValue
                    && v.FechaVenta >= inicioInclusivo
                    && v.FechaVenta < finExclusivo
                    && estadosCompletado.Contains(v.IdCatEstado));

            if (idsLugar != null && idsLugar.Count > 0)
            {
                var idsLugarSet = idsLugar as HashSet<Guid> ?? idsLugar.ToHashSet();
                consultaVentas = consultaVentas.Where(v => idsLugarSet.Contains(v.IdLugar));
            }

            var minimas = await consultaVentas
                .Select(v => new { Anio = v.FechaVenta!.Value.Year, Mes = v.FechaVenta!.Value.Month, v.IdVendedor })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            return minimas
                .GroupBy(x => new DateTime(x.Anio, x.Mes, 1, 0, 0, 0, DateTimeKind.Unspecified))
                .OrderBy(g => g.Key)
                .Select(g =>
                {
                    var lista = g.ToList();
                    var ejecutivos = lista.Select(z => z.IdVendedor).Distinct().Count();
                    return new VentasPrimeraCuotaCubPorMesLectura(
                        g.Key,
                        new List<VentaConPrimeraCuotaCubPorRangoLectura>(),
                        lista.Count,
                        ejecutivos);
                })
                .ToList();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _loggerEventGrid.Error(
                "Error al agrupar ventas completadas con IdContratoAffinity por rango de fecha de venta",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message },
                    { LogKeyIdCompania, idCompania.ToString() }
                });
            throw new ErrorOperacionException(
                "Error al agrupar ventas con contrato Affinity por periodo",
                ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<VentasPrimeraCuotaCubPorMesLectura>> AgruparConteoVentasCompletadasPorMesConZonificacionPorVendedorAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid> idsLugar,
        DateTime fechaVentaDesde,
        DateTime fechaVentaHastaInclusive,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(idsLugar);
        if (idsLugar.Count == 0)
        {
            return new List<VentasPrimeraCuotaCubPorMesLectura>();
        }

        var (inicioInclusivo, finExclusivo) = VentaPrimeraCuotaCubRangoFechasHelper.NormalizarRangoPorFechaVentaInclusive(
            fechaVentaDesde,
            fechaVentaHastaInclusive);

        if (inicioInclusivo >= finExclusivo)
        {
            return new List<VentasPrimeraCuotaCubPorMesLectura>();
        }

        try
        {
            var estadosCompletado = VentaConsultaHelper.IdsCatEstadoCompletado;
            var idsLugarSet = idsLugar as HashSet<Guid> ?? idsLugar.ToHashSet();
            var zonificaciones = _context.ZonificacionesVenta.AsNoTracking()
                .Where(z =>
                    z.Activo
                    && z.IdCompania == idCompania
                    && idsLugarSet.Contains(z.IdLugar));

            IQueryable<Venta> ventas = _context.Ventas.AsNoTracking()
                .Where(v =>
                    v.Activo
                    && v.IdCompania == idCompania
                    && v.FechaVenta.HasValue
                    && v.FechaVenta >= inicioInclusivo
                    && v.FechaVenta < finExclusivo
                    && estadosCompletado.Contains(v.IdCatEstado));

            var pares = await (
                    from v in ventas
                    join z in zonificaciones on v.IdVendedor equals z.IdUsuario
                    select new { v.IdVentas, v.IdVendedor, FechaVenta = v.FechaVenta!.Value })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            return pares
                .GroupBy(x => new DateTime(x.FechaVenta.Year, x.FechaVenta.Month, 1, 0, 0, 0, DateTimeKind.Unspecified))
                .OrderBy(g => g.Key)
                .Select(g => new VentasPrimeraCuotaCubPorMesLectura(
                    g.Key,
                    new List<VentaConPrimeraCuotaCubPorRangoLectura>(),
                    g.Select(x => x.IdVentas).Distinct().Count(),
                    g.Select(x => x.IdVendedor).Distinct().Count()))
                .ToList();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _loggerEventGrid.Error(
                "Error al agrupar ventas Hunter por mes con zonificación por vendedor",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message },
                    { LogKeyIdCompania, idCompania.ToString() }
                });
            throw new ErrorOperacionException(
                "Error al consultar ventas por periodo (Hunter) con zonificación de vendedor",
                ex);
        }
    }

    /// <summary>
    /// Registra en log el resultado del join con origen <c>TEMP_HIS_CUB_PRIMER_CUOTA</c> y <c>Ventas</c> por <c>IdClientePlanProducto</c> = <c>IdContratoAffinity</c>.
    /// </summary>
    private void RegistrarLogUnionVentasTempHisCubPrimerCuota(
        Guid idCompania,
        IReadOnlyCollection<Guid>? idsLugar,
        DateTime inicioInclusivo,
        DateTime finExclusivo,
        List<VentaConPrimeraCuotaCubPorRangoLectura> filasJoin)
    {
        var propiedades = new Dictionary<string, string>
        {
            { ClaveLogAccionUnionCub, ValorLogAccionUnionCub },
            { LogKeyIdCompania, idCompania.ToString() },
            {
                ClaveLogFechaVentaDesdeInclusive,
                inicioInclusivo.ToString("o", CultureInfo.InvariantCulture)
            },
            {
                ClaveLogFechaVentaHastaExclusive,
                finExclusivo.ToString("o", CultureInfo.InvariantCulture)
            },
            {
                ClaveLogIdsLugarFiltro,
                idsLugar == null || idsLugar.Count == 0
                    ? "0_sin_filtro_todos_lugares"
                    : idsLugar.Count.ToString(CultureInfo.InvariantCulture)
            },
            {
                ClaveLogTotalFilasJoin,
                filasJoin.Count.ToString(CultureInfo.InvariantCulture)
            }
        };

        if (filasJoin.Count > 0)
        {
            var muestra = filasJoin
                .Take(CantidadMaximaFilasMuestraLogUnionCub)
                .Select(FormatearFilaUnionCubParaLog);
            propiedades[ClaveLogMuestraFilas] = string.Join(" || ", muestra);
            if (filasJoin.Count > CantidadMaximaFilasMuestraLogUnionCub)
            {
                propiedades[ClaveLogMuestraNota] =
                    $"truncado_a_{CantidadMaximaFilasMuestraLogUnionCub}_de_{filasJoin.Count}";
            }
        }

        _loggerEventGrid.Info(
            "Join TEMP_HIS_CUB_PRIMER_CUOTA (principal) → Ventas: IdClientePlanProducto = IdContratoAffinity (> 0 en ambos lados); ventas sin contrato Affinity nulo o no positivo quedan fuera.",
            propiedades);

        if (_logger != null && _logger.IsEnabled(LogLevel.Information))
        {
            var detalle = string.Join(" | ", propiedades.Select(kv => $"{kv.Key}={kv.Value}"));
            _logger.LogInformation(
                "[Union TEMP_HIS_CUB_PRIMER_CUOTA→Ventas] {Detalle}",
                detalle);
        }
    }

    private static List<VentaConPrimeraCuotaCubPorRangoLectura> DeduplicarFilasCubPorIdVentasPreferiendoFechaPagoMasReciente(
        List<VentaConPrimeraCuotaCubPorRangoLectura> filasPlanas)
    {
        if (filasPlanas == null || filasPlanas.Count == 0)
        {
            return filasPlanas ?? new List<VentaConPrimeraCuotaCubPorRangoLectura>();
        }

        return filasPlanas
            .GroupBy(f => f.IdVentas)
            .Select(grupo => grupo
                .OrderByDescending(f => f.CmpFechaPagada)
                .ThenByDescending(f => f.IdEstadoDePago ?? int.MinValue)
                .First())
            .ToList();
    }

    private static string FormatearFilaUnionCubParaLog(VentaConPrimeraCuotaCubPorRangoLectura f)
    {
        var fechaVenta = f.FechaVenta.HasValue
            ? f.FechaVenta.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : "-";
        var cmpPagada = f.CmpFechaPagada.HasValue
            ? f.CmpFechaPagada.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : "-";
        var estadoPago = f.IdEstadoDePago.HasValue
            ? f.IdEstadoDePago.Value.ToString(CultureInfo.InvariantCulture)
            : "-";
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{f.IdVentas}|contrato={f.IdContratoAffinity}|lugar={f.IdLugar}|fechaVenta={fechaVenta}|cmpFechaPagada={cmpPagada}|plan={f.IdPlan}|grupoProducto={f.IdGrupoProducto}|idEstadoPago={estadoPago}");
    }
}