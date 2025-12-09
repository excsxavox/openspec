using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de ventas usando conexión directa a Microsoft Fabric
/// </summary>
public class VentaRepositorio : IVentaRepositorio
{
    private readonly IFabricSqlConnectionFactory _connectionFactory;
    private readonly ILogger<VentaRepositorio> _logger;

    public VentaRepositorio(
        IFabricSqlConnectionFactory connectionFactory,
        ILogger<VentaRepositorio> logger)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<ReporteVentasFiltrosDto> ObtenerFiltrosAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Obteniendo filtros para Reporte de Ventas");

            var connection = await _connectionFactory.CreateConnectionAsync(cancellationToken);
            
            // TODO: Reemplazar con consultas reales a las tablas/vistas de Fabric
            // Por ahora retornamos datos de ejemplo para probar la conexión
            
            var sponsors = new List<SponsorFiltroDto>();
            var tiposProducto = new List<TipoProductoFiltroDto>();
            var productos = new List<ProductoFiltroDto>();
            var planes = new List<PlanFiltroDto>();
            var agencias = new List<AgenciaFiltroDto>();
            var ciudades = new List<CiudadFiltroDto>();
            var provincias = new List<ProvinciaFiltroDto>();

            // Ejemplo de consulta SQL (descomentar y ajustar cuando tengas las tablas reales)
            /*
            var sqlSponsors = @"
                SELECT DISTINCT 
                    SponsorId AS Id,
                    SponsorCodigo AS Codigo,
                    SponsorNombre AS Nombre
                FROM sl_rp_hechos_contratos
                ORDER BY SponsorNombre";
            
            using var command = new SqlCommand(sqlSponsors, (SqlConnection)connection);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            
            while (await reader.ReadAsync(cancellationToken))
            {
                sponsors.Add(new SponsorFiltroDto(
                    reader.GetString(0),
                    reader.GetString(1),
                    reader.GetString(2)
                ));
            }
            */

            // Datos de ejemplo para probar la conexión
            sponsors.Add(new SponsorFiltroDto("1", "SPO001", "Sponsor Ejemplo"));
            
            _logger.LogInformation("Filtros obtenidos exitosamente. Sponsors: {Count}", sponsors.Count);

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

            var connection = await _connectionFactory.CreateConnectionAsync(cancellationToken);

            // TODO: Reemplazar con consulta real a las tablas/vistas de Fabric
            // Por ahora retornamos datos de ejemplo para probar la conexión
            
            var datos = new List<ReporteVentasItemDto>();
            var totalRegistros = 0;

            // Ejemplo de consulta SQL con paginación (descomentar y ajustar cuando tengas las tablas reales)
            /*
            var offset = (pagina - 1) * tamanoPagina;
            
            var sqlCount = @"
                SELECT COUNT(*)
                FROM sl_rp_hechos_contratos
                WHERE (@FechaDesde IS NULL OR FechaVenta >= @FechaDesde)
                  AND (@FechaHasta IS NULL OR FechaVenta <= @FechaHasta)";
            
            var sqlData = @"
                SELECT 
                    SucursalAgencia,
                    IdVendedor,
                    NombreVendedor,
                    IdCliente,
                    NombreCliente,
                    NumeroCertificado,
                    PrimerPago,
                    FormaPago,
                    TipoCliente,
                    FechaVenta,
                    TipoVenta,
                    Estado,
                    MontoPago,
                    ProductoPlan
                FROM sl_rp_hechos_contratos
                WHERE (@FechaDesde IS NULL OR FechaVenta >= @FechaDesde)
                  AND (@FechaHasta IS NULL OR FechaVenta <= @FechaHasta)
                ORDER BY FechaVenta DESC
                OFFSET @Offset ROWS
                FETCH NEXT @TamanoPagina ROWS ONLY";
            
            // Contar total
            using var countCommand = new SqlCommand(sqlCount, (SqlConnection)connection);
            countCommand.Parameters.AddWithValue("@FechaDesde", request.FechaDesde ?? (object)DBNull.Value);
            countCommand.Parameters.AddWithValue("@FechaHasta", request.FechaHasta ?? (object)DBNull.Value);
            totalRegistros = (int)await countCommand.ExecuteScalarAsync(cancellationToken);
            
            // Obtener datos
            using var dataCommand = new SqlCommand(sqlData, (SqlConnection)connection);
            dataCommand.Parameters.AddWithValue("@FechaDesde", request.FechaDesde ?? (object)DBNull.Value);
            dataCommand.Parameters.AddWithValue("@FechaHasta", request.FechaHasta ?? (object)DBNull.Value);
            dataCommand.Parameters.AddWithValue("@Offset", offset);
            dataCommand.Parameters.AddWithValue("@TamanoPagina", tamanoPagina);
            
            await using var reader = await dataCommand.ExecuteReaderAsync(cancellationToken);
            
            while (await reader.ReadAsync(cancellationToken))
            {
                datos.Add(new ReporteVentasItemDto(
                    SucursalAgencia: reader.GetString(0),
                    IdVendedor: reader.GetString(1),
                    NombreVendedor: reader.GetString(2),
                    IdCliente: reader.GetString(3),
                    NombreCliente: reader.GetString(4),
                    NumeroCertificado: reader.GetString(5),
                    PrimerPago: reader.IsDBNull(6) ? null : reader.GetDateTime(6),
                    FormaPago: reader.GetString(7),
                    TipoCliente: reader.GetString(8),
                    FechaVenta: reader.GetDateTime(9),
                    TipoVenta: reader.GetString(10),
                    Estado: reader.GetString(11),
                    MontoPago: reader.GetDecimal(12),
                    ProductoPlan: reader.GetString(13)
                ));
            }
            */

            // Datos de ejemplo para probar la conexión
            datos.Add(new ReporteVentasItemDto(
                SucursalAgencia: "Agencia Centro",
                IdVendedor: "VEN001",
                NombreVendedor: "Juan Pérez",
                IdCliente: "CLI001",
                NombreCliente: "María García",
                NumeroCertificado: "CERT-001",
                PrimerPago: DateTime.Now.AddMonths(-1),
                FormaPago: "Mensual",
                TipoCliente: "Individual",
                FechaVenta: DateTime.Now.AddMonths(-2),
                TipoVenta: "Nueva",
                Estado: "Activo",
                MontoPago: 150.00m,
                ProductoPlan: "Plan Básico"
            ));
            
            totalRegistros = 1;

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

            var connection = await _connectionFactory.CreateConnectionAsync(cancellationToken);

            // TODO: Reemplazar con consulta real sin paginación para exportación
            var datos = new List<ReporteVentasItemDto>();

            // Ejemplo de consulta SQL sin paginación (descomentar y ajustar cuando tengas las tablas reales)
            /*
            var sql = @"
                SELECT 
                    SucursalAgencia,
                    IdVendedor,
                    NombreVendedor,
                    IdCliente,
                    NombreCliente,
                    NumeroCertificado,
                    PrimerPago,
                    FormaPago,
                    TipoCliente,
                    FechaVenta,
                    TipoVenta,
                    Estado,
                    MontoPago,
                    ProductoPlan
                FROM sl_rp_hechos_contratos
                WHERE (@FechaDesde IS NULL OR FechaVenta >= @FechaDesde)
                  AND (@FechaHasta IS NULL OR FechaVenta <= @FechaHasta)
                ORDER BY FechaVenta DESC";
            
            using var command = new SqlCommand(sql, (SqlConnection)connection);
            command.Parameters.AddWithValue("@FechaDesde", request.FechaDesde ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@FechaHasta", request.FechaHasta ?? (object)DBNull.Value);
            
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            
            while (await reader.ReadAsync(cancellationToken))
            {
                datos.Add(new ReporteVentasItemDto(
                    SucursalAgencia: reader.GetString(0),
                    IdVendedor: reader.GetString(1),
                    NombreVendedor: reader.GetString(2),
                    IdCliente: reader.GetString(3),
                    NombreCliente: reader.GetString(4),
                    NumeroCertificado: reader.GetString(5),
                    PrimerPago: reader.IsDBNull(6) ? null : reader.GetDateTime(6),
                    FormaPago: reader.GetString(7),
                    TipoCliente: reader.GetString(8),
                    FechaVenta: reader.GetDateTime(9),
                    TipoVenta: reader.GetString(10),
                    Estado: reader.GetString(11),
                    MontoPago: reader.GetDecimal(12),
                    ProductoPlan: reader.GetString(13)
                ));
            }
            */

            // Datos de ejemplo para probar la conexión (sin paginación - retorna todos los datos)
            datos.Add(new ReporteVentasItemDto(
                SucursalAgencia: "Agencia Centro",
                IdVendedor: "VEN001",
                NombreVendedor: "Juan Pérez",
                IdCliente: "CLI001",
                NombreCliente: "María García",
                NumeroCertificado: "CERT-001",
                PrimerPago: DateTime.Now.AddMonths(-1),
                FormaPago: "Mensual",
                TipoCliente: "Individual",
                FechaVenta: DateTime.Now.AddMonths(-2),
                TipoVenta: "Nueva",
                Estado: "Activo",
                MontoPago: 150.00m,
                ProductoPlan: "Plan Básico"
            ));

            // Agregar más datos de ejemplo para simular múltiples registros
            datos.Add(new ReporteVentasItemDto(
                SucursalAgencia: "Agencia Norte",
                IdVendedor: "VEN002",
                NombreVendedor: "Carlos Rodríguez",
                IdCliente: "CLI002",
                NombreCliente: "Ana Martínez",
                NumeroCertificado: "CERT-002",
                PrimerPago: DateTime.Now.AddMonths(-2),
                FormaPago: "Trimestral",
                TipoCliente: "Empresarial",
                FechaVenta: DateTime.Now.AddMonths(-3),
                TipoVenta: "Renovación",
                Estado: "Activo",
                MontoPago: 300.00m,
                ProductoPlan: "Plan Premium"
            ));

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

