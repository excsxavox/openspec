using System.Dynamic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.Puertos;
using Reportes.Aplicacion.Servicios;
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
        CancellationToken cancellationToken = default) where TRequest : class
    {
        try
        {
            var provider = ObtenerProveedorDatos<TRequest, TItem>(tipoReporte);
            var filtros = DeserializarFiltros<TRequest>(request.Filtros, tipoReporte);
            var datos = await provider.ObtenerDatosAsync(filtros, cancellationToken);

            var (nombreSponsor, logo) = await ObtenerDatosSponsor(request, filtros, cancellationToken);
            var fechaDesde = ExtraerFechaDesde(filtros);
            var fechaHasta = ExtraerFechaHasta(filtros);

            var archivoBytes = ConstruirReporteConBuilder(
                tipoReporte,
                request,
                datos,
                nombreSponsor,
                logo,
                fechaDesde,
                fechaHasta);

            return (archivoBytes, datos.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al exportar reporte {TipoReporte}: {Mensaje}", tipoReporte, ex.Message);
            
            // Relanzar la excepción con contexto adicional sobre el tipo de reporte
            throw new InvalidOperationException(
                $"Error al exportar el reporte de tipo '{tipoReporte}'. " +
                $"Ver logs para más detalles. Error original: {ex.Message}",
                ex);
        }
    }

    private IReporteDataProvider<TRequest, TItem> ObtenerProveedorDatos<TRequest, TItem>(TipoReporte tipoReporte)
    {
        if (!_providerTypes.TryGetValue(tipoReporte, out var providerType))
        {
            throw new NotSupportedException($"No existe un proveedor de datos configurado para el tipo de reporte '{tipoReporte}'");
        }

        var provider = _serviceProvider.GetRequiredService(providerType) as IReporteDataProvider<TRequest, TItem>;
        
        if (provider == null)
        {
            throw new InvalidOperationException($"No se pudo resolver el proveedor de datos para {tipoReporte}");
        }

        return provider;
    }

    private async Task<(string? NombreSponsor, byte[]? Logo)> ObtenerDatosSponsor<TRequest>(
        ExportarReporteRequest request,
        TRequest filtros,
        CancellationToken cancellationToken) where TRequest : class
    {
        var sponsorId = request.SponsorId;
        if (string.IsNullOrEmpty(sponsorId))
        {
            sponsorId = ExtraerSponsorIdDesdeFiltros(filtros);
        }

        if (string.IsNullOrEmpty(sponsorId))
        {
            return (null, null);
        }

        var datosSponsorServicio = _serviceProvider.GetRequiredService<IObtenerDatosSponsorParaReporteServicio>();
        return await datosSponsorServicio.ObtenerNombreYLogoAsync(sponsorId, cancellationToken);
    }

    private byte[] ConstruirReporteConBuilder<TItem>(
        TipoReporte tipoReporte,
        ExportarReporteRequest request,
        List<TItem> datos,
        string? nombreSponsor,
        byte[]? logo,
        DateTime? fechaDesde,
        DateTime? fechaHasta)
    {
        var reporte = CrearReporte(tipoReporte, request.NombreReporte, datos, logo, fechaDesde, fechaHasta);
        var strategyFactory = _serviceProvider.GetRequiredService<ExportStrategyFactory>();
        var strategy = strategyFactory.Create(request.TipoExportacion);
        var builder = _serviceProvider.GetRequiredService<IReporteBuilder>();

        builder.AddHeader(reporte.Titulo, fechaDesde, fechaHasta);

        if (logo != null)
        {
            builder.AddLogo(logo);
        }

        if (!string.IsNullOrEmpty(nombreSponsor))
        {
            builder.AddSponsorNombre(nombreSponsor);
        }

        // Extraer y establecer filtros de productos y zonificación para la fila 5
        var (productos, zonificacion) = ExtraerFiltrosProductosYZonificacion(request.Filtros);
        builder.SetFiltrosProductosYZonificacion(productos, zonificacion);

            // Procesar columnas dinámicas si el tipo de reporte lo requiere
            ProcesarYAgregarTabla(builder, tipoReporte, datos, request.ColumnMappings);
            
            if (datos.Count == 0)
            {
                builder.AddMensajeSinDatos("No se encontraron registros para los filtros aplicados");
            }

        return builder.Build();
    }

    /// <summary>
    /// Extrae los filtros aplicados del JsonElement y los convierte a un diccionario legible.
    /// Ignora campos que no son filtros (tipoExportacion, nombreReporte, etc.).
    /// </summary>
    private static Dictionary<string, string> ExtraerFiltrosAplicados(System.Text.Json.JsonElement filtros)
    {
        var resultado = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        
        // Campos que NO son filtros y deben ignorarse
        var camposIgnorar = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "tipoExportacion",
            "nombreReporte",
            "nombreArchivo",
            "sponsorId",
            "idcompania",
            "columnMappings"
        };

        if (filtros.ValueKind != System.Text.Json.JsonValueKind.Object)
        {
            return resultado;
        }

        foreach (var propiedad in filtros.EnumerateObject())
        {
            // Ignorar campos que no son filtros
            if (camposIgnorar.Contains(propiedad.Name))
            {
                continue;
            }

            var valor = ConvertirValorFiltroAString(propiedad.Value);
            
            // Solo agregar si el valor no está vacío
            if (!string.IsNullOrWhiteSpace(valor))
            {
                resultado[propiedad.Name] = valor;
            }
        }

        return resultado;
    }

    /// <summary>
    /// Convierte un JsonElement a string de manera legible para mostrar en el Excel.
    /// Maneja arrays, strings, números, booleanos, etc.
    /// </summary>
    private static string ConvertirValorFiltroAString(System.Text.Json.JsonElement elemento)
    {
        return elemento.ValueKind switch
        {
            System.Text.Json.JsonValueKind.String => elemento.GetString() ?? string.Empty,
            System.Text.Json.JsonValueKind.Number => elemento.GetRawText(),
            System.Text.Json.JsonValueKind.True => "Sí",
            System.Text.Json.JsonValueKind.False => "No",
            System.Text.Json.JsonValueKind.Array => ConvertirArrayAString(elemento),
            System.Text.Json.JsonValueKind.Null => string.Empty,
            _ => elemento.GetRawText()
        };
    }

    /// <summary>
    /// Convierte un array JSON a string separado por comas.
    /// </summary>
    private static string ConvertirArrayAString(System.Text.Json.JsonElement arrayElement)
    {
        if (arrayElement.GetArrayLength() == 0)
        {
            return string.Empty;
        }

        var valores = new List<string>();
        foreach (var item in arrayElement.EnumerateArray())
        {
            var valor = item.ValueKind switch
            {
                System.Text.Json.JsonValueKind.String => item.GetString(),
                System.Text.Json.JsonValueKind.Number => item.GetRawText(),
                System.Text.Json.JsonValueKind.True => "Sí",
                System.Text.Json.JsonValueKind.False => "No",
                _ => item.GetRawText()
            };

            if (!string.IsNullOrWhiteSpace(valor))
            {
                valores.Add(valor);
            }
        }

        return string.Join(", ", valores);
    }

    /// <summary>
    /// Extrae los filtros de productos y zonificación del JsonElement.
    /// Si no vienen valores, retorna null para que se muestre "Todos".
    /// </summary>
    private static (string? productos, string? zonificacion) ExtraerFiltrosProductosYZonificacion(System.Text.Json.JsonElement filtros)
    {
        string? productos = null;
        string? zonificacion = null;

        if (filtros.ValueKind != System.Text.Json.JsonValueKind.Object)
        {
            return (productos, zonificacion);
        }

        // Extraer Productos (puede venir como "productos", "Productos", o en FiltrosDinamicos)
        if (filtros.TryGetProperty("productos", out var productosElement) && productosElement.ValueKind != System.Text.Json.JsonValueKind.Null)
        {
            productos = ConvertirValorFiltroAString(productosElement);
            if (string.IsNullOrWhiteSpace(productos))
            {
                productos = null;
            }
        }
        else if (filtros.TryGetProperty("Productos", out var productosMayuscula) && productosMayuscula.ValueKind != System.Text.Json.JsonValueKind.Null)
        {
            productos = ConvertirValorFiltroAString(productosMayuscula);
            if (string.IsNullOrWhiteSpace(productos))
            {
                productos = null;
            }
        }

        // Extraer Zonificación (puede venir como "zonificaciones", "Zonificaciones", "zonificacion", "Zonificacion", o en FiltrosDinamicos)
        if (filtros.TryGetProperty("zonificaciones", out var zonificacionesElement) && zonificacionesElement.ValueKind != System.Text.Json.JsonValueKind.Null)
        {
            zonificacion = ConvertirValorFiltroAString(zonificacionesElement);
            if (string.IsNullOrWhiteSpace(zonificacion))
            {
                zonificacion = null;
            }
        }
        else if (filtros.TryGetProperty("Zonificaciones", out var zonificacionesMayuscula) && zonificacionesMayuscula.ValueKind != System.Text.Json.JsonValueKind.Null)
        {
            zonificacion = ConvertirValorFiltroAString(zonificacionesMayuscula);
            if (string.IsNullOrWhiteSpace(zonificacion))
            {
                zonificacion = null;
            }
        }
        else if (filtros.TryGetProperty("zonificacion", out var zonificacionElement) && zonificacionElement.ValueKind != System.Text.Json.JsonValueKind.Null)
        {
            zonificacion = ConvertirValorFiltroAString(zonificacionElement);
            if (string.IsNullOrWhiteSpace(zonificacion))
            {
                zonificacion = null;
            }
        }
        else if (filtros.TryGetProperty("Zonificacion", out var zonificacionMayuscula) && zonificacionMayuscula.ValueKind != System.Text.Json.JsonValueKind.Null)
        {
            zonificacion = ConvertirValorFiltroAString(zonificacionMayuscula);
            if (string.IsNullOrWhiteSpace(zonificacion))
            {
                zonificacion = null;
            }
        }

        // Buscar en FiltrosDinamicos si existe
        if (filtros.TryGetProperty("filtrosDinamicos", out var filtrosDinamicos) && filtrosDinamicos.ValueKind == System.Text.Json.JsonValueKind.Object)
        {
            // Buscar cualquier propiedad que contenga "zonificacion" en su nombre
            foreach (var prop in filtrosDinamicos.EnumerateObject())
            {
                if (prop.Name.Contains("zonificacion", StringComparison.OrdinalIgnoreCase) && 
                    prop.Value.ValueKind != System.Text.Json.JsonValueKind.Null)
                {
                    zonificacion = ConvertirValorFiltroAString(prop.Value);
                    if (string.IsNullOrWhiteSpace(zonificacion))
                    {
                        zonificacion = null;
                    }
                    break;
                }
            }
        }

        return (productos, zonificacion);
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
    /// Extrae el sponsorId desde los filtros usando reflexión. Busca en "Sponsors" (lista), "sponsors" (lista), "SponsorId" o "IdCompania".
    /// </summary>
    private static string? ExtraerSponsorIdDesdeFiltros<TRequest>(TRequest filtros) where TRequest : class
    {
        if (filtros == null)
        {
            return null;
        }

        var tipo = typeof(TRequest);

        // Buscar en orden de prioridad: Sponsors (lista) -> SponsorId -> IdCompania
        var sponsorIdDesdeLista = ExtraerSponsorIdDesdeLista(tipo, filtros);
        if (!string.IsNullOrWhiteSpace(sponsorIdDesdeLista))
        {
            return sponsorIdDesdeLista;
        }

        var sponsorIdDesdePropiedad = ExtraerSponsorIdDesdePropiedad(tipo, filtros);
        if (!string.IsNullOrWhiteSpace(sponsorIdDesdePropiedad))
        {
            return sponsorIdDesdePropiedad;
        }

        return ExtraerIdCompaniaDesdePropiedad(tipo, filtros);
    }

    /// <summary>
    /// Extrae el sponsorId desde una propiedad de lista (Sponsors o sponsors).
    /// </summary>
    private static string? ExtraerSponsorIdDesdeLista(Type tipo, object filtros)
    {
        var propiedadSponsors = tipo.GetProperty("Sponsors") ?? tipo.GetProperty("sponsors");
        if (propiedadSponsors == null)
        {
            return null;
        }

        var valorSponsors = propiedadSponsors.GetValue(filtros);
        if (valorSponsors is not System.Collections.IList sponsors || sponsors.Count == 0)
        {
            return null;
        }

        var primerSponsor = sponsors[0];
        var sponsorId = primerSponsor?.ToString();
        return string.IsNullOrWhiteSpace(sponsorId) ? null : sponsorId;
    }

    /// <summary>
    /// Extrae el sponsorId desde una propiedad string (SponsorId o sponsorId).
    /// </summary>
    private static string? ExtraerSponsorIdDesdePropiedad(Type tipo, object filtros)
    {
        var propiedadSponsorId = tipo.GetProperty("SponsorId") ?? tipo.GetProperty("sponsorId");
        if (propiedadSponsorId == null)
        {
            return null;
        }

        var valorSponsorId = propiedadSponsorId.GetValue(filtros);
        var sponsorId = valorSponsorId?.ToString();
        return string.IsNullOrWhiteSpace(sponsorId) ? null : sponsorId;
    }

    /// <summary>
    /// Extrae el IdCompania desde una propiedad string (IdCompania o idcompania).
    /// </summary>
    private static string? ExtraerIdCompaniaDesdePropiedad(Type tipo, object filtros)
    {
        var propiedadIdCompania = tipo.GetProperty("IdCompania") ?? tipo.GetProperty("idcompania");
        if (propiedadIdCompania == null)
        {
            return null;
        }

        var valorIdCompania = propiedadIdCompania.GetValue(filtros);
        var idCompania = valorIdCompania?.ToString();
        return string.IsNullOrWhiteSpace(idCompania) ? null : idCompania;
    }

    /// <summary>
    /// Procesa los datos y agrega la tabla al builder, aplicando procesamiento de columnas dinámicas si es necesario.
    /// </summary>
    private void ProcesarYAgregarTabla<TItem>(
        IReporteBuilder builder,
        TipoReporte tipoReporte,
        List<TItem> datos,
        Dictionary<string, string>? columnMappings)
    {
        // Tipos de reporte que requieren procesamiento de columnas dinámicas desde DESCRIPCION_JSON
        var tiposConColumnasDinamicas = new[]
        {
            TipoReporte.Cancelaciones
            // Agregar otros tipos de reporte aquí cuando se necesite
        };

        if (tiposConColumnasDinamicas.Contains(tipoReporte))
        {
            // Procesar columnas dinámicas desde DESCRIPCION_JSON
            var servicioColumnasDinamicas = _serviceProvider.GetRequiredService<ProcesarColumnasDinamicasService>();
            var datosProcesados = servicioColumnasDinamicas.ProcesarConColumnasDinamicas(datos, "DescripcionJson");
            
            // Llamar al método genérico con ExpandoObject usando reflexión
            var metodoAddTable = typeof(IReporteBuilder).GetMethod("AddTable");
            if (metodoAddTable != null)
            {
                var metodoGenerico = metodoAddTable.MakeGenericMethod(typeof(System.Dynamic.ExpandoObject));
                metodoGenerico.Invoke(builder, new object[] { datosProcesados, columnMappings ?? new Dictionary<string, string>() });
            }
        }
        else
        {
            // Usar el método genérico normal sin procesamiento dinámico
            builder.AddTable(datos, columnMappings);
        }
    }
}

