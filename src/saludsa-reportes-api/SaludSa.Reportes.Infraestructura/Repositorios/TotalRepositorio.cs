using AutoMapper;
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
/// Implementación del repositorio de totales usando Entity Framework Core con Microsoft Fabric
/// </summary>
public class TotalRepositorio : ITotalRepositorio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILogger<TotalRepositorio> _logger;
    private readonly IMapper _mapper;

    public TotalRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILogger<TotalRepositorio> logger,
        IMapper mapper)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    public async Task<(List<ReporteTotalItemDto> Datos, int TotalRegistros)> ConsultarTotalesAsync(
        ReporteTotalConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Consultando totales - Página: {Pagina}, Tamaño: {TamanoPagina}, FechaDesde: {FechaDesde}, FechaHasta: {FechaHasta}, TipoFecha: {TipoFecha}",
                pagina, tamanoPagina, request.FechaDesde, request.FechaHasta, request.TipoFecha);

            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            // Convertir fechas string a DateTime
            var fechaDesde = Formato.StringToDateTime(request.FechaDesde) 
                ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.");
            var fechaHasta = Formato.StringToDateTime(request.FechaHasta) 
                ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");
            var fechaHastaExclusiva = fechaHasta.AddDays(1);

            // Construir consulta con JOINs usando LINQ
            var queryBase = from hechos in context.HechosContratos.AsNoTracking()
                           join cliente in context.DimClientes 
                               on hechos.IdCliente equals cliente.IdCliente into clienteGroup
                           from cli in clienteGroup.DefaultIfEmpty()
                           join ejecutivo in context.DimEjecutivos 
                               on hechos.IdVendedor equals ejecutivo.IdVendedor into ejecutivoGroup
                           from eje in ejecutivoGroup.DefaultIfEmpty()
                           join producto in context.DimProductos 
                               on new { hechos.IdProducto, hechos.IdPlanProducto } 
                               equals new { IdProducto = producto.IdProducto, IdPlanProducto = producto.IdPlanProducto } 
                               into productoGroup
                           from pro in productoGroup.DefaultIfEmpty()
                           join titular in context.DimTitulares 
                               on hechos.IdClientePlanProducto equals titular.IdClientePlanProducto into titularGroup
                           from tit in titularGroup.DefaultIfEmpty()
                           join pagos in context.MetricasPagos 
                               on hechos.IdClientePlanProducto equals pagos.IdClientePlanProducto into pagosGroup
                           from pag in pagosGroup.DefaultIfEmpty()
                           join servicio in context.MetricasServicio 
                               on hechos.IdClientePlanProducto equals servicio.IdClientePlanProducto into servicioGroup
                           from serv in servicioGroup.DefaultIfEmpty()
                           join devolucion in context.MetricasDevolucion 
                               on hechos.IdClientePlanProducto equals devolucion.IdClientePlanProducto into devolucionGroup
                           from dev in devolucionGroup.DefaultIfEmpty()
                           select new { hechos, cli, eje, pro, tit, pag, serv, dev };

            // Aplicar filtro de fecha según TipoFecha
            if (request.TipoFecha == TipoFecha.FechaVenta)
            {
                queryBase = queryBase.Where(x => x.hechos.CmpFechaVenta >= fechaDesde && x.hechos.CmpFechaVenta < fechaHastaExclusiva);
            }
            else if (request.TipoFecha == TipoFecha.FechaCobro)
            {
                queryBase = queryBase.Where(x => x.pag.FechaRealPrimerPago >= fechaDesde && x.pag.FechaRealPrimerPago < fechaHastaExclusiva);
            }

            // Aplicar filtro de Productos (si se proporciona)
            if (request.Productos != null && request.Productos.Any())
            {
                var idsValidos = request.Productos
                    .Where(p => !string.IsNullOrWhiteSpace(p) && int.TryParse(p, out _))
                    .Select(p => int.Parse(p))
                    .ToList();
                
                if (idsValidos.Any())
                {
                    queryBase = queryBase.Where(x => x.hechos.IdProducto != null && idsValidos.Contains(x.hechos.IdProducto.Value));
                }
            }

            // Aplicar filtro de Planes (si se proporciona)
            if (request.Planes != null && request.Planes.Any())
            {
                var idsValidos = request.Planes
                    .Where(p => !string.IsNullOrWhiteSpace(p) && int.TryParse(p, out _))
                    .Select(p => int.Parse(p))
                    .ToList();
                
                if (idsValidos.Any())
                {
                    queryBase = queryBase.Where(x => x.hechos.IdPlanProducto != null && idsValidos.Contains(x.hechos.IdPlanProducto.Value));
                }
            }

            // Aplicar filtro de Sponsors por ID (si se proporciona)
            if (request.Sponsors != null && request.Sponsors.Any())
            {
                var idsValidos = request.Sponsors
                    .Where(s => !string.IsNullOrWhiteSpace(s) && int.TryParse(s, out _))
                    .Select(s => int.Parse(s))
                    .ToList();

                if (idsValidos.Any())
                {
                    queryBase = queryBase.Where(x => x.hechos.IdSponsor != null && idsValidos.Contains(x.hechos.IdSponsor.Value));
                }
            }

            // Aplicar filtro de Vendedores (si se proporciona)
            if (request.Vendedores != null && request.Vendedores.Any())
            {
                var idsValidos = request.Vendedores
                    .Where(v => !string.IsNullOrWhiteSpace(v) && short.TryParse(v, out _))
                    .Select(v => short.Parse(v))
                    .ToList();
                
                if (idsValidos.Any())
                {
                    queryBase = queryBase.Where(x => x.hechos.IdVendedor != null && idsValidos.Contains(x.hechos.IdVendedor.Value));
                }
            }

            // Aplicar filtros dinámicos para zonificación (ID_JSON)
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
                    queryBase = queryBase.Where(x => x.hechos.IdJson != null && EF.Functions.Like(x.hechos.IdJson, pattern));
                }
            }

            // Optimización: Contar total usando proyección mínima (solo clave única)
            // Esto evita traer todos los campos de todas las tablas en los JOINs, mejorando significativamente el performance
            var totalRegistros = await queryBase.CountOptimizadoConClaveAsync(
                x => x.hechos.IdClientePlanProducto, 
                cancellationToken);

            // Aplicar ordenamiento ANTES de la proyección
            var queryOrdenada = queryBase
                .OrderByDescending(x => x.hechos.FechaCoberturaDesde ?? DateTime.MinValue);

            // Aplicar paginación
            var queryPaginada = queryOrdenada
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina);

            // Ahora proyectar al DTO
            var datos = await queryPaginada
                .Select(x => new ReporteTotalItemDto(
                    // Datos Identificación
                    x.cli.TipoIdentificacion,
                    x.cli.Identificacion,
                    x.cli.NombresApellidos,
                    x.hechos.NumeroCertificado,
                    x.cli.Nacionalidad,
                    
                    // Datos Comerciales
                    x.eje.CedulaEjecutivo,
                    x.eje.EjecutivoSponsor,
                    x.eje.CargoEjecutivo,
                    
                    // Métricas Financieras
                    x.pag.CuotasCobradas ?? 0,
                    x.pag.CuotasDevueltas ?? 0,
                    Formato.DateToString(x.hechos.FechaCoberturaDesde),
                    Formato.DateToString(x.pag.FechaRealPrimerPago),
                    Formato.DateToString(x.pag.FechaRealUltimoPago),
                    
                    // Estados y Fechas
                    x.hechos.Estado,
                    x.serv.Citas ?? 0,
                    x.serv.Quejas ?? 0,
                    Formato.DateToString(x.hechos.FechaCoberturaHasta),
                    Formato.DateToString(x.hechos.FechaCancelacion),
                    x.hechos.MotivoCancelacion,
                    
                    // Información Adicional
                    x.hechos.TipoVenta,
                    x.tit.CedulaTitularPagador,
                    x.tit.TitularPagador,
                    x.pro.Producto,
                    x.pro.PlanProducto,
                    Formato.DateToString(x.pro.FechaActivacionPlan),
                    
                    // Otros
                    Formato.DateTimeToString(x.hechos.FechaDigitalizacion),
                    x.dev.ValoresDevueltos,
                    Formato.DateToString(x.dev.UltimaFechaDevolucion)
                ))
                .ToListAsync(cancellationToken);

            _logger.LogInformation("Consulta completada. Registros encontrados: {Total}", totalRegistros);

            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar totales: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<List<ReporteTotalItemDto>> ConsultarTotalesParaExportarAsync(
        ReporteTotalExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Consultando totales para exportar - FechaDesde: {FechaDesde}, FechaHasta: {FechaHasta}, TipoFecha: {TipoFecha}",
                request.FechaDesde, request.FechaHasta, request.TipoFecha);

            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            // Convertir fechas string a DateTime
            var fechaDesde = Formato.StringToDateTime(request.FechaDesde) 
                ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.");
            var fechaHasta = Formato.StringToDateTime(request.FechaHasta) 
                ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");
            var fechaHastaExclusiva = fechaHasta.AddDays(1);

            // Construir consulta con JOINs usando LINQ
            var queryBase = from hechos in context.HechosContratos.AsNoTracking()
                           join cliente in context.DimClientes 
                               on hechos.IdCliente equals cliente.IdCliente into clienteGroup
                           from cli in clienteGroup.DefaultIfEmpty()
                           join ejecutivo in context.DimEjecutivos 
                               on hechos.IdVendedor equals ejecutivo.IdVendedor into ejecutivoGroup
                           from eje in ejecutivoGroup.DefaultIfEmpty()
                           join producto in context.DimProductos 
                               on new { hechos.IdProducto, hechos.IdPlanProducto } 
                               equals new { IdProducto = producto.IdProducto, IdPlanProducto = producto.IdPlanProducto } 
                               into productoGroup
                           from pro in productoGroup.DefaultIfEmpty()
                           join titular in context.DimTitulares 
                               on hechos.IdClientePlanProducto equals titular.IdClientePlanProducto into titularGroup
                           from tit in titularGroup.DefaultIfEmpty()
                           join pagos in context.MetricasPagos 
                               on hechos.IdClientePlanProducto equals pagos.IdClientePlanProducto into pagosGroup
                           from pag in pagosGroup.DefaultIfEmpty()
                           join servicio in context.MetricasServicio 
                               on hechos.IdClientePlanProducto equals servicio.IdClientePlanProducto into servicioGroup
                           from serv in servicioGroup.DefaultIfEmpty()
                           join devolucion in context.MetricasDevolucion 
                               on hechos.IdClientePlanProducto equals devolucion.IdClientePlanProducto into devolucionGroup
                           from dev in devolucionGroup.DefaultIfEmpty()
                           select new { hechos, cli, eje, pro, tit, pag, serv, dev };

            // Aplicar filtro de fecha según TipoFecha
            if (request.TipoFecha == TipoFecha.FechaVenta)
            {
                queryBase = queryBase.Where(x => x.hechos.CmpFechaVenta >= fechaDesde && x.hechos.CmpFechaVenta < fechaHastaExclusiva);
            }
            else if (request.TipoFecha == TipoFecha.FechaCobro)
            {
                queryBase = queryBase.Where(x => x.pag.FechaRealPrimerPago >= fechaDesde && x.pag.FechaRealPrimerPago < fechaHastaExclusiva);
            }

            // Aplicar filtro de Productos (si se proporciona)
            if (request.Productos != null && request.Productos.Any())
            {
                var idsValidos = request.Productos
                    .Where(p => !string.IsNullOrWhiteSpace(p) && int.TryParse(p, out _))
                    .Select(p => int.Parse(p))
                    .ToList();
                
                if (idsValidos.Any())
                {
                    queryBase = queryBase.Where(x => x.hechos.IdProducto != null && idsValidos.Contains(x.hechos.IdProducto.Value));
                }
            }

            // Aplicar filtro de Planes (si se proporciona)
            if (request.Planes != null && request.Planes.Any())
            {
                var idsValidos = request.Planes
                    .Where(p => !string.IsNullOrWhiteSpace(p) && int.TryParse(p, out _))
                    .Select(p => int.Parse(p))
                    .ToList();
                
                if (idsValidos.Any())
                {
                    queryBase = queryBase.Where(x => x.hechos.IdPlanProducto != null && idsValidos.Contains(x.hechos.IdPlanProducto.Value));
                }
            }

            // Aplicar filtro de Sponsors por ID (si se proporciona)
            if (request.Sponsors != null && request.Sponsors.Any())
            {
                var idsValidos = request.Sponsors
                    .Where(s => !string.IsNullOrWhiteSpace(s) && int.TryParse(s, out _))
                    .Select(s => int.Parse(s))
                    .ToList();

                if (idsValidos.Any())
                {
                    queryBase = queryBase.Where(x => x.hechos.IdSponsor != null && idsValidos.Contains(x.hechos.IdSponsor.Value));
                }
            }

            // Aplicar filtro de Vendedores (si se proporciona)
            if (request.Vendedores != null && request.Vendedores.Any())
            {
                var idsValidos = request.Vendedores
                    .Where(v => !string.IsNullOrWhiteSpace(v) && short.TryParse(v, out _))
                    .Select(v => short.Parse(v))
                    .ToList();
                
                if (idsValidos.Any())
                {
                    queryBase = queryBase.Where(x => x.hechos.IdVendedor != null && idsValidos.Contains(x.hechos.IdVendedor.Value));
                }
            }

            // Aplicar filtros dinámicos para zonificación (ID_JSON)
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
                    queryBase = queryBase.Where(x => x.hechos.IdJson != null && EF.Functions.Like(x.hechos.IdJson, pattern));
                }
            }

            // Aplicar ordenamiento ANTES de la proyección
            var queryOrdenada = queryBase
                .OrderByDescending(x => x.hechos.FechaCoberturaDesde ?? DateTime.MinValue);

            // Proyectar al DTO
            var datos = await queryOrdenada
                .Select(x => new ReporteTotalItemDto(
                    // Datos Identificación
                    x.cli.TipoIdentificacion,
                    x.cli.Identificacion,
                    x.cli.NombresApellidos,
                    x.hechos.NumeroCertificado,
                    x.cli.Nacionalidad,
                    
                    // Datos Comerciales
                    x.eje.CedulaEjecutivo,
                    x.eje.EjecutivoSponsor,
                    x.eje.CargoEjecutivo,
                    
                    // Métricas Financieras
                    x.pag.CuotasCobradas ?? 0,
                    x.pag.CuotasDevueltas ?? 0,
                    Formato.DateToString(x.hechos.FechaCoberturaDesde),
                    Formato.DateToString(x.pag.FechaRealPrimerPago),
                    Formato.DateToString(x.pag.FechaRealUltimoPago),
                    
                    // Estados y Fechas
                    x.hechos.Estado,
                    x.serv.Citas ?? 0,
                    x.serv.Quejas ?? 0,
                    Formato.DateToString(x.hechos.FechaCoberturaHasta),
                    Formato.DateToString(x.hechos.FechaCancelacion),
                    x.hechos.MotivoCancelacion,
                    
                    // Información Adicional
                    x.hechos.TipoVenta,
                    x.tit.CedulaTitularPagador,
                    x.tit.TitularPagador,
                    x.pro.Producto,
                    x.pro.PlanProducto,
                    Formato.DateToString(x.pro.FechaActivacionPlan),
                    
                    // Otros
                    Formato.DateTimeToString(x.hechos.FechaDigitalizacion),
                    x.dev.ValoresDevueltos,
                    Formato.DateToString(x.dev.UltimaFechaDevolucion)
                ))
                .ToListAsync(cancellationToken);

            _logger.LogInformation("Consulta para exportar completada. Registros encontrados: {Total}", datos.Count);

            return datos;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar totales para exportar: {Mensaje}", ex.Message);
            throw;
        }
    }
}
