using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Infraestructura.DbContext;
using System;
using System.Collections.Generic;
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
    
    private readonly VentasDbContext _context;
    private readonly ILoggerPort _loggerEventGrid;

    public VentaRepositorio(
        VentasDbContext context,
        ILoggerPort loggerEventGrid)
    {
        _context = context;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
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

            await RegistrarDiagnosticoFiltrosAsync(filtros, cancellationToken);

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

    /// <summary>
    /// Registra en log información de diagnóstico sobre valores de IdCatEstado en BD cuando hay filtro por compañía y estado (solo para depuración).
    /// </summary>
    /// <param name="filtros">Filtros de la consulta (IdCompania e IdCatEstado).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    private async Task RegistrarDiagnosticoFiltrosAsync(
        ConsultarVentasFiltros filtros,
        CancellationToken cancellationToken)
    {
        if (!filtros.IdCompania.HasValue || string.IsNullOrWhiteSpace(filtros.IdCatEstado))
        {
            return;
        }

        try
        {
            var idCompaniasEnBD = await _context.Ventas
                .AsNoTracking()
                .Where(v => v.Activo)
                .Select(v => v.IdCompania)
                .Distinct()
                .OrderBy(id => id)
                .Take(10)
                .ToListAsync(cancellationToken);
            _ = idCompaniasEnBD.Contains(filtros.IdCompania.Value);

            var valoresReales = await _context.Ventas
                .AsNoTracking()
                .Where(v => v.Activo && v.IdCompania == filtros.IdCompania.Value)
                .Select(v => new { v.IdCatEstado })
                .Distinct()
                .ToListAsync(cancellationToken);
            var valoresEncontrados = string.Join(", ", valoresReales.Select(v => $"'{v.IdCatEstado}'"));
            _loggerEventGrid.Info("DIAGNÓSTICO: Valores de IdCatEstado que existen en la BD", new Dictionary<string, string>
            {
                { LogKeyIdCompania, filtros.IdCompania.Value.ToString() },
                { "IdCatEstadoBuscado", filtros.IdCatEstado },
                { "ValoresEncontrados", valoresEncontrados },
                { "CantidadValoresDistintos", valoresReales.Count.ToString() }
            });

            var countConEstado = await _context.Ventas
                .AsNoTracking()
                .Where(v => v.Activo && v.IdCompania == filtros.IdCompania.Value && v.IdCatEstado == filtros.IdCatEstado)
                .CountAsync(cancellationToken);
            _loggerEventGrid.Info("DIAGNÓSTICO: Conteo directo con filtros", new Dictionary<string, string>
            {
                { "CountConEstado", countConEstado.ToString() },
                { LogKeyIdCompania, filtros.IdCompania.Value.ToString() },
                { "IdCatEstado", filtros.IdCatEstado }
            });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error en consulta de diagnóstico", ex, new Dictionary<string, string>());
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
        if (!filtros.IdCompania.HasValue) return query;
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
}