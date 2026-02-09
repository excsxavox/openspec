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

    /// <summary>
    /// Inicializa el servicio con el proveedor de servicios, configuración y logger.
    /// </summary>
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
            Converters = { new JsonStringEnumConverter() },
            AllowTrailingCommas = true,
            ReadCommentHandling = JsonCommentHandling.Skip
        };

        // Registrar tipos de providers
        _providerTypes = new Dictionary<TipoReporte, Type>
        {
            { TipoReporte.Ventas, typeof(IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteVentasExportarRequest, Reportes.Aplicacion.DTOs.ReporteVentasItemDto>) },
            { TipoReporte.Totales, typeof(IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteTotalExportarRequest, Reportes.Aplicacion.DTOs.ReporteTotalItemDto>) },
            { TipoReporte.Cancelaciones, typeof(IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteCancelacionesExportarRequest, Reportes.Aplicacion.DTOs.ReporteCancelacionesItemDto>) },
            { TipoReporte.VentasDesempeno, typeof(IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteVentasDesempenoExportarRequest, Reportes.Aplicacion.DTOs.ReporteVentasDesempenoItemDto>) },
            { TipoReporte.CuotasCobradas, typeof(IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteCuotasCobradasExportarRequest, Reportes.Aplicacion.DTOs.ReporteCuotasCobradasItemDto>) },
            // Alertas
            { TipoReporte.AlertasReventas, typeof(IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteAlertasReventasExportarRequest, Reportes.Aplicacion.DTOs.ReporteAlertasReventasItemDto>) },
            { TipoReporte.AlertasCancelacionesCuota01, typeof(IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteAlertasCancelacionesCuota01ExportarRequest, Reportes.Aplicacion.DTOs.ReporteAlertasCancelacionesCuota01ItemDto>) },
            { TipoReporte.AlertasCancelacionesVendedor, typeof(IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteAlertasCancelacionesVendedorExportarRequest, Reportes.Aplicacion.DTOs.ReporteAlertasCancelacionesVendedorItemDto>) },
            { TipoReporte.AlertasDevoluciones, typeof(IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteAlertasDevolucionesExportarRequest, Reportes.Aplicacion.DTOs.ReporteAlertasDevolucionesItemDto>) },
            { TipoReporte.MovimientoAgencias, typeof(IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteMovimientoAgenciasExportarRequest, Reportes.Aplicacion.DTOs.ReporteMovimientoAgenciasItemDto>) },
            { TipoReporte.Siniestros, typeof(IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteSiniestrosExportarRequest, Reportes.Aplicacion.DTOs.ReporteSiniestrosItemDto>) }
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
    /// <returns>Archivo en bytes y cantidad de registros exportados (para auditoría)</returns>
    public async Task<(byte[] ArchivoBytes, int CantidadRegistros)> ExportAsync<TRequest, TItem>(
        TipoReporte tipoReporte,
        ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (!_providerTypes.TryGetValue(tipoReporte, out _))
            {
                throw new NotSupportedException($"No existe un proveedor de datos configurado para el tipo de reporte '{tipoReporte}'");
            }

            var providerType = _providerTypes[tipoReporte];
            var provider = _serviceProvider.GetRequiredService(providerType) as IReporteDataProvider<TRequest, TItem>;
            
            if (provider == null)
            {
                throw new InvalidOperationException($"No se pudo resolver el proveedor de datos para {tipoReporte}");
            }

            var filtros = DeserializarFiltros<TRequest>(request.Filtros, tipoReporte);

            var datos = await provider.ObtenerDatosAsync(filtros, cancellationToken);

            byte[]? logo = null;
            string? nombreSponsor = null;
            
            // Obtener sponsorId: primero del request, luego desde los filtros (igual que en consulta)
            var sponsorId = request.SponsorId;
            if (string.IsNullOrEmpty(sponsorId))
            {
                sponsorId = ExtraerSponsorIdDesdeFiltros(filtros);
            }
            
            // Obtener logo solo si hay sponsorId
            if (!string.IsNullOrEmpty(sponsorId))
            {
                var datosSponsorServicio = _serviceProvider.GetRequiredService<IObtenerDatosSponsorParaReporteServicio>();
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    _logger.LogInformation(
                        "[Logo] Exportación: SponsorId={SponsorId}",
                        sponsorId);
                }

                (nombreSponsor, logo) = await datosSponsorServicio.ObtenerNombreYLogoAsync(sponsorId, cancellationToken);
            }
            else
            {
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    _logger.LogInformation("[Logo] Exportación: No hay SponsorId disponible, no se obtendrá logo");
                }
            }

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "[Logo] Exportación: NombreSponsor={NombreSponsor}, LogoBytes={LogoLength}",
                    nombreSponsor ?? "(null)", logo?.Length ?? 0);
            }

            var fechaDesde = ExtraerFechaDesde(filtros);
            var fechaHasta = ExtraerFechaHasta(filtros);

            var reporte = CrearReporte(tipoReporte, request.NombreReporte, datos, logo, fechaDesde, fechaHasta);

            var strategyFactory = _serviceProvider.GetRequiredService<ExportStrategyFactory>();
            var strategy = strategyFactory.Create(request.TipoExportacion);

            var builder = _serviceProvider.GetRequiredService<IReporteBuilder>();

            builder.AddHeader(reporte.Titulo, fechaDesde, fechaHasta);

            if (logo != null)
            {
                if (_logger.IsEnabled(LogLevel.Information))
                    _logger.LogInformation("[Logo] Exportación: llamando AddLogo con {Length} bytes", logo.Length);
                builder.AddLogo(logo);
            }
            else
            {
                _logger.LogWarning("[Logo] Exportación: logo es null, no se agregará imagen al reporte");
            }

            if (!string.IsNullOrEmpty(nombreSponsor))
            {
                builder.AddSponsorNombre(nombreSponsor);
            }

            builder.AddTable(datos, request.ColumnMappings);
            
            if (datos.Count == 0)
            {
                builder.AddMensajeSinDatos("No se encontraron registros para los filtros aplicados");
            }

            var archivoBytes = builder.Build();

            return (archivoBytes, datos.Count);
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
            TipoReporte.Cancelaciones => new ReporteCancelaciones(
                titulo,
                datos.Cast<Reportes.Aplicacion.DTOs.ReporteCancelacionesItemDto>().ToList(),
                logo,
                fechaDesde,
                fechaHasta),
            TipoReporte.VentasDesempeno => new ReporteVentasDesempeno(
                titulo,
                datos.Cast<Reportes.Aplicacion.DTOs.ReporteVentasDesempenoItemDto>().ToList(),
                logo,
                fechaDesde,
                fechaHasta),
            TipoReporte.CuotasCobradas => new ReporteCuotasCobradas(
                titulo,
                datos.Cast<Reportes.Aplicacion.DTOs.ReporteCuotasCobradasItemDto>().ToList(),
                logo,
                fechaDesde,
                fechaHasta),
            TipoReporte.AlertasReventas => new ReporteAlertasReventas(
                titulo,
                datos.Cast<Reportes.Aplicacion.DTOs.ReporteAlertasReventasItemDto>().ToList(),
                logo,
                fechaDesde,
                fechaHasta),
            TipoReporte.AlertasCancelacionesCuota01 => new ReporteAlertasCancelacionesCuota01(
                titulo,
                datos.Cast<Reportes.Aplicacion.DTOs.ReporteAlertasCancelacionesCuota01ItemDto>().ToList(),
                logo,
                fechaDesde,
                fechaHasta),
            TipoReporte.AlertasCancelacionesVendedor => new ReporteAlertasCancelacionesVendedor(
                titulo,
                datos.Cast<Reportes.Aplicacion.DTOs.ReporteAlertasCancelacionesVendedorItemDto>().ToList(),
                logo,
                fechaDesde,
                fechaHasta),
            TipoReporte.AlertasDevoluciones => new ReporteAlertasDevoluciones(
                titulo,
                datos.Cast<Reportes.Aplicacion.DTOs.ReporteAlertasDevolucionesItemDto>().ToList(),
                logo,
                fechaDesde,
                fechaHasta),
            TipoReporte.MovimientoAgencias => new ReporteMovimientoAgencias(
                titulo,
                datos.Cast<Reportes.Aplicacion.DTOs.ReporteMovimientoAgenciasItemDto>().ToList(),
                logo,
                fechaDesde,
                fechaHasta),
            TipoReporte.Siniestros => new ReporteSiniestros(
                titulo,
                datos.Cast<Reportes.Aplicacion.DTOs.ReporteSiniestrosItemDto>().ToList(),
                logo,
                fechaDesde,
                fechaHasta),
            _ => throw new NotSupportedException($"No se puede crear reporte para el tipo '{tipoReporte}'")
        };
    }

    private DateTime? ExtraerFechaDesde<TRequest>(TRequest filtros)
    {
        var propiedad = typeof(TRequest).GetProperty("FechaDesde");
        if (propiedad != null)
        {
            var valor = propiedad.GetValue(filtros);
            
            if (valor is string fechaStr)
            {
                return SaludSa.Compartido.Utilities.Fecha.Formato.StringToDateTime(fechaStr);
            }
            
            return valor as DateTime?;
        }
        return null;
    }

    private DateTime? ExtraerFechaHasta<TRequest>(TRequest filtros)
    {
        var propiedad = typeof(TRequest).GetProperty("FechaHasta");
        if (propiedad != null)
        {
            var valor = propiedad.GetValue(filtros);
            
            if (valor is string fechaStr)
            {
                return SaludSa.Compartido.Utilities.Fecha.Formato.StringToDateTime(fechaStr);
            }
            
            return valor as DateTime?;
        }
        return null;
    }

    /// <summary>
    /// Extrae el sponsorId desde los filtros deserializados.
    /// Busca la propiedad "Sponsors" (lista) y toma el primer elemento, o "SponsorId" (string).
    /// </summary>
    private string? ExtraerSponsorIdDesdeFiltros<TRequest>(TRequest filtros)
    {
        // Buscar propiedad "Sponsors" (lista) y tomar el primer elemento
        var propiedadSponsors = typeof(TRequest).GetProperty("Sponsors");
        if (propiedadSponsors != null)
        {
            var valorSponsors = propiedadSponsors.GetValue(filtros);
            if (valorSponsors is List<string> sponsors && sponsors.Count > 0)
            {
                var primerSponsor = sponsors[0];
                if (!string.IsNullOrWhiteSpace(primerSponsor))
                {
                    return primerSponsor;
                }
            }
        }
        
        // Buscar propiedad "SponsorId" (string)
        var propiedadSponsorId = typeof(TRequest).GetProperty("SponsorId");
        if (propiedadSponsorId != null)
        {
            var valorSponsorId = propiedadSponsorId.GetValue(filtros);
            if (valorSponsorId is string sponsorId && !string.IsNullOrWhiteSpace(sponsorId))
            {
                return sponsorId;
            }
        }
        
        return null;
    }
}

