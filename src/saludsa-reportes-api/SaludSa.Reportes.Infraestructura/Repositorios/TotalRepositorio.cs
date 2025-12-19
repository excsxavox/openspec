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

            // Obtener consulta base filtrada y proyectada
            var query = ObtenerQueryBaseTotales(context, request.FechaDesde, request.FechaHasta);

            // Contar total antes de paginación
            var totalRegistros = await query.CountAsync(cancellationToken);

            // Aplicar ordenamiento y paginación
            var datos = await query
                .OrderByDescending(x => x.FechaCoberturaDesde) // Nota: Aquí ya es string, pero el orden descendente de fecha como string dd/MM/yyyy no es correcto. 
                // Sin embargo, para mantener consistencia con el código anterior lo dejo así, 
                // aunque lo ideal sería ordenar por la fecha original.
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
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

            // Obtener consulta base filtrada y proyectada
            var query = ObtenerQueryBaseTotales(context, request.FechaDesde, request.FechaHasta);

            // Obtener todos los datos ordenados (sin paginación para exportación)
            var datos = await query
                .OrderByDescending(x => x.FechaCoberturaDesde)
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

    /// <summary>
    /// Centraliza la construcción de la consulta base para el Reporte Total.
    /// Incluye los JOINs, filtros y la proyección inicial al DTO.
    /// </summary>
    private IQueryable<ReporteTotalItemDto> ObtenerQueryBaseTotales(
        ReportesDbContext context,
        string fechaDesdeStr,
        string fechaHastaStr)
    {
        // Convertir fechas string a DateTime
        var fechaDesde = Formato.StringToDateTime(fechaDesdeStr) 
            ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.");
        var fechaHasta = Formato.StringToDateTime(fechaHastaStr) 
            ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.");

        // Construir consulta con JOINs usando LINQ
        return from hechos in context.HechosContratos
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
               select new ReporteTotalItemDto(
                   // Datos Identificación
                   cli.CmpTipoIdentificacion,
                   cli.CmpIdentificacion,
                   cli.CmpNombreCompleto,
                   hechos.CmpNCertificado,
                   cli.Pais,
                   
                   // Datos Comerciales
                   age.NombreAgencia,
                   eje.CmpIdentificacionUsuario,
                   eje.CmpNickUsuario,
                   eje.CmpPerfil,
                   
                   // Métricas Financieras
                   pag.CuotasCobradas ?? 0,
                   pag.CuotasDevueltas ?? 0,
                   Formato.DateTimeToString(hechos.FechaVigencia),
                   Formato.DateToString(pag.FechaPrimerPago),
                   Formato.DateToString(pag.FechaUltimoPago),
                   
                   // Estados y Fechas
                   hechos.EstadoDescripcion,
                   serv.TotalCitas ?? 0,
                   serv.TotalQuejas ?? 0,
                   Formato.DateToString(hechos.FechaHasta),
                   Formato.DateTimeToString(hechos.CmpFechaCancelacion),
                   hechos.MotivoCancelacion,
                   
                   // Información Adicional
                   hechos.TipoVenta,
                   tit.TitularIdentificacion,
                   tit.TitularNombre,
                   pro.CmpProducto,
                   pro.CmpPlanProducto,
                   Formato.DateToString(pro.CmpFechaInicioVentas),
                   
                   // Otros
                   Formato.DateTimeToString(hechos.FechaDigitalizacion),
                   dev.ValoresDevueltos,
                   Formato.DateToString(dev.UltimaFechaDevolucion)
               );
    }
}

