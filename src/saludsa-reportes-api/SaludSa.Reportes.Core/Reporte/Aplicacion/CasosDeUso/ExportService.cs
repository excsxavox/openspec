using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.Puertos;
using Reportes.Dominio.Entidades;

namespace Reportes.Aplicacion.CasosDeUso;

/// <summary>
/// Servicio principal para exportar reportes
/// Coordina la obtención de datos, creación del reporte y exportación al formato solicitado
/// </summary>
public class ExportService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ExportService> _logger;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly Dictionary<TipoReporte, Type> _providerTypes;

    public ExportService(
        IServiceProvider serviceProvider,
        IConfiguration configuration,
        ILogger<ExportService> logger)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        // Configurar opciones de JSON para coincidir con la configuración del API
        // (camelCase y enums como strings)
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Converters = { new JsonStringEnumConverter() }
        };

        // Registrar tipos de providers
        _providerTypes = new Dictionary<TipoReporte, Type>
        {
            { TipoReporte.Ventas, typeof(IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteVentasExportarRequest, Reportes.Aplicacion.DTOs.ReporteVentasItemDto>) },
            { TipoReporte.Totales, typeof(IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteTotalExportarRequest, Reportes.Aplicacion.DTOs.ReporteTotalItemDto>) }
        };
    }

    /// <summary>
    /// Exporta un reporte al formato especificado
    /// </summary>
    /// <typeparam name="TRequest">Tipo del request de filtros</typeparam>
    /// <typeparam name="TItem">Tipo de los items de datos</typeparam>
    /// <param name="tipoReporte">Tipo de reporte a exportar</param>
    /// <param name="request">Request de exportación</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Archivo en bytes</returns>
    public async Task<byte[]> ExportAsync<TRequest, TItem>(
        TipoReporte tipoReporte,
        ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Iniciando exportación de reporte {TipoReporte}", tipoReporte);

        try
        {
            // 1. Validar que existe un provider para este tipo de reporte
            if (!_providerTypes.ContainsKey(tipoReporte))
            {
                throw new NotSupportedException($"No existe un proveedor de datos configurado para el tipo de reporte '{tipoReporte}'");
            }

            // 2. Resolver el provider de datos
            var providerType = _providerTypes[tipoReporte];
            var provider = _serviceProvider.GetRequiredService(providerType) as IReporteDataProvider<TRequest, TItem>;
            
            if (provider == null)
            {
                throw new InvalidOperationException($"No se pudo resolver el proveedor de datos para {tipoReporte}");
            }

            // 3. Deserializar filtros
            var filtros = DeserializarFiltros<TRequest>(request.Filtros, tipoReporte);

            // 4. Obtener datos (sin paginación)
            var datos = await provider.ObtenerDatosAsync(filtros, cancellationToken);

            // 5. Obtener logo (si SponsorId está presente)
            byte[]? logo = null;
            if (!string.IsNullOrEmpty(request.SponsorId))
            {
                logo = await ObtenerLogoAsync(request.SponsorId);
            }

                   // 6. Extraer fechas del request
                   var fechaDesde = ExtraerFechaDesde(filtros);
                   var fechaHasta = ExtraerFechaHasta(filtros);

                   // 7. Crear IReporte
                   var reporte = CrearReporte(tipoReporte, request.NombreReporte, datos, logo, fechaDesde, fechaHasta);

                   // 8. Obtener estrategia de exportación
                   var strategyFactory = _serviceProvider.GetRequiredService<ExportStrategyFactory>();
                   var strategy = strategyFactory.Create(request.TipoExportacion);

                   // 9. Crear builder
                   var builder = _serviceProvider.GetRequiredService<IReporteBuilder>();

                   // 10. Construir documento
                   builder.AddHeader(reporte.Titulo, fechaDesde, fechaHasta);
            
            if (logo != null)
            {
                builder.AddLogo(logo);
            }

            // Siempre llamar AddTable (maneja el caso de lista vacía)
            builder.AddTable(datos, request.ColumnMappings);
            
            if (datos.Count == 0)
            {
                builder.AddMensajeSinDatos("No se encontraron registros para los filtros aplicados");
            }

            var archivoBytes = builder.Build();

            _logger.LogInformation(
                "Exportación completada: {NombreArchivo}, Registros: {Count}",
                request.NombreArchivo,
                datos.Count);

            return archivoBytes;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al exportar reporte {TipoReporte}: {Mensaje}", tipoReporte, ex.Message);
            throw;
        }
    }

    private TRequest DeserializarFiltros<TRequest>(System.Text.Json.JsonElement filtros, TipoReporte tipoReporte)
    {
        try
        {
            var request = JsonSerializer.Deserialize<TRequest>(filtros.GetRawText(), _jsonOptions);

            if (request == null)
            {
                throw new ArgumentException("Los filtros proporcionados no son válidos para el tipo de reporte solicitado");
            }

            return request;
        }
        catch (JsonException ex)
        {
            throw new ArgumentException("Los filtros proporcionados no son válidos para el tipo de reporte solicitado", ex);
        }
    }

    private async Task<byte[]?> ObtenerLogoAsync(string sponsorId)
    {
        try
        {
            var logoPath = _configuration["Exportacion:LogoPath"];
            if (string.IsNullOrEmpty(logoPath))
            {
                _logger.LogWarning("Ruta de logos no configurada en appsettings");
                return null;
            }

            var rutaCompleta = Path.Combine(logoPath, $"{sponsorId}.png");
            
            if (!File.Exists(rutaCompleta))
            {
                _logger.LogWarning("Logo no encontrado para SponsorId: {SponsorId} en ruta: {Ruta}", sponsorId, rutaCompleta);
                return null;
            }

            var logoBytes = await File.ReadAllBytesAsync(rutaCompleta);
            return logoBytes;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error al obtener logo para SponsorId: {SponsorId}", sponsorId);
            return null;
        }
    }

    private IReporte CrearReporte<TItem>(
        TipoReporte tipoReporte,
        string titulo,
        List<TItem> datos,
        byte[]? logo,
        DateTime? fechaDesde = null,
        DateTime? fechaHasta = null)
    {
        return tipoReporte switch
        {
            TipoReporte.Ventas => new ReporteVentas(
                titulo,
                datos.Cast<Reportes.Aplicacion.DTOs.ReporteVentasItemDto>().ToList(),
                logo,
                fechaDesde,
                fechaHasta),
            TipoReporte.Totales => new ReporteTotal(
                titulo,
                datos.Cast<Reportes.Aplicacion.DTOs.ReporteTotalItemDto>().ToList(),
                logo,
                fechaDesde,
                fechaHasta),
            _ => throw new NotSupportedException($"No se puede crear reporte para el tipo '{tipoReporte}'")
        };
    }

    private DateTime? ExtraerFechaDesde<TRequest>(TRequest filtros)
    {
        // Usar reflexión para obtener FechaDesde si existe
        var propiedad = typeof(TRequest).GetProperty("FechaDesde");
        if (propiedad != null)
        {
            var valor = propiedad.GetValue(filtros);
            
            // Si es string, convertir a DateTime usando Formato.StringToDateTime
            if (valor is string fechaStr)
            {
                return SaludSa.Compartido.Utilities.Fecha.Formato.StringToDateTime(fechaStr);
            }
            
            // Si es DateTime?, retornarlo directamente
            return valor as DateTime?;
        }
        return null;
    }

    private DateTime? ExtraerFechaHasta<TRequest>(TRequest filtros)
    {
        // Usar reflexión para obtener FechaHasta si existe
        var propiedad = typeof(TRequest).GetProperty("FechaHasta");
        if (propiedad != null)
        {
            var valor = propiedad.GetValue(filtros);
            
            // Si es string, convertir a DateTime usando Formato.StringToDateTime
            if (valor is string fechaStr)
            {
                return SaludSa.Compartido.Utilities.Fecha.Formato.StringToDateTime(fechaStr);
            }
            
            // Si es DateTime?, retornarlo directamente
            return valor as DateTime?;
        }
        return null;
    }
}

