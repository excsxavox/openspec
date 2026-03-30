using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.Puertos;
using Reportes.Aplicacion.Servicios;
using Reportes.Dominio.Entidades;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities;
using System.Dynamic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Reportes.Aplicacion.CasosDeUso;

/// <summary>
/// Contexto de metadatos para la construcción del reporte (sponsor, logo, fechas).
/// Agrupa parámetros para cumplir regla SonarQube de máximo 7 parámetros por método.
/// </summary>
internal record ContextoConstruccionReporte(
    string? NombreSponsor,
    byte[]? Logo,
    DateTime? FechaDesde,
    DateTime? FechaHasta);

/// <summary>
/// Servicio principal para exportar reportes
/// Coordina la obtención de datos, creación del reporte y exportación al formato solicitado
/// </summary>
public partial class ExportService : IExportService
{
    /// <summary>Valor mostrado cuando un filtro tiene "Todos" seleccionado.</summary>
    private const string ValorFiltroTodos = "Todos";

    /// <summary>Etiqueta del filtro de asesores en la sección de zonificación del reporte.</summary>
    private const string EtiquetaFiltroAsesor = "Asesor";

    /// <summary>
    /// Claves de filtros JSON para grupo de productos, productos y plan (evita literales repetidos S1192).
    /// </summary>
    private static class ClavesFiltros
    {
        /// <summary>Clave del objeto con nombres legibles de filtros (grupo/productos/plan, vendedores, perfiles).</summary>
        public const string FILTROS_NOMBRES = "filtrosNombres";

        /// <summary>Clave del filtro de vendedores (IDs o nombres).</summary>
        public const string VENDEDORES = "vendedores";

        /// <summary>Clave del filtro de asesores (alternativa a vendedores en zonificación).</summary>
        public const string ASESOR = "asesor";

        public const string GRUPO_PRODUCTO = "grupoProducto";
        public const string GRUPO_PRODUCTO_PASCAL = "GrupoProducto";
        public const string GRUPOS_PRODUCTO = "gruposProducto";
        public const string GRUPOS_PRODUCTO_PASCAL = "GruposProducto";
        public const string GRUPO_PRODUCTOS = "grupoProductos";
        public const string GRUPO_PRODUCTOS_PASCAL = "GrupoProductos";
        public const string GRUPO_RECURSOS = "grupoRecursos";
        public const string GRUPO_RECURSOS_PASCAL = "GrupoRecursos";
        public const string PRODUCTO = "producto";
        public const string PRODUCTOS = "productos";
        public const string PRODUCTOS_PASCAL = "Productos";
        public const string PLAN = "plan";
        public const string PLAN_PASCAL = "Plan";
        public const string PLANES = "planes";
        public const string PLANES_PASCAL = "Planes";
        /// <summary>Clave del filtro grupo de estado (estados/categorías de estado).</summary>
        public const string GRUPO_ESTADO = "grupoEstado";
        public const string GRUPOS_ESTADO = "gruposEstado";
        /// <summary>Clave del filtro tipo de transacción.</summary>
        public const string TRANSACCION = "transaccion";
        /// <summary>Clave del filtro estado siniestro (usado en el request de Siniestros para la transacción).</summary>
        public const string ESTADO_SINIESTRO = "estadoSiniestro";
    }

    private static readonly string[] NombresFiltroEstados = { "estados", "estado" };
    private static readonly string[] NombresFiltroNombreTitular = { "nombreTitular" };
    private static readonly string[] NombresFiltroGrupoEstado = { ClavesFiltros.GRUPO_ESTADO, ClavesFiltros.GRUPOS_ESTADO };
    private static readonly string[] NombresFiltroTransaccion = { ClavesFiltros.TRANSACCION, ClavesFiltros.ESTADO_SINIESTRO };
    private static readonly string[] NombresFiltroZonificacion = { "region", "zona", "sucursal", "zona/sucursal", "zona_sucursal", "zonasucursal", "agencia", "provincia", "ciudad", ClavesFiltros.ASESOR, ClavesFiltros.VENDEDORES };
    private static readonly string[] NombresFiltroGrupoProductos = { ClavesFiltros.GRUPO_PRODUCTO, ClavesFiltros.GRUPO_PRODUCTO_PASCAL, ClavesFiltros.GRUPO_PRODUCTOS, ClavesFiltros.GRUPO_PRODUCTOS_PASCAL, ClavesFiltros.GRUPOS_PRODUCTO, ClavesFiltros.GRUPOS_PRODUCTO_PASCAL, ClavesFiltros.GRUPO_RECURSOS, ClavesFiltros.GRUPO_RECURSOS_PASCAL };
    private static readonly string[] NombresFiltroProductos = { ClavesFiltros.PRODUCTOS, ClavesFiltros.PRODUCTOS_PASCAL };
    private static readonly string[] NombresFiltroPlan = { ClavesFiltros.PLAN, ClavesFiltros.PLAN_PASCAL, ClavesFiltros.PLANES, ClavesFiltros.PLANES_PASCAL };
    private static readonly TipoReporte[] TiposReporteConColumnasDinamicas = { TipoReporte.VentasDesempeno, TipoReporte.Cancelaciones, TipoReporte.Totales, TipoReporte.CuotasCobradas, TipoReporte.Digitalizacion };

    private readonly IServiceProvider _serviceProvider;
    private readonly ILoggerPort? _logger;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly Dictionary<TipoReporte, Type> _providerTypes;

    /// <summary>
    /// Inicializa el servicio con el proveedor de servicios, configuración y logger (opcional, ILoggerPort para EventGrid).
    /// </summary>
    public ExportService(
        IServiceProvider serviceProvider,
        IConfiguration configuration,
        ILoggerPort? logger = null)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _ = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _logger = logger;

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
            { TipoReporte.Cancelaciones, typeof(IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteCancelacionesFiltrosRequest, Reportes.Aplicacion.DTOs.ReporteCancelacionesItemDto>) },
            { TipoReporte.VentasDesempeno, typeof(IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteVentasDesempenoExportarRequest, Reportes.Aplicacion.DTOs.ReporteVentasDesempenoItemDto>) },
            { TipoReporte.CuotasCobradas, typeof(IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteCuotasCobradasExportarRequest, Reportes.Aplicacion.DTOs.ReporteCuotasCobradasItemDto>) },
            { TipoReporte.DetallePagos, typeof(IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteDetallePagosExportarRequest, Reportes.Aplicacion.DTOs.ReporteDetallePagosItemDto>) },
            { TipoReporte.DetallePagosGrupales, typeof(IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteDetallePagosExportarRequest, Reportes.Aplicacion.DTOs.ReporteDetallePagosGrupalesItemDto>) },
            // Alertas
            { TipoReporte.AlertasReventas, typeof(IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteAlertasReventasExportarRequest, Reportes.Aplicacion.DTOs.ReporteAlertasReventasItemDto>) },
            { TipoReporte.AlertasCancelacionesCuota01, typeof(IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteAlertasCancelacionesCuota01ExportarRequest, Reportes.Aplicacion.DTOs.ReporteAlertasCancelacionesCuota01ItemDto>) },
            { TipoReporte.AlertasCancelacionesVendedor, typeof(IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteAlertasCancelacionesVendedorExportarRequest, Reportes.Aplicacion.DTOs.ReporteAlertasCancelacionesVendedorItemDto>) },
            { TipoReporte.AlertasDevoluciones, typeof(IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteAlertasDevolucionesExportarRequest, Reportes.Aplicacion.DTOs.ReporteAlertasDevolucionesItemDto>) },
            { TipoReporte.MovimientoAgencias, typeof(IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteMovimientoAgenciasExportarRequest, Reportes.Aplicacion.DTOs.ReporteMovimientoAgenciasItemDto>) },
            { TipoReporte.Siniestros, typeof(IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteSiniestrosExportarRequest, Reportes.Aplicacion.DTOs.ReporteSiniestrosItemDto>) },
            { TipoReporte.Digitalizacion, typeof(IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteDigitalizacionExportarRequest, Reportes.Aplicacion.DTOs.ReporteDigitalizacionItemDto>) },
            { TipoReporte.Requerimientos, typeof(IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteRequerimientosExportarRequest, Reportes.Aplicacion.DTOs.ReporteRequerimientosItemDto>) },
            { TipoReporte.LiquidacionResumen, typeof(IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteLiquidacionResumenExportarRequest, Reportes.Aplicacion.DTOs.ReporteLiquidacionResumenItemDto>) },
            { TipoReporte.LiquidacionMensualProducto, typeof(IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteLiquidacionMensualProductoExportarRequest, Reportes.Aplicacion.DTOs.ReporteLiquidacionMensualProductoItemDto>) },
            { TipoReporte.LiquidacionDistribucionPrimas, typeof(IReporteDataProvider<Reportes.Aplicacion.DTOs.ReporteLiquidacionDistribucionPrimasExportarRequest, Reportes.Aplicacion.DTOs.ReporteLiquidacionDistribucionPrimasItemDto>) }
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
            var filtros = DeserializarFiltros<TRequest>(request.Filtros);

            var datos = await provider.ObtenerDatosAsync(filtros, cancellationToken);

            var (nombreSponsor, logo) = await ObtenerDatosSponsor(request, filtros, cancellationToken);
            var fechaDesde = ExtraerFechaDesde<TRequest>(filtros);
            var fechaHasta = ExtraerFechaHasta<TRequest>(filtros);

            var contexto = new ContextoConstruccionReporte(nombreSponsor, logo, fechaDesde, fechaHasta);

            var archivoBytes = await ConstruirReporteConBuilderAsync(
                tipoReporte,
                request,
                datos,
                contexto,
                cancellationToken);

            return (archivoBytes, datos.Count);
        }
        catch (Exception ex)
        {
            _logger?.Error($"Error al exportar reporte {tipoReporte}: {ex.Message}", ex, new Dictionary<string, string> { { "TipoReporte", tipoReporte.ToString() }, { "Mensaje", ex.Message } });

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

    private async Task<byte[]> ConstruirReporteConBuilderAsync<TItem>(
        TipoReporte tipoReporte,
        ExportarReporteRequest request,
        List<TItem> datos,
        ContextoConstruccionReporte contexto,
        CancellationToken cancellationToken)
    {
        var reporte = CrearReporte(tipoReporte, request.NombreReporte, datos, contexto.Logo, contexto.FechaDesde, contexto.FechaHasta);
        var strategyFactory = _serviceProvider.GetRequiredService<ExportStrategyFactory>();
        _ = strategyFactory.Create(request.TipoExportacion);
        var builder = _serviceProvider.GetRequiredService<IReporteBuilder>();

        ConfigurarEncabezadosBase(builder, tipoReporte, reporte.Titulo, contexto);

        // Extraer y establecer filtros de productos, grupo de productos, plan y zonificación para la fila 5
        // Resuelve IDs a nombres usando tabla Lugares/JerarquiaZonas (IdAffinity) cuando el frontend solo envía códigos
        _logger?.Info($"Extrayendo filtros productos/zonificación para {tipoReporte}", new Dictionary<string, string>
        {
            { "TipoReporte", tipoReporte.ToString() },
            { "Paso", "4a_AntesExtraerFiltrosProductos" }
        });

        var (grupoProductos, productos, plan, filtrosZonificacion) = await ExtraerFiltrosProductosYZonificacionAsync(request.Filtros, tipoReporte, cancellationToken);
        
        _logger?.Info($"Filtros extraídos para {tipoReporte}", new Dictionary<string, string>
        {
            { "TipoReporte", tipoReporte.ToString() },
            { "Paso", "4b_DespuesExtraerFiltrosProductos" }
        });

        // Configuración específica de filtros para ciertos reportes
        filtrosZonificacion = await ConfigurarFiltrosEspecialesAsync(tipoReporte, request.Filtros, filtrosZonificacion);

        builder.SetFiltrosProductosYZonificacion(grupoProductos, productos, plan, filtrosZonificacion);

        // Procesamiento de datos y totales específicos antes de la tabla
        await ProcesarDatosYTotalesEspecificosAsync(builder, tipoReporte, request, datos, cancellationToken);

        ConfigurarEstructuraFinalReporte(builder, tipoReporte);

        // Procesar columnas dinámicas si el tipo de reporte lo requiere
        ProcesarYAgregarTabla(builder, tipoReporte, datos, request.ColumnMappings);

        if (datos.Count == 0)
        {
            builder.AddMensajeSinDatos("No se encontraron registros para los filtros aplicados");
        }

        if (tipoReporte == TipoReporte.DetallePagosGrupales)
        {
            await AgregarSegundaHojaDetallePagosGrupalesAsync(builder, request, cancellationToken);
        }

        return builder.Build();
    }

    private static void ConfigurarEncabezadosBase(IReporteBuilder builder, TipoReporte tipoReporte, string titulo, ContextoConstruccionReporte contexto)
    {
        if (tipoReporte == TipoReporte.DetallePagosGrupales)
        {
            builder.ActivarEncabezadoDetallePagosGrupales();
        }

        builder.AddHeader(titulo, contexto.FechaDesde, contexto.FechaHasta);

        if (contexto.Logo != null)
        {
            builder.AddLogo(contexto.Logo);
        }

        if (!string.IsNullOrEmpty(contexto.NombreSponsor))
        {
            builder.AddSponsorNombre(contexto.NombreSponsor);
        }
    }

    private static async Task<IReadOnlyList<(string Etiqueta, string Valor)>> ConfigurarFiltrosEspecialesAsync(
        TipoReporte tipoReporte, 
        JsonElement filtrosJson, 
        IReadOnlyList<(string Etiqueta, string Valor)> filtrosZonificacion)
    {
        if (tipoReporte != TipoReporte.Requerimientos)
        {
            return filtrosZonificacion;
        }

        var filtrosReq = new List<(string Etiqueta, string Valor)>(filtrosZonificacion);

        // Extract "estados" and add
        var estadosStr = BuscarYNormalizarValor(filtrosJson, NombresFiltroEstados);
        if (!string.IsNullOrWhiteSpace(estadosStr))
        {
            filtrosReq.Insert(0, ("Estado", estadosStr));
        }

        // Extract "nombreTitular" or "identificacionTitular" and add
        var nombreTitular = BuscarYNormalizarValor(filtrosJson, NombresFiltroNombreTitular);
        if (!string.IsNullOrWhiteSpace(nombreTitular))
        {
            filtrosReq.Insert(0, ("Nombre Titular", nombreTitular));
        }

        return filtrosReq.AsReadOnly();
    }

    private async Task ProcesarDatosYTotalesEspecificosAsync<TItem>(
        IReporteBuilder builder, 
        TipoReporte tipoReporte, 
        ExportarReporteRequest request, 
        List<TItem> datos, 
        CancellationToken cancellationToken)
    {
        // Si es Detalle de Pagos, consultar y agregar totales antes de la tabla
        if (tipoReporte == TipoReporte.DetallePagos)
        {
            await AgregarTotalesDetallePagosAsync(builder, request, cancellationToken);
        }

        // Si es Siniestros, traducir el EstadoSiniestro (Transacción)
        if (tipoReporte == TipoReporte.Siniestros && datos is List<Reportes.Aplicacion.DTOs.ReporteSiniestrosItemDto> siniestros)
        {
            await TraducirEstadoSiniestroATextoAsync(siniestros, cancellationToken);
        }

        // Si es Movimiento de Agencias, limpiar el nombre de la sucursal (Sucursal)
        if (tipoReporte == TipoReporte.MovimientoAgencias && datos is List<Reportes.Aplicacion.DTOs.ReporteMovimientoAgenciasItemDto> movimientos)
        {
            LimpiarNombreSucursalMovimientos(movimientos);
        }
    }

    private static void ConfigurarEstructuraFinalReporte(IReporteBuilder builder, TipoReporte tipoReporte)
    {
        if (tipoReporte == TipoReporte.DetallePagosGrupales)
        {
            builder.ConfigurarExportacionDetallePagosGrupalesDosHojas();
        }
    }

    /// <summary>
    /// Rellena la hoja "Detalle de pagos" del Excel de Pagos Grupales con filas al detalle (mismos filtros que el resumen).
    /// </summary>
    private async Task AgregarSegundaHojaDetallePagosGrupalesAsync(
        IReporteBuilder builder,
        ExportarReporteRequest request,
        CancellationToken cancellationToken)
    {
        var filtrosExport = DeserializarFiltros<Reportes.Aplicacion.DTOs.ReporteDetallePagosExportarRequest>(request.Filtros);
        var casoDeUso = _serviceProvider.GetRequiredService<ConsultarDetallePagosGrupalesCasoDeUso>();
        var filasDetalle = await casoDeUso.ObtenerFilasDetalleExportacionAsync(filtrosExport, cancellationToken);
        builder.AgregarTablaDetallePagosGrupalesSegundaHoja(filasDetalle, request.ColumnMappings);
    }

    /// <summary>
    /// Consulta y agrega los totales del Reporte de Detalle de Pagos al builder antes de la tabla.
    /// </summary>
    /// <param name="builder">Builder del reporte</param>
    /// <param name="request">Request de exportación</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    private async Task AgregarTotalesDetallePagosAsync(
        IReporteBuilder builder,
        ExportarReporteRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            // Deserializar filtros como ReporteDetallePagosExportarRequest
            var filtrosExportar = DeserializarFiltros<Reportes.Aplicacion.DTOs.ReporteDetallePagosExportarRequest>(request.Filtros);

            // Convertir a ReporteDetallePagosConsultaRequest para el caso de uso
            var consultaRequest = new Reportes.Aplicacion.DTOs.ReporteDetallePagosConsultaRequest(
                filtrosExportar.FechaHasta,
                filtrosExportar.FechaDesde,
                filtrosExportar.TipoReporte,
                filtrosExportar.Sponsors,
                filtrosExportar.Perfiles,
                filtrosExportar.NombreUsuario,
                filtrosExportar.SeleccionadoTodos,
                filtrosExportar.Zona,
                filtrosExportar.Sucursal,
                filtrosExportar.Agencia,
                filtrosExportar.GruposProducto)
            {
                FiltrosDinamicos = filtrosExportar.FiltrosDinamicos
            };

            // Obtener el caso de uso desde el service provider
            var casoDeUsoTotales = _serviceProvider.GetRequiredService<ConsultarTotalesDetallePagosCasoDeUso>();

            // Consultar totales
            var totales = await casoDeUsoTotales.ObtenerAgregadosParaExportacionAsync(consultaRequest, cancellationToken);

            // Agregar totales al builder
            builder.AddTotalesDetallePagos(totales);
        }
        catch (Exception ex)
        {
            _logger?.Error("Error al consultar totales de detalle de pagos para exportación", ex);
            // Continuar sin totales si hay error (no fallar toda la exportación)
        }
    }

    /// <summary>
    /// Traduce el campo EstadoSiniestro (Transacción) cambiando el ID numérico por el texto descriptivo
    /// desde el catálogo antes de exportar.
    /// </summary>
    private async Task TraducirEstadoSiniestroATextoAsync(
        List<Reportes.Aplicacion.DTOs.ReporteSiniestrosItemDto> siniestros,
        CancellationToken cancellationToken)
    {
        var resolver = _serviceProvider.GetService<IResolverNombresCatalogoServicio>();
        if (resolver == null)
        {
            return;
        }

        for (int i = 0; i < siniestros.Count; i++)
        {
            var item = siniestros[i];
            if (string.IsNullOrWhiteSpace(item.EstadoSiniestro))
            {
                continue;
            }

            var (nuevoEstado, huboModificacion) = await ObtenerEstadoSiniestroTraducidoAsync(item.EstadoSiniestro, resolver, cancellationToken);
            if (huboModificacion)
            {
                siniestros[i] = item with { EstadoSiniestro = nuevoEstado };
            }
        }
    }

    private static async Task<(string NuevoEstado, bool HuboModificacion)> ObtenerEstadoSiniestroTraducidoAsync(
        string estadoSiniestro,
        IResolverNombresCatalogoServicio resolver,
        CancellationToken cancellationToken)
    {
        var valores = estadoSiniestro.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var textosResultantes = new List<string>(valores.Length);
        bool huboModificacion = false;

        foreach (var val in valores)
        {
            if (int.TryParse(val, out _))
            {
                // Es un ID, intentar resolverlo
                var textoResultante = await resolver.ResolverNombresDesdeCatalogoAsync(CodigoCatalogoTransaccion, val, null, cancellationToken);
                if (!string.IsNullOrWhiteSpace(textoResultante))
                {
                    textosResultantes.Add(textoResultante);
                    huboModificacion = true;
                }
                else
                {
                    textosResultantes.Add(val);
                }
            }
            else
            {
                // No es numérico, ya es un texto
                textosResultantes.Add(val);
            }
        }

        return (string.Join(", ", textosResultantes), huboModificacion);
    }

    /// <summary>
    /// Limpia el nombre de la sucursal eliminando números al final (ej. "AG. GRANADOS 2" -> "AG. GRANADOS").
    /// </summary>
    private static void LimpiarNombreSucursalMovimientos(List<Reportes.Aplicacion.DTOs.ReporteMovimientoAgenciasItemDto> movimientos)
    {
        foreach (var item in movimientos)
        {
            if (!string.IsNullOrWhiteSpace(item.Sucursal))
            {
                item.Sucursal = SucursalRegex().Replace(item.Sucursal.Trim(), string.Empty);
            }
            if (!string.IsNullOrWhiteSpace(item.NombreAgencia))
            {
                item.NombreAgencia = SucursalRegex().Replace(item.NombreAgencia.Trim(), string.Empty);
            }
        }
    }

    [GeneratedRegex(@"\s+\d+$", RegexOptions.Compiled)]
    private static partial Regex SucursalRegex();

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
            System.Text.Json.JsonValueKind.Object => ExtraerNombreDeObjetoFiltro(elemento) ?? elemento.GetRawText(),
            System.Text.Json.JsonValueKind.Null => string.Empty,
            _ => elemento.GetRawText()
        };
    }

    /// <summary>
    /// Convierte un array JSON a string separado por comas.
    /// Si los elementos son objetos con "nombre" o "name", usa ese valor para mostrar nombres legibles.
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
                System.Text.Json.JsonValueKind.Object => ExtraerNombreDeObjetoFiltro(item),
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
    /// Extrae el nombre para mostrar desde un objeto de filtro (id, nombre, codigo).
    /// Prioridad: nombre, name, codigo, id.
    /// </summary>
    private static string? ExtraerNombreDeObjetoFiltro(System.Text.Json.JsonElement objeto)
    {
        if (objeto.TryGetProperty("nombre", out var n) && !string.IsNullOrWhiteSpace(n.GetString()))
            return n.GetString();
        if (objeto.TryGetProperty("name", out var name) && !string.IsNullOrWhiteSpace(name.GetString()))
            return name.GetString();
        if (objeto.TryGetProperty("codigo", out var c) && !string.IsNullOrWhiteSpace(c.GetString()))
            return c.GetString();
        if (objeto.TryGetProperty("id", out var id))
            return id.ValueKind == System.Text.Json.JsonValueKind.Number ? id.GetRawText() : id.GetString();
        return null;
    }

    /// <summary>
    /// Extrae los filtros de productos, grupo de productos, plan y zonificación del JsonElement.
    /// Si existe "filtrosNombres", lo usa para mostrar nombres en lugar de códigos/IDs.
    /// Si no, resuelve IDs de zonificación a nombres vía tabla Lugares/JerarquiaZonas (IdAffinity) en Usuarios.
    /// Si no vienen valores, retorna null para que se muestre "Todos".
    /// Si el filtro está en seleccionadoTodos, muestra "Todos" en lugar del detalle.
    /// Los filtros de zonificación retornan (NombreFiltro, Valor) para mostrar ej. "Agencia: Sucursal Centro" en lugar de "650".
    /// Respeta la jerarquía: si grupoProductos es "Todos", no retorna productos ni plan.
    /// Para <see cref="TipoReporte.DetallePagosGrupales"/> la cabecera no incluye zonificación ni Asesor/Vendedor (solo Perfil cuando aplica); el resto de tipos mantiene el flujo completo.
    /// </summary>
    private async Task<(string? grupoProductos, string? productos, string? plan, IReadOnlyList<(string Etiqueta, string Valor)> filtrosZonificacion)> ExtraerFiltrosProductosYZonificacionAsync(System.Text.Json.JsonElement filtros, TipoReporte? tipoReporte, CancellationToken cancellationToken)
    {
        if (filtros.ValueKind != System.Text.Json.JsonValueKind.Object)
        {
            return (null, null, null, Array.Empty<(string, string)>());
        }

        var seleccionadoTodos = ExtraerSeleccionadoTodos(filtros);

        // Prioridad: si existe filtrosNombres, usarlo para grupo/productos/plan (nombres legibles)
        string? grupoProductos = null;
        string? productos = null;
        string? plan = null;
        if (filtros.TryGetProperty(ClavesFiltros.FILTROS_NOMBRES, out var fn) && fn.ValueKind == System.Text.Json.JsonValueKind.Object)
        {
            (grupoProductos, productos, plan) = ExtraerGrupoProductosProductosPlanDesdeFiltrosNombres(fn);
        }

        // Si no se encontraron en filtrosNombres (o es nulo), intentar extraer de la raíz (IDs que se resolverán luego)
        grupoProductos ??= ExtraerGrupoProductos(filtros);
        productos ??= ExtraerProductos(filtros);
        plan ??= ExtraerPlan(filtros);

        // Aplicar seleccionadoTodos: si el filtro está en el contenedor, mostrar "Todos" en lugar del detalle
        if (EstaEnSeleccionadoTodos(seleccionadoTodos, ClavesFiltros.GRUPO_PRODUCTO, ClavesFiltros.GRUPO_PRODUCTOS, ClavesFiltros.GRUPOS_PRODUCTO))
        {
            grupoProductos = ValorFiltroTodos;
        }

        if (EstaEnSeleccionadoTodos(seleccionadoTodos, ClavesFiltros.PRODUCTO, ClavesFiltros.PRODUCTOS))
        {
            productos = ValorFiltroTodos;
        }

        if (EstaEnSeleccionadoTodos(seleccionadoTodos, ClavesFiltros.PLAN, ClavesFiltros.PLANES))
        {
            plan = ValorFiltroTodos;
        }

        List<(string Etiqueta, string Valor)> listaFiltrosZonificacion;

        if (tipoReporte == TipoReporte.DetallePagosGrupales)
        {
            // No construir filas de zonificación dinámica ni Asesor/Vendedor; solo Perfil en cabecera cuando corresponde.
            listaFiltrosZonificacion = new List<(string Etiqueta, string Valor)>();
            AgregarFiltroPerfilesAZonificacion(filtros, seleccionadoTodos, listaFiltrosZonificacion);
        }
        else
        {
            // Zonificación: prioridad 1) filtrosNombres (nombres enviados por frontend), 2) resolver IDs vía Usuarios gRPC
            var filtrosConClaves = ExtraerFiltrosZonificacionConClaves(filtros);
            var nombresDesdeFiltrosNombres = ExtraerNombresZonificacionDesdeFiltrosNombres(filtros);
            IReadOnlyList<(string Etiqueta, string Valor)> filtrosZonificacion;
            try
            {
                filtrosZonificacion = await ResolverFiltrosZonificacionAsync(filtrosConClaves, seleccionadoTodos, nombresDesdeFiltrosNombres, cancellationToken);
            }
            catch (Exception ex)
            {
                // Si falla la resolución vía gRPC (problemas de conexión, timeout, etc.), usar los valores originales sin resolver
                _logger?.Error(
                    "Error al resolver nombres de filtros de zonificación vía gRPC. Se usarán los valores originales sin resolver.",
                    ex,
                    new Dictionary<string, string>
                    {
                        { "Mensaje", ex.Message },
                        { "FiltrosConClaves", filtrosConClaves.Count.ToString() }
                    });

                filtrosZonificacion = filtrosConClaves
                    .Select(x => (x.Etiqueta, x.Valor))
                    .ToList();
            }

            listaFiltrosZonificacion = filtrosZonificacion.ToList();

            // Extraer "perfiles" y agregarlo justo antes de la zonificación
            AgregarFiltroPerfilesAZonificacion(filtros, seleccionadoTodos, listaFiltrosZonificacion);

            // Extraer "vendedores": resolver por IdAffinity en Usuarios si vienen IDs; agregar a la lista para el Excel
            await AgregarFiltroVendedoresAZonificacionAsync(filtros, seleccionadoTodos, listaFiltrosZonificacion, tipoReporte, cancellationToken);

            // Extraer "transacción" y "grupo de estado": resolver IDs por catálogo si vienen como códigos
            // Se insertan usando Insert(0, ...) por lo cual el último en insertarse quedará más arriba en Excel.
            await AgregarFiltroTransaccionAZonificacionAsync(filtros, seleccionadoTodos, listaFiltrosZonificacion, cancellationToken);
            await AgregarFiltroGrupoEstadoAZonificacionAsync(filtros, seleccionadoTodos, listaFiltrosZonificacion, cancellationToken);
        }

        // Grupo de productos: si viene como códigos (ej. "13, 3, 39, 46"), resolver a nombres (solo si no es "Todos")
        if (!EsTodos(grupoProductos))
        {
            grupoProductos = await ResolverGrupoProductosSiCodigosAsync(grupoProductos, cancellationToken);
        }

        // Productos: si viene como IDs (ej. "3, 56, 16, 69"), resolver a nombres (solo si no es "Todos")
        if (!EsTodos(productos))
        {
            productos = await ResolverProductosSiIdsAsync(productos, cancellationToken);
        }

        // Plan: si viene como IDs (ej. "41, 42, 52, 51"), resolver a nombres (solo si no es "Todos")
        if (!EsTodos(plan))
        {
            plan = await ResolverPlanesSiIdsAsync(plan, cancellationToken);
        }

        // Jerarquía: si grupoProductos es "Todos", no mostrar productos ni plan
        if (EsTodos(grupoProductos))
        {
            productos = null;
            plan = null;
        }

        return (grupoProductos, productos, plan, listaFiltrosZonificacion.AsReadOnly());
    }

    /// <summary>
    /// Extrae nombres de zonificación desde filtrosNombres cuando el frontend los envía (region, zona, agencia, etc.).
    /// Permite mostrar nombres en lugar de IDs sin depender de gRPC.
    /// </summary>
    private static Dictionary<string, string> ExtraerNombresZonificacionDesdeFiltrosNombres(System.Text.Json.JsonElement filtros)
    {
        var resultado = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!filtros.TryGetProperty(ClavesFiltros.FILTROS_NOMBRES, out var fn) || fn.ValueKind != System.Text.Json.JsonValueKind.Object)
            return resultado;

        foreach (var clave in NombresFiltroZonificacion)
        {
            var nombre = BuscarNombreEnFiltrosNombres(fn, clave);
            if (!string.IsNullOrWhiteSpace(nombre))
            {
                resultado[clave] = nombre;
                if (clave == ClavesFiltros.VENDEDORES)
                    resultado[ClavesFiltros.ASESOR] = nombre;
            }
        }

        return resultado;
    }

    /// <summary>
    /// Resuelve IDs de zonificación a nombres. Prioridad: 1) filtrosNombres, 2) Usuarios gRPC (Lugares/JerarquiaZonas).
    /// Si la clave está en seleccionadoTodos, retorna "Todos" en lugar del detalle.
    /// </summary>
    private async Task<IReadOnlyList<(string Etiqueta, string Valor)>> ResolverFiltrosZonificacionAsync(
        List<(string Clave, string Etiqueta, string Valor)> filtrosConClaves,
        HashSet<string> seleccionadoTodos,
        Dictionary<string, string> nombresDesdeFiltrosNombres,
        CancellationToken cancellationToken)
    {
        if (filtrosConClaves.Count == 0)
            return Array.Empty<(string, string)>();

        var paraResolver = filtrosConClaves
            .Where(x => !seleccionadoTodos.Contains(x.Clave) && !nombresDesdeFiltrosNombres.ContainsKey(x.Clave))
            .ToList();
        var dictParaResolver = paraResolver.ToDictionary(x => x.Clave, x => x.Valor, StringComparer.OrdinalIgnoreCase);
        var resolver = _serviceProvider.GetService<IResolverNombresFiltrosServicio>();

        IReadOnlyDictionary<string, string> nombresResueltos;
        if (resolver != null && dictParaResolver.Count > 0)
        {
            nombresResueltos = await resolver.ResolverNombresZonificacionAsync(dictParaResolver, cancellationToken);
        }
        else
        {
            nombresResueltos = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        return filtrosConClaves
            .Select(x =>
            {
                if (seleccionadoTodos.Contains(x.Clave))
                {
                    return (x.Etiqueta, ValorFiltroTodos);
                }

                if (nombresDesdeFiltrosNombres.TryGetValue(x.Clave, out var nombreFn))
                    return (x.Etiqueta, nombreFn);

                var valor = nombresResueltos.TryGetValue(x.Clave, out var n) ? n : x.Valor;
                return (x.Etiqueta, valor);
            })
            .ToList();
    }

    /// <summary>
    /// Extrae el filtro de perfiles y lo agrega a la lista de zonificación, para que se muestre en cabecera del Excel.
    /// </summary>
    private static void AgregarFiltroPerfilesAZonificacion(
        System.Text.Json.JsonElement filtros,
        HashSet<string> seleccionadoTodos,
        List<(string Etiqueta, string Valor)> listaFiltrosZonificacion)
    {
        string? perfiles = null;
        if (filtros.TryGetProperty(ClavesFiltros.FILTROS_NOMBRES, out var fnPerfiles) &&
            fnPerfiles.ValueKind == System.Text.Json.JsonValueKind.Object &&
            fnPerfiles.TryGetProperty("perfiles", out var pfn) &&
            pfn.ValueKind != System.Text.Json.JsonValueKind.Null)
        {
            perfiles = NormalizarValorFiltro(pfn);
        }
        else if (filtros.TryGetProperty("perfiles", out var pel) && pel.ValueKind != System.Text.Json.JsonValueKind.Null)
        {
            perfiles = NormalizarValorFiltro(pel);
        }

        if (EstaEnSeleccionadoTodos(seleccionadoTodos, "perfiles"))
        {
            perfiles = ValorFiltroTodos;
        }

        if (perfiles != null)
        {
            listaFiltrosZonificacion.Insert(0, ("Perfil", perfiles));
        }
    }

    /// <summary>
    /// Extrae el filtro de vendedores y lo agrega a la lista de filtros de la cabecera del Excel.
    /// No aplica a <see cref="TipoReporte.Siniestros"/> ni a <see cref="TipoReporte.DetallePagosGrupales"/> (cabecera sin Asesor).
    /// Para el reporte de Cancelaciones por Vendedor, si viene un array con múltiples IDs, se trata como "Todos".
    /// </summary>
    private async Task AgregarFiltroVendedoresAZonificacionAsync(
        System.Text.Json.JsonElement filtros,
        HashSet<string> seleccionadoTodos,
        List<(string Etiqueta, string Valor)> listaFiltrosZonificacion,
        TipoReporte? tipoReporte,
        CancellationToken cancellationToken)
    {
        if (tipoReporte == TipoReporte.Siniestros)
            return;

        if (tipoReporte == TipoReporte.DetallePagosGrupales)
            return;

        if (EstaEnSeleccionadoTodos(seleccionadoTodos, ClavesFiltros.VENDEDORES, ClavesFiltros.ASESOR))
        {
            listaFiltrosZonificacion.Insert(0, (EtiquetaFiltroAsesor, ValorFiltroTodos));
            return;
        }

        var (tieneFiltro, esArrayMultiples, elemento, vendedoresNormalizado) = ExtraerFiltroVendedoresDesdeJson(filtros);

        if (DebeMostrarTodosVendedores(tipoReporte, tieneFiltro, esArrayMultiples))
        {
            listaFiltrosZonificacion.Insert(0, (EtiquetaFiltroAsesor, ValorFiltroTodos));
            return;
        }

        var vendedores = await ResolverNombresVendedoresAsync(
            tieneFiltro, elemento, vendedoresNormalizado, cancellationToken);

        if (vendedores != null)
            listaFiltrosZonificacion.Insert(0, (EtiquetaFiltroAsesor, vendedores!));
    }

    private static (bool TieneFiltro, bool EsArrayMultiples, JsonElement? Elemento, string? VendedoresNormalizado) ExtraerFiltroVendedoresDesdeJson(JsonElement filtros)
    {
        if (filtros.TryGetProperty(ClavesFiltros.FILTROS_NOMBRES, out var fn) &&
            fn.ValueKind == JsonValueKind.Object &&
            fn.TryGetProperty(ClavesFiltros.VENDEDORES, out var vfn) &&
            vfn.ValueKind != JsonValueKind.Null)
        {
            var esArrayMultiples = vfn.ValueKind == JsonValueKind.Array && vfn.GetArrayLength() > 1;
            return (true, esArrayMultiples, vfn, NormalizarValorFiltro(vfn));
        }

        if (filtros.TryGetProperty(ClavesFiltros.VENDEDORES, out var vel) && vel.ValueKind != JsonValueKind.Null)
        {
            var esArrayMultiples = vel.ValueKind == JsonValueKind.Array && vel.GetArrayLength() > 1;
            return (true, esArrayMultiples, vel, null);
        }

        return (false, false, null, null);
    }

    private static bool DebeMostrarTodosVendedores(TipoReporte? tipoReporte, bool tieneFiltro, bool esArrayMultiples) =>
        tipoReporte == TipoReporte.AlertasCancelacionesVendedor && tieneFiltro && esArrayMultiples;

    private async Task<string?> ResolverNombresVendedoresAsync(
        bool tieneFiltro,
        JsonElement? elemento,
        string? vendedoresNormalizado,
        CancellationToken cancellationToken)
    {
        if (!tieneFiltro || !elemento.HasValue)
            return vendedoresNormalizado;

        var rawVendedores = NormalizarValorFiltro(elemento.Value);
        if (string.IsNullOrWhiteSpace(rawVendedores))
            return vendedoresNormalizado;

        var resolver = _serviceProvider.GetService<IResolverNombresFiltrosServicio>();
        return resolver != null
            ? await resolver.ResolverNombresVendedoresAsync(rawVendedores, cancellationToken).ConfigureAwait(false)
            : rawVendedores;
    }

    /// <summary>
    /// Código del catálogo para grupos de estado (estados resumidos).
    /// </summary>
    private const string CodigoCatalogoGrupoEstado = "GRUPO_ESTADO_SINIESTRO";

    /// <summary>
    /// Código del catálogo para tipos de transacción.
    /// </summary>
    private const string CodigoCatalogoTransaccion = "ESTADO_TRANSACCION_SINIESTRO";
    /// <summary>
    /// Extrae el filtro de grupo de estado y lo agrega a la lista para mostrar en cabecera del Excel.
    /// Prioridad: filtrosNombres.gruposEstado o filtrosNombres.grupoEstado; si no, resuelve IDs por catálogo.
    /// Si está en seleccionadoTodos, muestra "Todos".
    /// </summary>
    private async Task AgregarFiltroGrupoEstadoAZonificacionAsync(
        System.Text.Json.JsonElement filtros,
        HashSet<string> seleccionadoTodos,
        List<(string Etiqueta, string Valor)> listaFiltrosZonificacion,
        CancellationToken cancellationToken)
    {
        string? valorAResolver = null;
        if (filtros.TryGetProperty(ClavesFiltros.FILTROS_NOMBRES, out var fn) &&
            fn.ValueKind == System.Text.Json.JsonValueKind.Object)
        {
            valorAResolver = BuscarNombreEnFiltrosNombres(fn, ClavesFiltros.GRUPO_ESTADO, ClavesFiltros.GRUPOS_ESTADO);
        }

        if (string.IsNullOrWhiteSpace(valorAResolver))
        {
            valorAResolver = BuscarYNormalizarValor(filtros, NombresFiltroGrupoEstado);
        }

        if (!string.IsNullOrWhiteSpace(valorAResolver))
        {
            var resolver = _serviceProvider.GetService<IResolverNombresCatalogoServicio>();
            if (resolver != null)
            {
                valorAResolver = await resolver.ResolverNombresDesdeCatalogoAsync(CodigoCatalogoGrupoEstado, valorAResolver, null, cancellationToken).ConfigureAwait(false);
            }
        }

        if (EstaEnSeleccionadoTodos(seleccionadoTodos, ClavesFiltros.GRUPO_ESTADO, ClavesFiltros.GRUPOS_ESTADO))
        {
            valorAResolver = ValorFiltroTodos;
        }

        if (!string.IsNullOrWhiteSpace(valorAResolver))
        {
            listaFiltrosZonificacion.Insert(0, ("Grupo de Estado", valorAResolver));
        }
    }

    /// <summary>
    /// Extrae el filtro de transacción y lo agrega a la lista para mostrar en cabecera del Excel.
    /// Prioridad: filtrosNombres.transaccion; si no, resuelve IDs por catálogo TIPO_TRANSACCION.
    /// Si está en seleccionadoTodos, muestra "Todos".
    /// </summary>
    private async Task AgregarFiltroTransaccionAZonificacionAsync(
        System.Text.Json.JsonElement filtros,
        HashSet<string> seleccionadoTodos,
        List<(string Etiqueta, string Valor)> listaFiltrosZonificacion,
        CancellationToken cancellationToken)
    {
        string? valorAResolver = ObtenerNombreTransaccionPrecalculado(filtros)
            ?? BuscarYNormalizarValor(filtros, NombresFiltroTransaccion);

        if (!string.IsNullOrWhiteSpace(valorAResolver))
        {
            var resolver = _serviceProvider.GetService<IResolverNombresCatalogoServicio>();
            if (resolver != null)
            {
                valorAResolver = await resolver.ResolverNombresDesdeCatalogoAsync(CodigoCatalogoTransaccion, valorAResolver, null, cancellationToken).ConfigureAwait(false);
            }
        }

        if (EstaEnSeleccionadoTodos(seleccionadoTodos, ClavesFiltros.TRANSACCION, ClavesFiltros.ESTADO_SINIESTRO, "transaccion_todos_label"))
        {
            valorAResolver = ValorFiltroTodos;
        }

        if (!string.IsNullOrWhiteSpace(valorAResolver))
        {
            listaFiltrosZonificacion.Insert(0, ("Transacción", valorAResolver));
        }
    }

    private static string? ObtenerNombreTransaccionPrecalculado(System.Text.Json.JsonElement filtros)
    {
        if (filtros.TryGetProperty(ClavesFiltros.FILTROS_NOMBRES, out var fn) &&
            fn.ValueKind == System.Text.Json.JsonValueKind.Object &&
            fn.TryGetProperty(ClavesFiltros.TRANSACCION, out var tfn) &&
            tfn.ValueKind != System.Text.Json.JsonValueKind.Null)
        {
            return NormalizarValorFiltro(tfn);
        }
        return null;
    }

    /// <summary>
    /// Extrae el array seleccionadoTodos del JSON (filtros con "Todos" seleccionado).
    /// </summary>
    private static HashSet<string> ExtraerSeleccionadoTodos(System.Text.Json.JsonElement filtros)
    {
        var resultado = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!filtros.TryGetProperty("seleccionadoTodos", out var arr) || arr.ValueKind != System.Text.Json.JsonValueKind.Array)
        {
            return resultado;
        }

        foreach (var item in arr.EnumerateArray())
        {
            var clave = item.ValueKind == System.Text.Json.JsonValueKind.String ? item.GetString() : null;
            if (!string.IsNullOrWhiteSpace(clave))
            {
                resultado.Add(clave.Trim());
            }
        }

        return resultado;
    }

    /// <summary>
    /// Verifica si alguna de las claves está en seleccionadoTodos.
    /// </summary>
    private static bool EstaEnSeleccionadoTodos(HashSet<string> seleccionadoTodos, params string[] claves)
    {
        return claves.Any(c => seleccionadoTodos.Contains(c));
    }

    /// <summary>
    /// Extrae grupo de productos, productos y plan desde filtrosNombres (nombres legibles).
    /// </summary>
    private static (string? grupoProductos, string? productos, string? plan) ExtraerGrupoProductosProductosPlanDesdeFiltrosNombres(System.Text.Json.JsonElement filtrosNombres)
    {
        var grupoProductos = BuscarNombreEnFiltrosNombres(filtrosNombres, ClavesFiltros.GRUPO_PRODUCTO, ClavesFiltros.GRUPO_PRODUCTO_PASCAL, ClavesFiltros.GRUPOS_PRODUCTO, ClavesFiltros.GRUPOS_PRODUCTO_PASCAL);
        var productos = BuscarNombreEnFiltrosNombres(filtrosNombres, ClavesFiltros.PRODUCTOS, ClavesFiltros.PRODUCTOS_PASCAL);
        var plan = BuscarNombreEnFiltrosNombres(filtrosNombres, ClavesFiltros.PLAN, ClavesFiltros.PLAN_PASCAL, ClavesFiltros.PLANES, ClavesFiltros.PLANES_PASCAL);
        return (grupoProductos, productos, plan);
    }

    /// <summary>
    /// Resuelve grupo de productos si el valor contiene códigos numéricos (ej. "13, 3, 39, 46").
    /// </summary>
    private async Task<string?> ResolverGrupoProductosSiCodigosAsync(string? grupoProductos, CancellationToken cancellationToken)
    {
        var resolver = _serviceProvider.GetService<IResolverNombresGruposProductoServicio>();
        if (resolver == null || string.IsNullOrWhiteSpace(grupoProductos))
        {
            return grupoProductos;
        }
        return await resolver.ResolverNombresGruposProductoAsync(grupoProductos, cancellationToken);
    }

    /// <summary>
    /// Resuelve IDs de productos (ej. "3, 56, 16, 69") a nombres legibles.
    /// </summary>
    private async Task<string?> ResolverProductosSiIdsAsync(string? productos, CancellationToken cancellationToken)
    {
        var resolver = _serviceProvider.GetService<IResolverNombresProductosServicio>();
        if (resolver == null || string.IsNullOrWhiteSpace(productos))
        {
            return productos;
        }
        return await resolver.ResolverNombresProductosAsync(productos, cancellationToken);
    }

    /// <summary>
    /// Resuelve IDs de planes (ej. "41, 42, 52, 51") a nombres legibles.
    /// </summary>
    private async Task<string?> ResolverPlanesSiIdsAsync(string? plan, CancellationToken cancellationToken)
    {
        var resolver = _serviceProvider.GetService<IResolverNombresPlanesServicio>();
        if (resolver == null || string.IsNullOrWhiteSpace(plan))
        {
            return plan;
        }
        return await resolver.ResolverNombresPlanesAsync(plan, cancellationToken);
    }

    private static string? BuscarNombreEnFiltrosNombres(System.Text.Json.JsonElement filtrosNombres, params string[] nombresPosibles)
    {
        foreach (var nombre in nombresPosibles)
        {
            if (filtrosNombres.TryGetProperty(nombre, out var el) && el.ValueKind != System.Text.Json.JsonValueKind.Null)
            {
                var v = NormalizarValorFiltro(el);
                if (!string.IsNullOrWhiteSpace(v)) return v;
            }
        }
        return null;
    }

    /// <summary>
    /// Extrae el filtro de grupo de productos del JsonElement.
    /// Incluye "grupoProducto" (singular) que envía el frontend de cancelaciones.
    /// </summary>
    private static string? ExtraerGrupoProductos(System.Text.Json.JsonElement filtros)
    {
        return BuscarYNormalizarValor(filtros, NombresFiltroGrupoProductos);
    }

    /// <summary>
    /// Extrae el filtro de productos del JsonElement, buscando en diferentes variaciones del nombre.
    /// </summary>
    private static string? ExtraerProductos(System.Text.Json.JsonElement filtros)
    {
        return BuscarYNormalizarValor(filtros, NombresFiltroProductos);
    }

    /// <summary>
    /// Extrae el filtro de plan del JsonElement.
    /// </summary>
    private static string? ExtraerPlan(System.Text.Json.JsonElement filtros)
    {
        return BuscarYNormalizarValor(filtros, NombresFiltroPlan);
    }

    /// <summary>
    /// Verifica si un valor de filtro es "Todos" (case-insensitive).
    /// </summary>
    private static bool EsTodos(string? valor)
    {
        return !string.IsNullOrWhiteSpace(valor) &&
               valor.Equals(ValorFiltroTodos, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Extrae filtros de zonificación preservando la clave técnica para resolución vía Usuarios gRPC.
    /// </summary>
    private static List<(string Clave, string Etiqueta, string Valor)> ExtraerFiltrosZonificacionConClaves(System.Text.Json.JsonElement filtros)
    {
        var resultado = new List<(string Clave, string Etiqueta, string Valor)>();

        if (filtros.TryGetProperty("filtrosDinamicos", out var fd) && fd.ValueKind == System.Text.Json.JsonValueKind.Object)
        {
            AgregarFiltrosZonificacionDesdeJsonConClaves(fd, resultado);
        }

        if (resultado.Count == 0)
        {
            AgregarFiltrosZonificacionDesdeJsonConClaves(filtros, resultado, excluirEstándar: true);
        }

        return resultado;
    }

    /// <summary>
    /// Nombre para mostrar en Excel cuando el filtro es sucursal (o variantes zona/sucursal, zona_sucursal, zonasucursal).
    /// </summary>
    private const string NombreFiltroSucursal = "Sucursal";

    /// <summary>
    /// Mapea el nombre técnico del filtro al nombre para mostrar en Excel.
    /// Cuando el front envía "Zona/sucursal" se muestra como "Sucursal".
    /// </summary>
    private static string ObtenerNombreFiltroParaMostrar(string clave)
    {
        var claveLower = clave.ToLowerInvariant();
        return claveLower switch
        {
            "region" => "Región",
            "zona" => "Zona",
            "sucursal" => NombreFiltroSucursal,
            "zona/sucursal" => NombreFiltroSucursal,
            "zona_sucursal" => NombreFiltroSucursal,
            "zonasucursal" => NombreFiltroSucursal,
            "agencia" => "Agencia",
            "provincia" => "Provincia",
            "ciudad" => "Ciudad",
            ClavesFiltros.ASESOR => EtiquetaFiltroAsesor,
            _ => FormatearNombrePropiedad(clave)
        };
    }

    /// <summary>
    /// Encabezado en mayúsculas para columnas dinámicas (claves del JSON en <c>DescripcionJson</c>),
    /// reutilizando los mismos nombres legibles que la sección de filtros para conservar tildes en español (p. ej. REGIÓN).
    /// </summary>
    /// <param name="clave">Nombre de la propiedad en el JSON (p. ej. <c>region</c>, <c>zona</c>).</param>
    private static string ObtenerEncabezadoColumnaDinamica(string clave)
    {
        if (string.IsNullOrWhiteSpace(clave))
        {
            return clave;
        }

        return ObtenerNombreFiltroParaMostrar(clave).ToUpperInvariant();
    }

    private static string FormatearNombrePropiedad(string clave)
    {
        if (string.IsNullOrWhiteSpace(clave)) return clave;
        return char.ToUpperInvariant(clave[0]) + (clave.Length > 1 ? clave[1..].ToLowerInvariant() : string.Empty);
    }

    /// <summary>
    /// Claves conocidas de filtros de zonificación (para extraer de la raíz).
    /// Incluye "zona/sucursal" (puede venir del front como Zona/sucursal; en Excel se muestra como Sucursal).
    /// </summary>
    private static readonly HashSet<string> ClavesZonificacion = new(StringComparer.OrdinalIgnoreCase)
    {
        "region", "zona", "sucursal", "zona/sucursal", "zona_sucursal", "zonasucursal", "agencia", "provincia", "ciudad", ClavesFiltros.ASESOR
    };

    /// <summary>
    /// Extrae filtros de zonificación preservando la clave técnica para resolución de nombres.
    /// </summary>
    private static void AgregarFiltrosZonificacionDesdeJsonConClaves(
        System.Text.Json.JsonElement elemento,
        List<(string Clave, string Etiqueta, string Valor)> resultado,
        bool excluirEstándar = false)
    {
        var filtrosExcluidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "fechaDesde", "fechaHasta", "tipoFecha", ClavesFiltros.GRUPO_PRODUCTO, ClavesFiltros.GRUPOS_PRODUCTO, ClavesFiltros.GRUPO_PRODUCTOS,
            ClavesFiltros.PRODUCTOS, ClavesFiltros.PLAN, ClavesFiltros.PLANES, "sponsors", ClavesFiltros.VENDEDORES, "tipoReporte", "tipoCancelacion",
            "zonificacion", "zonificaciones", "filtrosDinamicos", ClavesFiltros.FILTROS_NOMBRES,
            "estado",  // No mostrar en Excel al descargar: el usuario no quiere ver el filtro Estado en el reporte exportado
            ClavesFiltros.GRUPO_ESTADO, ClavesFiltros.GRUPOS_ESTADO, ClavesFiltros.TRANSACCION, ClavesFiltros.ESTADO_SINIESTRO  // Extraídos y mostrados explícitamente con etiquetas "Grupo de Estado" y "Transacción"
        };

        foreach (var prop in elemento.EnumerateObject())
        {
            if (prop.Value.ValueKind == System.Text.Json.JsonValueKind.Null) continue;
            if (excluirEstándar)
            {
                if (filtrosExcluidos.Contains(prop.Name)) continue;
                if (!ClavesZonificacion.Contains(prop.Name)) continue;
            }

            var valor = NormalizarValorFiltro(prop.Value);
            if (!string.IsNullOrWhiteSpace(valor))
            {
                var etiqueta = ObtenerNombreFiltroParaMostrar(prop.Name);
                resultado.Add((prop.Name, etiqueta, valor));
            }
        }
    }

    /// <summary>
    /// Busca un valor en el JsonElement usando una lista de nombres posibles y lo normaliza.
    /// </summary>
    private static string? BuscarYNormalizarValor(System.Text.Json.JsonElement filtros, string[] nombresPosibles)
    {
        foreach (var nombre in nombresPosibles)
        {
            if (filtros.TryGetProperty(nombre, out var elemento) && elemento.ValueKind != System.Text.Json.JsonValueKind.Null)
            {
                return NormalizarValorFiltro(elemento);
            }
        }

        return null;
    }

    /// <summary>
    /// Normaliza un valor de filtro: lo convierte a string y retorna null si está vacío.
    /// </summary>
    private static string? NormalizarValorFiltro(System.Text.Json.JsonElement elemento)
    {
        var valor = ConvertirValorFiltroAString(elemento);
        return string.IsNullOrWhiteSpace(valor) ? null : valor;
    }

    private TRequest DeserializarFiltros<TRequest>(System.Text.Json.JsonElement filtros) where TRequest : class
    {
        try
        {
            var request = JsonSerializer.Deserialize<TRequest>(filtros.GetRawText(), _jsonOptions);

            if (request == default(TRequest))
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

    private static IReporte CrearReporte<TItem>(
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
            TipoReporte.DetallePagos => new ReporteDetallePagos(
                titulo,
                datos.Cast<Reportes.Aplicacion.DTOs.ReporteDetallePagosItemDto>().ToList(),
                logo,
                fechaDesde,
                fechaHasta),
            TipoReporte.DetallePagosGrupales => new ReporteDetallePagosGrupales(
                titulo,
                datos.Cast<Reportes.Aplicacion.DTOs.ReporteDetallePagosGrupalesItemDto>().ToList(),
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
                    datos.Cast<Reportes.Aplicacion.DTOs.ReporteMovimientoAgenciasItemDto>()
                     .Select(d => {
                         if (!string.IsNullOrEmpty(d.Sucursal))
                         {
                             // Limpiar sufijos numéricos al final del nombre de la agencia (ej: "AG. GRANADOS 2" -> "AG. GRANADOS")
                             d.Sucursal = SucursalRegex().Replace(d.Sucursal, "");
                         }
                         return d;
                     }).ToList(),
                logo,
                fechaDesde,
                fechaHasta),
            TipoReporte.Siniestros => new ReporteSiniestros(
                titulo,
                datos.Cast<Reportes.Aplicacion.DTOs.ReporteSiniestrosItemDto>().ToList(),
                logo,
                fechaDesde,
                fechaHasta),
            TipoReporte.LiquidacionResumen => new ReporteLiquidacionResumen(
                titulo,
                datos.Cast<Reportes.Aplicacion.DTOs.ReporteLiquidacionResumenItemDto>().ToList(),
                logo,
                fechaDesde,
                fechaHasta),
            TipoReporte.LiquidacionMensualProducto => new ReporteLiquidacionMensualProducto(
                titulo,
                datos.Cast<Reportes.Aplicacion.DTOs.ReporteLiquidacionMensualProductoItemDto>().ToList(),
                logo,
                fechaDesde,
                fechaHasta),
            TipoReporte.LiquidacionDistribucionPrimas => new ReporteLiquidacionDistribucionPrimas(
                titulo,
                datos.Cast<Reportes.Aplicacion.DTOs.ReporteLiquidacionDistribucionPrimasItemDto>().ToList(),
                logo,
                fechaDesde,
                fechaHasta),
            TipoReporte.Digitalizacion => new ReporteDigitalizacion(
                titulo,
                datos.Cast<Reportes.Aplicacion.DTOs.ReporteDigitalizacionItemDto>().ToList(),
                logo,
                fechaDesde,
                fechaHasta),
            TipoReporte.Requerimientos => new ReporteRequerimientos(
                titulo,
                datos.Cast<Reportes.Aplicacion.DTOs.ReporteRequerimientosItemDto>().ToList(),
                logo,
                fechaDesde,
                fechaHasta),
            _ => throw new NotSupportedException($"No se puede crear reporte para el tipo '{tipoReporte}'")
        };
    }

    private static DateTime? ExtraerFechaDesde<TRequest>(TRequest filtros)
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

    private static DateTime? ExtraerFechaHasta<TRequest>(TRequest filtros)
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
        if (RequiereColumnasDinamicas(tipoReporte))
        {
            ProcesarYAgregarTablaConColumnasDinamicas(builder, datos, columnMappings);
        }
        else
        {
            builder.AddTable(datos, columnMappings);
        }
    }

    /// <summary>
    /// Verifica si el tipo de reporte requiere procesamiento de columnas dinámicas.
    /// </summary>
    private static bool RequiereColumnasDinamicas(TipoReporte tipoReporte)
    {
        return TiposReporteConColumnasDinamicas.Contains(tipoReporte);
    }

    /// <summary>
    /// Procesa los datos con columnas dinámicas y agrega la tabla al builder.
    /// </summary>
    private void ProcesarYAgregarTablaConColumnasDinamicas<TItem>(
        IReporteBuilder builder,
        List<TItem> datos,
        Dictionary<string, string>? columnMappings)
    {
        var servicioColumnasDinamicas = _serviceProvider.GetRequiredService<ProcesarColumnasDinamicasService>();
        var datosProcesados = servicioColumnasDinamicas.ProcesarConColumnasDinamicas(datos, "DescripcionJson");

        if (datosProcesados == null || datosProcesados.Count == 0)
        {
            builder.AddTable(datos, columnMappings);
            return;
        }

        var mapeoFinal = ConstruirMapeoFinal<TItem>(datosProcesados, columnMappings);
        AgregarTablaConReflexion(builder, datosProcesados, mapeoFinal);
    }

    /// <summary>
    /// Construye el mapeo final combinando el mapeo de atributos con las columnas dinámicas y el mapeo personalizado.
    /// </summary>
    private static Dictionary<string, string> ConstruirMapeoFinal<TItem>(
        List<ExpandoObject> datosProcesados,
        Dictionary<string, string>? columnMappings)
    {
        var mapeoNombres = GenerarMapeoNombresDesdeAtributos<TItem>();
        AgregarColumnasDinamicasAlMapeo(mapeoNombres, datosProcesados);

        var mapeoFinal = new Dictionary<string, string>(mapeoNombres, StringComparer.OrdinalIgnoreCase);
        AplicarMapeoPersonalizado(mapeoFinal, columnMappings);

        return mapeoFinal;
    }

    /// <summary>
    /// Agrega las columnas dinámicas al mapeo de nombres.
    /// </summary>
    private static void AgregarColumnasDinamicasAlMapeo(
        Dictionary<string, string> mapeoNombres,
        List<ExpandoObject> datosProcesados)
    {
        var primerRegistro = datosProcesados.FirstOrDefault() as IDictionary<string, object>;
        if (primerRegistro == null)
        {
            return;
        }

        var columnasDinamicas = primerRegistro.Keys
            .Where(clave => !mapeoNombres.ContainsKey(clave));

        foreach (var clave in columnasDinamicas)
        {
            mapeoNombres[clave] = ObtenerEncabezadoColumnaDinamica(clave);
        }
    }

    /// <summary>
    /// Aplica el mapeo personalizado del request al mapeo final (el del request tiene prioridad).
    /// </summary>
    private static void AplicarMapeoPersonalizado(
        Dictionary<string, string> mapeoFinal,
        Dictionary<string, string>? columnMappings)
    {
        if (columnMappings == null)
        {
            return;
        }

        foreach (var kvp in columnMappings)
        {
            mapeoFinal[kvp.Key] = kvp.Value;
        }
    }

    /// <summary>
    /// Agrega la tabla al builder usando reflexión para invocar el método genérico con ExpandoObject.
    /// </summary>
    private static void AgregarTablaConReflexion(
        IReporteBuilder builder,
        List<ExpandoObject> datosProcesados,
        Dictionary<string, string> mapeoFinal)
    {
        var metodoAddTable = typeof(IReporteBuilder).GetMethod("AddTable");
        if (metodoAddTable == null)
        {
            return;
        }

        var metodoGenerico = metodoAddTable.MakeGenericMethod(typeof(ExpandoObject));
        metodoGenerico.Invoke(builder, new object[] { datosProcesados, mapeoFinal });
    }

    /// <summary>
    /// Genera un diccionario de mapeo de nombres de propiedades a nombres de columnas
    /// basado en los atributos ExcelColumnAttribute del tipo.
    /// </summary>
    /// <typeparam name="T">Tipo del DTO</typeparam>
    /// <returns>Diccionario con mapeo de nombres de propiedades a nombres de columnas</returns>
    private static Dictionary<string, string> GenerarMapeoNombresDesdeAtributos<T>()
    {
        var tipo = typeof(T);
        var propiedades = tipo.GetProperties(BindingFlags.Public | BindingFlags.Instance);
        var mapeo = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var propiedad in propiedades)
        {
            var atributo = propiedad.GetCustomAttribute<ExcelColumnAttribute>();
            if (atributo != null && !string.IsNullOrWhiteSpace(atributo.Name))
            {
                // Mapear el nombre de la propiedad C# al nombre del atributo ExcelColumn
                mapeo[propiedad.Name] = atributo.Name;
            }
        }

        return mapeo;
    }
}

