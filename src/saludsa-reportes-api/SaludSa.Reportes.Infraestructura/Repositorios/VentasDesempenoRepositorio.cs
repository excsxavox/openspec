using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de ventas y desempeño usando Entity Framework Core con Microsoft Fabric
/// Usa la tabla/vista pre-agregada sl_rp_metricas_ventas_ejecutivo que contiene todas las métricas pre-calculadas
/// </summary>
public class VentasDesempenoRepositorio : IVentasDesempenoRepositorio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILogger<VentasDesempenoRepositorio> _logger;

    public VentasDesempenoRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILogger<VentasDesempenoRepositorio> logger)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<ReporteVentasDesempenoFiltrosDto> ObtenerFiltrosAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var sponsors = new List<SponsorFiltroDto>();
            var tiposProducto = new List<TipoProductoFiltroDto>();
            var productos = new List<ProductoFiltroDto>();
            var planes = new List<PlanFiltroDto>();

            return new ReporteVentasDesempenoFiltrosDto(
                Sponsors: sponsors,
                TiposProducto: tiposProducto,
                Productos: productos,
                Planes: planes
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener filtros: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<(List<ReporteVentasDesempenoItemDto> Datos, int TotalRegistros)> ConsultarVentasDesempenoAsync(
        ReporteVentasDesempenoConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            return await ConsultarMetricasVentasEjecutivoAsync(
                context,
                request,
                pagina,
                tamanoPagina,
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar ventas y desempeño: {Mensaje}", ex.Message);
            throw;
        }
    }

    /// <summary>
    /// Consulta usando la tabla/vista pre-agregada sl_rp_metricas_ventas_ejecutivo
    /// Esta tabla tiene todas las métricas pre-calculadas, incluyendo COBROS_PERIODOS_ANTERIORES
    /// </summary>
    private async Task<(List<ReporteVentasDesempenoItemDto> Datos, int TotalRegistros)> ConsultarMetricasVentasEjecutivoAsync(
        ReportesDbContext context,
        ReporteVentasDesempenoConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken)
    {
        var fechaDesde = Formato.StringToDateTime(request.FechaDesde) 
            ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.");
        var fechaHasta = Formato.StringToDateTime(request.FechaHasta) 
            ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");

        var fechaHastaExclusiva = fechaHasta.AddDays(1);

        // Optimización: AsNoTracking() para consultas de solo lectura (mejora performance)
        // Usar FECHA_VIGENCIA como campo de filtro (según el query del usuario)
        var query = context.MetricasVentasEjecutivo.AsNoTracking().AsQueryable()
            .Where(mv => mv.FechaVigencia >= fechaDesde && mv.FechaVigencia < fechaHastaExclusiva);

        // Aplicar filtros
        if (request.Productos != null && request.Productos.Any())
        {
            var idsValidos = request.Productos
                .Where(p => !string.IsNullOrWhiteSpace(p) && int.TryParse(p, out _))
                .Select(p => int.Parse(p))
                .ToList();
            
            if (idsValidos.Any())
            {
                query = query.Where(mv => mv.IdProducto != null && idsValidos.Contains(mv.IdProducto.Value));
            }
        }

        if (request.Planes != null && request.Planes.Any())
        {
            var idsValidos = request.Planes
                .Where(p => !string.IsNullOrWhiteSpace(p) && int.TryParse(p, out _))
                .Select(p => int.Parse(p))
                .ToList();
            
            if (idsValidos.Any())
            {
                query = query.Where(mv => mv.IdPlanProducto != null && idsValidos.Contains(mv.IdPlanProducto.Value));
            }
        }

        if (request.Sponsors != null && request.Sponsors.Any())
        {
            var itemsValidos = request.Sponsors.Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
            if (itemsValidos.Any())
            {
                query = query.Where(mv => mv.Sponsor != null && itemsValidos.Contains(mv.Sponsor));
            }
        }

        if (request.Vendedores != null && request.Vendedores.Any())
        {
            var itemsValidos = request.Vendedores.Where(v => !string.IsNullOrWhiteSpace(v)).ToList();
            if (itemsValidos.Any())
            {
                query = query.Where(mv => mv.IdentificacionVendedor != null && itemsValidos.Contains(mv.IdentificacionVendedor));
            }
        }

        // Aplicar filtros dinámicos (zonificación)
        if (request.FiltrosDinamicos != null && request.FiltrosDinamicos.Any())
        {
            foreach (var filtro in request.FiltrosDinamicos)
            {
                var key = filtro.Key;
                var jsonElement = filtro.Value;

                if (string.IsNullOrWhiteSpace(key)) continue;
                if (jsonElement.ValueKind == JsonValueKind.Null) continue;

                string? value = null;
                try
                {
                    if (jsonElement.ValueKind == JsonValueKind.String)
                    {
                        value = jsonElement.GetString();
                    }
                    else
                    {
                        value = jsonElement.GetRawText();
                    }
                }
                catch
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(value)) continue;

                var pattern = $"%\"{key.Trim()}\":%\"{value}\"%";
                query = query.Where(mv => mv.IdJson != null && EF.Functions.Like(mv.IdJson, pattern));
            }
        }

        // OPTIMIZACIÓN: Contar total usando helper centralizado
        var queryParaContar = query
            .GroupBy(mv => new
            {
                mv.IdentificacionVendedor,
                mv.NombreVendedor,
                mv.CargoVendedor,
                IdJson = mv.IdJson ?? string.Empty
            });
        
        var totalRegistros = await queryParaContar.CountOptimizadoAsync(cancellationToken);

        // OPTIMIZACIÓN: Agrupar, ordenar y paginar en SQL (solo traer los datos necesarios)
        // Ordenar por NombreVendedor en SQL (no podemos ordenar por zonificación porque requiere parsear JSON)
        var resultadosAgregados = await query
            .GroupBy(mv => new
            {
                mv.IdentificacionVendedor,
                mv.NombreVendedor,
                mv.CargoVendedor,
                IdJson = mv.IdJson ?? string.Empty
            })
            .Select(g => new
            {
                g.Key.IdentificacionVendedor,
                g.Key.NombreVendedor,
                g.Key.CargoVendedor,
                g.Key.IdJson,
                Vendidos = g.Sum(mv => mv.Vendidos ?? 0L),
                Cobrados = g.Sum(mv => mv.Cobrados ?? 0L),
                NoCobrados = g.Sum(mv => mv.NoCobrados ?? 0L),
                Anulados = g.Sum(mv => mv.Anulados ?? 0L),
                CobrosPeriodosAnteriores = g.Sum(mv => mv.CobrosPeriodosAnteriores ?? 0L)
            })
            .OrderBy(r => r.NombreVendedor ?? string.Empty) // Ordenar en SQL
            .Skip((pagina - 1) * tamanoPagina) // Paginar en SQL
            .Take(tamanoPagina) // Paginar en SQL
            .ToListAsync(cancellationToken);

        // OPTIMIZACIÓN: Extraer zonificación solo de los resultados paginados (pocos registros)
        // Ordenar por zonificación en memoria (solo de los registros paginados)
        var resultados = resultadosAgregados
            .Select(r => new
            {
                r.IdentificacionVendedor,
                r.NombreVendedor,
                r.CargoVendedor,
                r.IdJson,
                r.Vendidos,
                r.Cobrados,
                r.NoCobrados,
                r.Anulados,
                r.CobrosPeriodosAnteriores,
                ZonificacionSponsor = ExtraerZonificacion(r.IdJson) // Extraer solo de los paginados
            })
            .OrderBy(r => r.ZonificacionSponsor)
            .ThenBy(r => r.NombreVendedor)
            .Select(r => new ReporteVentasDesempenoItemDto(
                ZonificacionSponsor: r.ZonificacionSponsor,
                IdentificacionVendedor: r.IdentificacionVendedor ?? string.Empty,
                NombreVendedor: r.NombreVendedor ?? string.Empty,
                CargoVendedor: r.CargoVendedor ?? string.Empty,
                Vendidos: (int)r.Vendidos,
                Cobrados: (int)r.Cobrados,
                NoCobrados: (int)r.NoCobrados,
                Anulados: (int)r.Anulados,
                CobrosPeriodosAnteriores: (int)r.CobrosPeriodosAnteriores
            ))
            .ToList();

        return (resultados, totalRegistros);
    }

    public async Task<List<ReporteVentasDesempenoItemDto>> ConsultarVentasDesempenoParaExportarAsync(
        ReporteVentasDesempenoExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            // Convertir a request de consulta para reutilizar la lógica
            var consultaRequest = new ReporteVentasDesempenoConsultaRequest(
                FechaDesde: request.FechaDesde,
                FechaHasta: request.FechaHasta,
                Productos: request.Productos,
                Planes: request.Planes,
                Sponsors: request.Sponsors,
                Vendedores: request.Vendedores
            )
            {
                FiltrosDinamicos = request.FiltrosDinamicos
            };

            // OPTIMIZACIÓN: Método específico optimizado para obtener todos los resultados sin paginación
            return await ConsultarTodosLosResultadosOptimizadoAsync(
                context,
                consultaRequest,
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar ventas y desempeño para exportar: {Mensaje}", ex.Message);
            throw;
        }
    }

    /// <summary>
    /// Consulta optimizada para obtener TODOS los resultados sin paginación.
    /// Optimizado para exportación o visualización completa.
    /// </summary>
    private async Task<List<ReporteVentasDesempenoItemDto>> ConsultarTodosLosResultadosOptimizadoAsync(
        ReportesDbContext context,
        ReporteVentasDesempenoConsultaRequest request,
        CancellationToken cancellationToken)
    {
        var fechaDesde = Formato.StringToDateTime(request.FechaDesde) 
            ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.");
        var fechaHasta = Formato.StringToDateTime(request.FechaHasta) 
            ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");

        var fechaHastaExclusiva = fechaHasta.AddDays(1);

        // Optimización: AsNoTracking() para consultas de solo lectura (mejora performance)
        // Usar FECHA_VIGENCIA como campo de filtro
        var query = context.MetricasVentasEjecutivo.AsNoTracking().AsQueryable()
            .Where(mv => mv.FechaVigencia >= fechaDesde && mv.FechaVigencia < fechaHastaExclusiva);

        // Aplicar filtros (misma lógica que el método paginado)
        if (request.Productos != null && request.Productos.Any())
        {
            var idsValidos = request.Productos
                .Where(p => !string.IsNullOrWhiteSpace(p) && int.TryParse(p, out _))
                .Select(p => int.Parse(p))
                .ToList();
            
            if (idsValidos.Any())
            {
                query = query.Where(mv => mv.IdProducto != null && idsValidos.Contains(mv.IdProducto.Value));
            }
        }

        if (request.Planes != null && request.Planes.Any())
        {
            var idsValidos = request.Planes
                .Where(p => !string.IsNullOrWhiteSpace(p) && int.TryParse(p, out _))
                .Select(p => int.Parse(p))
                .ToList();
            
            if (idsValidos.Any())
            {
                query = query.Where(mv => mv.IdPlanProducto != null && idsValidos.Contains(mv.IdPlanProducto.Value));
            }
        }

        if (request.Sponsors != null && request.Sponsors.Any())
        {
            var itemsValidos = request.Sponsors.Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
            if (itemsValidos.Any())
            {
                query = query.Where(mv => mv.Sponsor != null && itemsValidos.Contains(mv.Sponsor));
            }
        }

        if (request.Vendedores != null && request.Vendedores.Any())
        {
            var itemsValidos = request.Vendedores.Where(v => !string.IsNullOrWhiteSpace(v)).ToList();
            if (itemsValidos.Any())
            {
                query = query.Where(mv => mv.IdentificacionVendedor != null && itemsValidos.Contains(mv.IdentificacionVendedor));
            }
        }

        // Aplicar filtros dinámicos (zonificación)
        if (request.FiltrosDinamicos != null && request.FiltrosDinamicos.Any())
        {
            foreach (var filtro in request.FiltrosDinamicos)
            {
                var key = filtro.Key;
                var jsonElement = filtro.Value;

                if (string.IsNullOrWhiteSpace(key)) continue;
                if (jsonElement.ValueKind == JsonValueKind.Null) continue;

                string? value = null;
                try
                {
                    if (jsonElement.ValueKind == JsonValueKind.String)
                    {
                        value = jsonElement.GetString();
                    }
                    else
                    {
                        value = jsonElement.GetRawText();
                    }
                }
                catch
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(value)) continue;

                var pattern = $"%\"{key.Trim()}\":%\"{value}\"%";
                query = query.Where(mv => mv.IdJson != null && EF.Functions.Like(mv.IdJson, pattern));
            }
        }

        // OPTIMIZACIÓN: Agrupar y ordenar en SQL, traer todos los resultados de una vez
        // Ordenar por NombreVendedor en SQL para mejor rendimiento
        var resultadosAgregados = await query
            .GroupBy(mv => new
            {
                mv.IdentificacionVendedor,
                mv.NombreVendedor,
                mv.CargoVendedor,
                IdJson = mv.IdJson ?? string.Empty
            })
            .Select(g => new
            {
                g.Key.IdentificacionVendedor,
                g.Key.NombreVendedor,
                g.Key.CargoVendedor,
                g.Key.IdJson,
                Vendidos = g.Sum(mv => mv.Vendidos ?? 0L),
                Cobrados = g.Sum(mv => mv.Cobrados ?? 0L),
                NoCobrados = g.Sum(mv => mv.NoCobrados ?? 0L),
                Anulados = g.Sum(mv => mv.Anulados ?? 0L),
                CobrosPeriodosAnteriores = g.Sum(mv => mv.CobrosPeriodosAnteriores ?? 0L)
            })
            .OrderBy(r => r.NombreVendedor ?? string.Empty) // Ordenar en SQL
            .ToListAsync(cancellationToken);

        // OPTIMIZACIÓN: Extraer zonificación y ordenar por ella en memoria (solo una vez)
        var resultados = resultadosAgregados
            .Select(r => new
            {
                r.IdentificacionVendedor,
                r.NombreVendedor,
                r.CargoVendedor,
                r.IdJson,
                r.Vendidos,
                r.Cobrados,
                r.NoCobrados,
                r.Anulados,
                r.CobrosPeriodosAnteriores,
                ZonificacionSponsor = ExtraerZonificacion(r.IdJson)
            })
            .OrderBy(r => r.ZonificacionSponsor)
            .ThenBy(r => r.NombreVendedor)
            .Select(r => new ReporteVentasDesempenoItemDto(
                ZonificacionSponsor: r.ZonificacionSponsor,
                IdentificacionVendedor: r.IdentificacionVendedor ?? string.Empty,
                NombreVendedor: r.NombreVendedor ?? string.Empty,
                CargoVendedor: r.CargoVendedor ?? string.Empty,
                Vendidos: (int)r.Vendidos,
                Cobrados: (int)r.Cobrados,
                NoCobrados: (int)r.NoCobrados,
                Anulados: (int)r.Anulados,
                CobrosPeriodosAnteriores: (int)r.CobrosPeriodosAnteriores
            ))
            .ToList();

        return resultados;
    }


    /// <summary>
    /// Extrae la zonificación del campo ID_JSON.
    /// 
    /// Estructura del JSON en sl_rp_metricas_ventas_ejecutivo.ID_JSON: {"zona": "14", "sucursal": "38", "agencia": "108"}
    /// Retorna: "14 - 38 - 108" (códigos de zona, sucursal y agencia)
    /// 
    /// Maneja diferentes variaciones de nombres de campos y JSON inválido
    /// </summary>
    private string ExtraerZonificacion(string? idJson)
    {
        if (string.IsNullOrWhiteSpace(idJson))
        {
            return string.Empty;
        }

        // Verificar que sea JSON válido (debe empezar con {)
        var trimmed = idJson.Trim();
        if (!trimmed.StartsWith("{", StringComparison.Ordinal))
        {
            return "JSON_INVALIDO";
        }

        try
        {
            using var doc = JsonDocument.Parse(idJson);
            var root = doc.RootElement;

            var partes = new List<string>();

            // Buscar zona (estructura real: {"zona": "14", "sucursal": "38", "agencia": "108"})
            string? zona = null;
            if (root.TryGetProperty("zona", out var z1))
            {
                if (z1.ValueKind == JsonValueKind.String)
                {
                    zona = z1.GetString();
                }
                else if (z1.ValueKind == JsonValueKind.Number)
                {
                    zona = z1.GetInt32().ToString();
                }
            }
            else if (root.TryGetProperty("Zona", out var z2))
            {
                if (z2.ValueKind == JsonValueKind.String)
                {
                    zona = z2.GetString();
                }
                else if (z2.ValueKind == JsonValueKind.Number)
                {
                    zona = z2.GetInt32().ToString();
                }
            }

            if (!string.IsNullOrWhiteSpace(zona))
            {
                partes.Add(zona);
            }

            // Buscar sucursal
            string? sucursal = null;
            if (root.TryGetProperty("sucursal", out var s1))
            {
                if (s1.ValueKind == JsonValueKind.String)
                {
                    sucursal = s1.GetString();
                }
                else if (s1.ValueKind == JsonValueKind.Number)
                {
                    sucursal = s1.GetInt32().ToString();
                }
            }
            else if (root.TryGetProperty("Sucursal", out var s2))
            {
                if (s2.ValueKind == JsonValueKind.String)
                {
                    sucursal = s2.GetString();
                }
                else if (s2.ValueKind == JsonValueKind.Number)
                {
                    sucursal = s2.GetInt32().ToString();
                }
            }

            if (!string.IsNullOrWhiteSpace(sucursal))
            {
                partes.Add(sucursal);
            }

            // Buscar agencia
            string? agencia = null;
            if (root.TryGetProperty("agencia", out var a1))
            {
                if (a1.ValueKind == JsonValueKind.String)
                {
                    agencia = a1.GetString();
                }
                else if (a1.ValueKind == JsonValueKind.Number)
                {
                    agencia = a1.GetInt32().ToString();
                }
            }
            else if (root.TryGetProperty("Agencia", out var a2))
            {
                if (a2.ValueKind == JsonValueKind.String)
                {
                    agencia = a2.GetString();
                }
                else if (a2.ValueKind == JsonValueKind.Number)
                {
                    agencia = a2.GetInt32().ToString();
                }
            }

            if (!string.IsNullOrWhiteSpace(agencia))
            {
                partes.Add(agencia);
            }

            // Si no se encontró ninguna parte, retornar indicador
            if (!partes.Any())
            {
                return "SIN_ZONIFICACION";
            }

            return string.Join(" - ", partes);
        }
        catch (JsonException)
        {
            // Si hay error al parsear el JSON, retornar indicador
            return "JSON_INVALIDO";
        }
        catch (Exception)
        {
            // Cualquier otro error
            return "JSON_INVALIDO";
        }
    }
}

