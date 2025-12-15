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
/// Implementación del repositorio de ventas usando Entity Framework Core con Microsoft Fabric
/// </summary>
public class VentaRepositorio : IVentaRepositorio
{
    private readonly IFabricDbContextFactory<ReportesDbContext> _dbContextFactory;
    private readonly ILogger<VentaRepositorio> _logger;

    public VentaRepositorio(
        IFabricDbContextFactory<ReportesDbContext> dbContextFactory,
        ILogger<VentaRepositorio> logger)
    {
        _dbContextFactory = dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<ReporteVentasFiltrosDto> ObtenerFiltrosAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Obteniendo filtros para Reporte de Ventas");

            // Por ahora retornamos listas vacías, se implementará cuando se definan las tablas de filtros
            var sponsors = new List<SponsorFiltroDto>();
            var tiposProducto = new List<TipoProductoFiltroDto>();
            var productos = new List<ProductoFiltroDto>();
            var planes = new List<PlanFiltroDto>();
            var agencias = new List<AgenciaFiltroDto>();
            var ciudades = new List<CiudadFiltroDto>();
            var provincias = new List<ProvinciaFiltroDto>();

            _logger.LogInformation("Filtros obtenidos exitosamente");

            return new ReporteVentasFiltrosDto(
                Sponsors: sponsors,
                TiposProducto: tiposProducto,
                Productos: productos,
                Planes: planes,
                Agencias: agencias,
                Ciudades: ciudades,
                Provincias: provincias
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener filtros: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<(List<ReporteVentasItemDto> Datos, int TotalRegistros)> ConsultarVentasAsync(
        ReporteVentasConsultaRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Consultando ventas - Página: {Pagina}, Tamaño: {TamanoPagina}, FechaDesde: {FechaDesde}, FechaHasta: {FechaHasta}",
                pagina, tamanoPagina, request.FechaDesde, request.FechaHasta);

            // Convertir fechas string a DateTime
            var fechaDesde = Formato.StringToDateTime(request.FechaDesde) 
                ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.", nameof(request));
            var fechaHasta = Formato.StringToDateTime(request.FechaHasta) 
                ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.", nameof(request));

            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            // Construir consulta base con Entity Framework LINQ
            var query = context.DetalleVentas.AsQueryable();

            // Filtro de fechas (FechaHasta es exclusiva, se suma 1 día)
            var fechaHastaExclusiva = fechaHasta.AddDays(1);
            query = query.Where(dv => dv.CmpFechaVenta >= fechaDesde && dv.CmpFechaVenta < fechaHastaExclusiva);

            // Filtros opcionales
            if (request.Productos != null && request.Productos.Count > 0)
            {
                var productosValidos = request.Productos.Where(p => !string.IsNullOrWhiteSpace(p)).ToList();
                if (productosValidos.Count > 0)
                {
                    query = query.Where(dv => dv.Producto != null && productosValidos.Contains(dv.Producto));
                }
            }

            if (request.Planes != null && request.Planes.Count > 0)
            {
                var planesValidos = request.Planes.Where(p => !string.IsNullOrWhiteSpace(p)).ToList();
                if (planesValidos.Count > 0)
                {
                    query = query.Where(dv => dv.PlanProducto != null && planesValidos.Contains(dv.PlanProducto));
                }
            }

            if (request.Sponsors != null && request.Sponsors.Count > 0)
            {
                var sponsorsValidos = request.Sponsors.Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
                if (sponsorsValidos.Count > 0)
                {
                    query = query.Where(dv => dv.Sponsor != null && sponsorsValidos.Contains(dv.Sponsor));
                }
            }

            if (request.Vendedores != null && request.Vendedores.Count > 0)
            {
                var vendedoresValidos = request.Vendedores.Where(v => !string.IsNullOrWhiteSpace(v)).ToList();
                if (vendedoresValidos.Count > 0)
                {
                    query = query.Where(dv => dv.IdentificacionVendedor != null && vendedoresValidos.Contains(dv.IdentificacionVendedor));
                }
            }

            // Contar total antes de paginación
            var totalRegistros = await query.CountAsync(cancellationToken);

            // Aplicar ordenamiento y paginación
            var resultados = await query
                .OrderByDescending(dv => dv.CmpFechaVenta)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            // Mapear a DTO (solo los campos necesarios en el orden especificado)
            var datos = resultados.Select(r => new ReporteVentasItemDto(
                Sucursal: r.Sucursal,
                IdentificacionVendedor: r.IdentificacionVendedor,
                Vendedor: r.Vendedor,
                IdentificacionCliente: r.IdentificacionCliente,
                Cliente: r.Cliente,
                Certificado: r.Certificado,
                PrimerPago: r.PrimerPago, // Ya es string en la BD
                FormaPago: r.FormaPago,
                Cuenta: r.Cuenta,
                CmpFechaVenta: Formato.DateTimeToString(r.CmpFechaVenta),
                TipoVenta: r.TipoVenta,
                Estado: r.Estado,
                MontoPago: r.MontoPago,
                Producto: r.Producto
            )).ToList();

            _logger.LogInformation("Consulta completada. Registros encontrados: {Total}", totalRegistros);

            return (datos, totalRegistros);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar ventas: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<List<ReporteVentasItemDto>> ConsultarVentasParaExportarAsync(
        ReporteVentasExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Consultando ventas para exportar - FechaDesde: {FechaDesde}, FechaHasta: {FechaHasta}",
                request.FechaDesde, request.FechaHasta);

            // Convertir fechas string a DateTime
            var fechaDesde = Formato.StringToDateTime(request.FechaDesde) 
                ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.", nameof(request));
            var fechaHasta = Formato.StringToDateTime(request.FechaHasta) 
                ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.", nameof(request));

            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            // Construir consulta base con Entity Framework LINQ
            var query = context.DetalleVentas.AsQueryable();

            // Filtro de fechas (FechaHasta es exclusiva, se suma 1 día)
            var fechaHastaExclusiva = fechaHasta.AddDays(1);
            query = query.Where(dv => dv.CmpFechaVenta >= fechaDesde && dv.CmpFechaVenta < fechaHastaExclusiva);

            // Filtros opcionales
            if (request.Productos != null && request.Productos.Count > 0)
            {
                var productosValidos = request.Productos.Where(p => !string.IsNullOrWhiteSpace(p)).ToList();
                if (productosValidos.Count > 0)
                {
                    query = query.Where(dv => dv.Producto != null && productosValidos.Contains(dv.Producto));
                }
            }

            if (request.Planes != null && request.Planes.Count > 0)
            {
                var planesValidos = request.Planes.Where(p => !string.IsNullOrWhiteSpace(p)).ToList();
                if (planesValidos.Count > 0)
                {
                    query = query.Where(dv => dv.PlanProducto != null && planesValidos.Contains(dv.PlanProducto));
                }
            }

            if (request.Sponsors != null && request.Sponsors.Count > 0)
            {
                var sponsorsValidos = request.Sponsors.Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
                if (sponsorsValidos.Count > 0)
                {
                    query = query.Where(dv => dv.Sponsor != null && sponsorsValidos.Contains(dv.Sponsor));
                }
            }

            if (request.Vendedores != null && request.Vendedores.Count > 0)
            {
                var vendedoresValidos = request.Vendedores.Where(v => !string.IsNullOrWhiteSpace(v)).ToList();
                if (vendedoresValidos.Count > 0)
                {
                    query = query.Where(dv => dv.IdentificacionVendedor != null && vendedoresValidos.Contains(dv.IdentificacionVendedor));
                }
            }

            // Obtener todos los datos (sin paginación para exportación)
            var resultados = await query
                .OrderByDescending(dv => dv.CmpFechaVenta)
                .ToListAsync(cancellationToken);

            // Mapear a DTO (solo los campos necesarios en el orden especificado)
            var datos = resultados.Select(r => new ReporteVentasItemDto(
                Sucursal: r.Sucursal,
                IdentificacionVendedor: r.IdentificacionVendedor,
                Vendedor: r.Vendedor,
                IdentificacionCliente: r.IdentificacionCliente,
                Cliente: r.Cliente,
                Certificado: r.Certificado,
                PrimerPago: r.PrimerPago, // Ya es string en la BD
                FormaPago: r.FormaPago,
                Cuenta: r.Cuenta,
                CmpFechaVenta: Formato.DateTimeToString(r.CmpFechaVenta),
                TipoVenta: r.TipoVenta,
                Estado: r.Estado,
                MontoPago: r.MontoPago,
                Producto: r.Producto
            )).ToList();

            _logger.LogInformation("Consulta para exportar completada. Registros encontrados: {Total}", datos.Count);

            return datos;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar ventas para exportar: {Mensaje}", ex.Message);
            throw;
        }
    }

}
