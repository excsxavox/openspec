using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Entidades;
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
                "Consultando totales - Página: {Pagina}, Tamaño: {TamanoPagina}, FechaDesde: {FechaDesde}, FechaHasta: {FechaHasta}",
                pagina, tamanoPagina, request.FechaDesde, request.FechaHasta);

            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            // Convertir fechas string a DateTime
            var fechaDesde = Formato.StringToDateTime(request.FechaDesde) 
                ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.");
            var fechaHasta = Formato.StringToDateTime(request.FechaHasta) 
                ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");

            // Construir consulta con JOINs usando LINQ (sin proyección al DTO aún)
            var queryBase = from hechos in context.HechosContratos
                           join cliente in context.DimClientes 
                               on hechos.IdCliente equals cliente.IdCliente into clienteGroup
                           from cli in clienteGroup.DefaultIfEmpty()
                           join ejecutivo in context.DimEjecutivos 
                               on hechos.IdVendedor equals ejecutivo.IdVendedor into ejecutivoGroup
                           from eje in ejecutivoGroup.DefaultIfEmpty()
                           join agencia in context.DimAgencias 
                               on hechos.IdAgencia equals agencia.IdAgencia into agenciaGroup
                           from age in agenciaGroup.DefaultIfEmpty()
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
                           where hechos.CmpFechaVenta >= fechaDesde && hechos.CmpFechaVenta < fechaHasta.AddDays(1)
                           select new { hechos, cli, eje, age, pro, tit, pag, serv, dev };

            // Aplicar filtro de Sponsors (si se proporciona)
            if (request.Sponsors != null && request.Sponsors.Any())
            {
                var itemsValidos = request.Sponsors.Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
                if (itemsValidos.Any())
                {
                    queryBase = queryBase.Where(x => x.eje.CmpNickUsuario != null && itemsValidos.Contains(x.eje.CmpNickUsuario));
                }
            }

            // Aplicar filtro de GruposProducto (si se proporciona)
            if (request.GruposProducto != null && request.GruposProducto.Any())
            {
                var idsValidos = request.GruposProducto
                    .Where(g => !string.IsNullOrWhiteSpace(g) && short.TryParse(g, out _))
                    .Select(g => short.Parse(g))
                    .ToList();
                
                if (idsValidos.Any())
                {
                    queryBase = queryBase.Where(x => x.pro.IdGrupoProducto != null && idsValidos.Contains(x.pro.IdGrupoProducto.Value));
                }
            }

            // Contar total antes de paginación
            var totalRegistros = await queryBase.CountAsync(cancellationToken);

            // Aplicar ordenamiento ANTES de la proyección (ordenar por la fecha DateTime original)
            var queryOrdenada = queryBase
                .OrderByDescending(x => x.hechos.FechaVigencia ?? DateTime.MinValue);

            // Aplicar paginación
            var queryPaginada = queryOrdenada
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina);

            // Ahora proyectar al DTO
            var datos = await queryPaginada
                .Select(x => new ReporteTotalItemDto(
                    // Datos Identificación
                    x.cli.CmpTipoIdentificacion,
                    x.cli.CmpIdentificacion,
                    x.cli.CmpNombreCompleto,
                    x.hechos.CmpNCertificado,
                    x.cli.Pais,
                    
                    // Datos Comerciales
                    x.age.NombreAgencia,
                    x.eje.CmpIdentificacionUsuario,
                    x.eje.CmpNickUsuario,
                    x.eje.CmpPerfil,
                    
                    // Métricas Financieras
                    x.pag.CuotasCobradas ?? 0,
                    x.pag.CuotasDevueltas ?? 0,
                    Formato.DateTimeToString(x.hechos.FechaVigencia),
                    Formato.DateToString(x.pag.FechaPrimerPago),
                    Formato.DateToString(x.pag.FechaUltimoPago),
                    
                    // Estados y Fechas
                    x.hechos.EstadoDescripcion,
                    x.serv.TotalCitas ?? 0,
                    x.serv.TotalQuejas ?? 0,
                    Formato.DateToString(x.hechos.FechaHasta),
                    Formato.DateTimeToString(x.hechos.CmpFechaCancelacion),
                    x.hechos.MotivoCancelacion,
                    
                    // Información Adicional
                    x.hechos.TipoVenta,
                    x.tit.TitularIdentificacion,
                    x.tit.TitularNombre,
                    x.pro.CmpProducto,
                    x.pro.CmpPlanProducto,
                    Formato.DateToString(x.pro.CmpFechaInicioVentas),
                    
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
            _logger.LogInformation("Consultando totales para exportar - FechaDesde: {FechaDesde}, FechaHasta: {FechaHasta}",
                request.FechaDesde, request.FechaHasta);

            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            // Convertir fechas string a DateTime
            var fechaDesde = Formato.StringToDateTime(request.FechaDesde) 
                ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.");
            var fechaHasta = Formato.StringToDateTime(request.FechaHasta) 
                ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");

            // Construir consulta con JOINs usando LINQ (sin proyección al DTO aún)
            var queryBase = from hechos in context.HechosContratos
                           join cliente in context.DimClientes 
                               on hechos.IdCliente equals cliente.IdCliente into clienteGroup
                           from cli in clienteGroup.DefaultIfEmpty()
                           join ejecutivo in context.DimEjecutivos 
                               on hechos.IdVendedor equals ejecutivo.IdVendedor into ejecutivoGroup
                           from eje in ejecutivoGroup.DefaultIfEmpty()
                           join agencia in context.DimAgencias 
                               on hechos.IdAgencia equals agencia.IdAgencia into agenciaGroup
                           from age in agenciaGroup.DefaultIfEmpty()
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
                           where hechos.CmpFechaVenta >= fechaDesde && hechos.CmpFechaVenta < fechaHasta.AddDays(1)
                           select new { hechos, cli, eje, age, pro, tit, pag, serv, dev };

            // Aplicar filtro de Sponsors (si se proporciona)
            if (request.Sponsors != null && request.Sponsors.Any())
            {
                var itemsValidos = request.Sponsors.Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
                if (itemsValidos.Any())
                {
                    queryBase = queryBase.Where(x => x.eje.CmpNickUsuario != null && itemsValidos.Contains(x.eje.CmpNickUsuario));
                }
            }

            // Aplicar filtro de GruposProducto (si se proporciona)
            if (request.GruposProducto != null && request.GruposProducto.Any())
            {
                var idsValidos = request.GruposProducto
                    .Where(g => !string.IsNullOrWhiteSpace(g) && short.TryParse(g, out _))
                    .Select(g => short.Parse(g))
                    .ToList();
                
                if (idsValidos.Any())
                {
                    queryBase = queryBase.Where(x => x.pro.IdGrupoProducto != null && idsValidos.Contains(x.pro.IdGrupoProducto.Value));
                }
            }

            // Aplicar ordenamiento ANTES de la proyección
            var queryOrdenada = queryBase
                .OrderByDescending(x => x.hechos.FechaVigencia ?? DateTime.MinValue);

            // Proyectar al DTO
            var datos = await queryOrdenada
                .Select(x => new ReporteTotalItemDto(
                    // Datos Identificación
                    x.cli.CmpTipoIdentificacion,
                    x.cli.CmpIdentificacion,
                    x.cli.CmpNombreCompleto,
                    x.hechos.CmpNCertificado,
                    x.cli.Pais,
                    
                    // Datos Comerciales
                    x.age.NombreAgencia,
                    x.eje.CmpIdentificacionUsuario,
                    x.eje.CmpNickUsuario,
                    x.eje.CmpPerfil,
                    
                    // Métricas Financieras
                    x.pag.CuotasCobradas ?? 0,
                    x.pag.CuotasDevueltas ?? 0,
                    Formato.DateTimeToString(x.hechos.FechaVigencia),
                    Formato.DateToString(x.pag.FechaPrimerPago),
                    Formato.DateToString(x.pag.FechaUltimoPago),
                    
                    // Estados y Fechas
                    x.hechos.EstadoDescripcion,
                    x.serv.TotalCitas ?? 0,
                    x.serv.TotalQuejas ?? 0,
                    Formato.DateToString(x.hechos.FechaHasta),
                    Formato.DateTimeToString(x.hechos.CmpFechaCancelacion),
                    x.hechos.MotivoCancelacion,
                    
                    // Información Adicional
                    x.hechos.TipoVenta,
                    x.tit.TitularIdentificacion,
                    x.tit.TitularNombre,
                    x.pro.CmpProducto,
                    x.pro.CmpPlanProducto,
                    Formato.DateToString(x.pro.CmpFechaInicioVentas),
                    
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
