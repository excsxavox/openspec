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

            // Convertir fechas string a DateTime para la consulta SQL
            var fechaDesde = Formato.StringToDateTime(request.FechaDesde) 
                ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.", nameof(request));
            var fechaHasta = Formato.StringToDateTime(request.FechaHasta) 
                ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.", nameof(request));

            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var offset = (pagina - 1) * tamanoPagina;

            // Construir condiciones WHERE dinámicamente para filtros opcionales
            var condicionesWhere = ConstruirCondicionesWhere(
                request.Productos,
                request.Planes,
                request.Sponsors,
                request.Vendedores);

            // Construir SQL con filtros opcionales
            var sqlCount = $@"
                SELECT COUNT(*)
                FROM sl_rp_detalle_ventas DV
                WHERE TRY_CAST(DV.CMP_FECHA_VENTA AS DATETIME) >= {{0}} 
                  AND TRY_CAST(DV.CMP_FECHA_VENTA AS DATETIME) < {{1}}
                  {condicionesWhere}";

            var sqlData = $@"
                SELECT 
                    CAST(DV.SUCURSAL AS VARCHAR(50)) AS SUCURSAL,
                    CAST(DV.IDENTIFICACION_VENDEDOR AS VARCHAR(50)) AS IDENTIFICACION_VENDEDOR,
                    DV.VENDEDOR,
                    CAST(DV.IDENTIFICACION_CLIENTE AS VARCHAR(50)) AS IDENTIFICACION_CLIENTE,
                    DV.CLIENTE,
                    DV.CERTIFICADO,
                    TRY_CAST(DV.PRIMER_PAGO AS DATETIME) AS PRIMER_PAGO,
                    DV.FORMA_PAGO,
                    CAST(DV.CUENTA AS VARCHAR(50)) AS CUENTA,
                    TRY_CAST(DV.CMP_FECHA_VENTA AS DATETIME) AS CMP_FECHA_VENTA,
                    DV.TIPO_VENTA,
                    DV.ESTADO,
                    DV.MONTO_PAGO,
                    DV.PRODUCTO
                FROM sl_rp_detalle_ventas DV
                WHERE TRY_CAST(DV.CMP_FECHA_VENTA AS DATETIME) >= {{0}} 
                  AND TRY_CAST(DV.CMP_FECHA_VENTA AS DATETIME) < {{1}}
                  {condicionesWhere}
                ORDER BY TRY_CAST(DV.CMP_FECHA_VENTA AS DATETIME) DESC
                OFFSET {{2}} ROWS
                FETCH NEXT {{3}} ROWS ONLY";

            // Obtener parámetros para las fechas (FechaHasta es exclusiva, se suma 1 día)
            var fechaHastaExclusiva = fechaHasta.AddDays(1);

            // Contar total
            var totalRegistros = await context.Database
                .SqlQueryRaw<int>(sqlCount, fechaDesde, fechaHastaExclusiva)
                .FirstOrDefaultAsync(cancellationToken);

            // Obtener datos
            var resultados = await context.DetalleVentasConsulta
                .FromSqlRaw(sqlData, fechaDesde, fechaHastaExclusiva, offset, tamanoPagina)
                .ToListAsync(cancellationToken);

            // Mapear a DTO (solo los campos necesarios en el orden especificado)
            var datos = resultados.Select(r => new ReporteVentasItemDto(
                Sucursal: r.Sucursal,
                IdentificacionVendedor: r.IdentificacionVendedor,
                Vendedor: r.Vendedor,
                IdentificacionCliente: r.IdentificacionCliente,
                Cliente: r.Cliente,
                Certificado: r.Certificado,
                PrimerPago: Formato.DateTimeToString(r.PrimerPago),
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

            // Convertir fechas string a DateTime para la consulta SQL
            var fechaDesde = Formato.StringToDateTime(request.FechaDesde) 
                ?? throw new ArgumentException("El campo 'FechaDesde' no pudo ser convertido a fecha válida.", nameof(request));
            var fechaHasta = Formato.StringToDateTime(request.FechaHasta) 
                ?? throw new ArgumentException("El campo 'FechaHasta' no pudo ser convertido a fecha válida.", nameof(request));

            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            // Construir condiciones WHERE dinámicamente para filtros opcionales
            var condicionesWhere = ConstruirCondicionesWhere(
                request.Productos,
                request.Planes,
                request.Sponsors,
                request.Vendedores);

            var sql = $@"
                SELECT 
                    CAST(DV.SUCURSAL AS VARCHAR(50)) AS SUCURSAL,
                    CAST(DV.IDENTIFICACION_VENDEDOR AS VARCHAR(50)) AS IDENTIFICACION_VENDEDOR,
                    DV.VENDEDOR,
                    CAST(DV.IDENTIFICACION_CLIENTE AS VARCHAR(50)) AS IDENTIFICACION_CLIENTE,
                    DV.CLIENTE,
                    DV.CERTIFICADO,
                    TRY_CAST(DV.PRIMER_PAGO AS DATETIME) AS PRIMER_PAGO,
                    DV.FORMA_PAGO,
                    CAST(DV.CUENTA AS VARCHAR(50)) AS CUENTA,
                    TRY_CAST(DV.CMP_FECHA_VENTA AS DATETIME) AS CMP_FECHA_VENTA,
                    DV.TIPO_VENTA,
                    DV.ESTADO,
                    DV.MONTO_PAGO,
                    DV.PRODUCTO
                FROM sl_rp_detalle_ventas DV
                WHERE TRY_CAST(DV.CMP_FECHA_VENTA AS DATETIME) >= {{0}} 
                  AND TRY_CAST(DV.CMP_FECHA_VENTA AS DATETIME) < {{1}}
                  {condicionesWhere}
                ORDER BY TRY_CAST(DV.CMP_FECHA_VENTA AS DATETIME) DESC";

            var fechaHastaExclusiva = fechaHasta.AddDays(1);

            var resultados = await context.DetalleVentasConsulta
                .FromSqlRaw(sql, fechaDesde, fechaHastaExclusiva)
                .ToListAsync(cancellationToken);

            // Mapear a DTO (solo los campos necesarios en el orden especificado)
            var datos = resultados.Select(r => new ReporteVentasItemDto(
                Sucursal: r.Sucursal,
                IdentificacionVendedor: r.IdentificacionVendedor,
                Vendedor: r.Vendedor,
                IdentificacionCliente: r.IdentificacionCliente,
                Cliente: r.Cliente,
                Certificado: r.Certificado,
                PrimerPago: Formato.DateTimeToString(r.PrimerPago),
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

    /// <summary>
    /// Construye las condiciones WHERE para filtros opcionales de listas.
    /// Si la lista es null o vacía, no se aplica el filtro.
    /// Si tiene valores, se construye una condición IN con los valores escapados.
    /// </summary>
    private static string ConstruirCondicionesWhere(
        List<string>? productos,
        List<string>? planes,
        List<string>? sponsors,
        List<string>? vendedores)
    {
        var condiciones = new List<string>();

        // Filtro de productos
        if (productos != null && productos.Count > 0)
        {
            var valoresValidos = productos
                .Where(v => !string.IsNullOrWhiteSpace(v))
                .Select(v => $"'{v.Replace("'", "''")}'")
                .ToList();

            if (valoresValidos.Count > 0)
            {
                condiciones.Add($"AND DV.PRODUCTO IN ({string.Join(",", valoresValidos)})");
            }
        }

        // Filtro de planes
        if (planes != null && planes.Count > 0)
        {
            var valoresValidos = planes
                .Where(v => !string.IsNullOrWhiteSpace(v))
                .Select(v => $"'{v.Replace("'", "''")}'")
                .ToList();

            if (valoresValidos.Count > 0)
            {
                condiciones.Add($"AND DV.PLAN_PRODUCTO IN ({string.Join(",", valoresValidos)})");
            }
        }

        // Filtro de sponsors
        if (sponsors != null && sponsors.Count > 0)
        {
            var valoresValidos = sponsors
                .Where(v => !string.IsNullOrWhiteSpace(v))
                .Select(v => $"'{v.Replace("'", "''")}'")
                .ToList();

            if (valoresValidos.Count > 0)
            {
                condiciones.Add($"AND DV.SPONSOR IN ({string.Join(",", valoresValidos)})");
            }
        }

        // Filtro de vendedores
        if (vendedores != null && vendedores.Count > 0)
        {
            var valoresValidos = vendedores
                .Where(v => !string.IsNullOrWhiteSpace(v))
                .Select(v => $"'{v.Replace("'", "''")}'")
                .ToList();

            if (valoresValidos.Count > 0)
            {
                condiciones.Add($"AND DV.IDENTIFICACION_VENDEDOR IN ({string.Join(",", valoresValidos)})");
            }
        }

        return string.Join(" ", condiciones);
    }
}
