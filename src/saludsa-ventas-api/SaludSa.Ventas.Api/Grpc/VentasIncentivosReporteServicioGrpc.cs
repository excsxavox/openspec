using System.Globalization;
using System.Text.Json;
using Grpc.Core;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.VentasIncentivosReporte;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Api.Grpc;

/// <summary>
/// Servidor gRPC: expone el resumen de incentivos para exportación (sin paginación).
/// El RPC <c>ConsultarResumenIncentivosVentasMensualParaExportacion</c> delega en
/// <see cref="IConsultarResumenIncentivosVentasPorPeriodoCasoDeUso"/> (periodos de 1, 3 o 12 meses calendario), alineado con
/// <c>POST api/ventas/v1/resumen-incentivos-ventas/consultar</c>.
/// Sin <c>[Authorize]</c>: consumo previsto desde API Reportes en red interna (mismo criterio que otros gRPC de integración).
/// </summary>
public sealed class VentasIncentivosReporteServicioGrpc
    : global::SaludSa.Compartido.Grpc.VentasIncentivosReporte.VentasIncentivosReporte.VentasIncentivosReporteBase
{
    private const string MensajeExportacionRequiereFlujoEjecutivo =
        "La exportación Excel del flujo ejecutivo requiere la misma solicitud que la vista resumen por agencia/sucursal: use resumen por sucursal (sin modo detalle por vendedor).";

    private static readonly JsonSerializerOptions OpcionesJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    private static readonly JsonSerializerOptions OpcionesJsonConsultaPorAgencia = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly JsonSerializerOptions OpcionesJsonResumenVentasMensual = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IConsultarReporteIncentivosCasoDeUso _consultarReporteIncentivosCasoDeUso;
    private readonly IConsultarIncentivosPorAgenciaCasoDeUso _consultarIncentivosPorAgenciaCasoDeUso;
    private readonly IConsultarResumenIncentivosVentasPorPeriodoCasoDeUso _consultarResumenIncentivosVentasPorPeriodoCasoDeUso;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el servicio gRPC de reporte de incentivos.
    /// </summary>
    public VentasIncentivosReporteServicioGrpc(
        IConsultarReporteIncentivosCasoDeUso consultarReporteIncentivosCasoDeUso,
        IConsultarIncentivosPorAgenciaCasoDeUso consultarIncentivosPorAgenciaCasoDeUso,
        IConsultarResumenIncentivosVentasPorPeriodoCasoDeUso consultarResumenIncentivosVentasPorPeriodoCasoDeUso,
        ILoggerPort loggerEventGrid)
    {
        _consultarReporteIncentivosCasoDeUso = consultarReporteIncentivosCasoDeUso
            ?? throw new ArgumentNullException(nameof(consultarReporteIncentivosCasoDeUso));
        _consultarIncentivosPorAgenciaCasoDeUso = consultarIncentivosPorAgenciaCasoDeUso
            ?? throw new ArgumentNullException(nameof(consultarIncentivosPorAgenciaCasoDeUso));
        _consultarResumenIncentivosVentasPorPeriodoCasoDeUso = consultarResumenIncentivosVentasPorPeriodoCasoDeUso
            ?? throw new ArgumentNullException(nameof(consultarResumenIncentivosVentasPorPeriodoCasoDeUso));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public override async Task<ConsultarResumenIncentivosPuntosExportacionRespuesta> ConsultarResumenIncentivosPuntosParaExportacion(
        ConsultarResumenIncentivosPuntosExportacionSolicitud request,
        ServerCallContext context)
    {
        try
        {
            var companiaId = request.CompaniaId?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(companiaId))
                throw new RpcException(new Status(StatusCode.InvalidArgument, "compania_id es requerido."));

            var codigoIncentivo = request.CodigoIncentivo?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(codigoIncentivo))
                throw new RpcException(new Status(StatusCode.InvalidArgument, "codigo_incentivo es requerido."));

            var contexto = new ContextoReporteIncentivosDto
            {
                FechaInicio = ParseFechaOpcional(request.FechaInicioIso),
                FechaFin = ParseFechaOpcional(request.FechaFinIso),
                IdCompania = companiaId,
                IdTenant = string.IsNullOrWhiteSpace(request.IdTenant) ? null : request.IdTenant.Trim(),
                CodigoPerfil = string.IsNullOrWhiteSpace(request.CodigoPerfil) ? null : request.CodigoPerfil.Trim(),
                IdLugar = request.IdLugar.Count > 0 ? request.IdLugar.ToList() : null,
                Vendedores = request.Vendedores.Count > 0 ? request.Vendedores.ToList() : null,
                Gerentes = request.Gerentes.Count > 0 ? request.Gerentes.ToList() : null,
                Pagina = null,
                TamanoPagina = null
            };

            var resultado = await _consultarReporteIncentivosCasoDeUso
                .EjecutarAsync(companiaId, codigoIncentivo, contexto, context.CancellationToken)
                .ConfigureAwait(false);

            var datosJson = JsonSerializer.Serialize(resultado.Datos, OpcionesJson);
            return new ConsultarResumenIncentivosPuntosExportacionRespuesta { DatosJson = datosJson };
        }
        catch (Exception ex)
        {
            throw CrearRpcExceptionDesdeExcepcion(
                ex,
                "gRPC resumen incentivos exportación",
                "Error al consultar resumen de incentivos.");
        }
    }

    /// <inheritdoc />
    public override async Task<ObtenerDatosExportacionIncentivosPorAgenciaRespuesta> ObtenerDatosExportacionIncentivosPorAgenciaFlujoEjecutivo(
        ObtenerDatosExportacionIncentivosPorAgenciaSolicitud request,
        ServerCallContext context)
    {
        try
        {
            var solicitud = DeserializarSolicitudConsultaPorAgencia(request.SolicitudConsultaJson);
            NormalizarIdentificadoresCompaniaEnSolicitud(solicitud);
            PrepararSolicitudParaExportacionFlujoEjecutivo(solicitud);

            var resultado = await _consultarIncentivosPorAgenciaCasoDeUso
                .EjecutarAsync(solicitud, context.CancellationToken)
                .ConfigureAwait(false);

            return ConstruirRespuestaExportacionIncentivosPorAgencia(resultado, solicitud);
        }
        catch (Exception ex)
        {
            throw CrearRpcExceptionDesdeExcepcion(
                ex,
                "gRPC incentivos por agencia (flujo ejecutivo)",
                "Error al obtener datos de exportación incentivos por agencia.",
                "solicitud_consulta_json no es JSON válido.");
        }
    }

    /// <inheritdoc />
    public override async Task<ConsultarResumenIncentivosVentasMensualExportacionRespuesta> ConsultarResumenIncentivosVentasMensualParaExportacion(
        ConsultarResumenIncentivosVentasMensualExportacionSolicitud request,
        ServerCallContext context)
    {
        try
        {
            var solicitudHttp = DeserializarSolicitudResumenVentasMensual(request.SolicitudConsultaJson);
            solicitudHttp.Pagina = null;
            solicitudHttp.TamanoPagina = null;

            var solicitudDto = new ConsultarResumenIncentivosVentasMensualSolicitudDto
            {
                IdCompania = solicitudHttp.IdCompania,
                FechaInicio = solicitudHttp.FechaInicio,
                FechaFin = solicitudHttp.FechaFin,
                Vendedores = solicitudHttp.Vendedores,
                Gerentes = solicitudHttp.Gerentes,
                Lugar = solicitudHttp.Lugar,
                CodigoPerfil = solicitudHttp.CodigoPerfil,
                Pagina = null,
                TamanoPagina = null,
                CodigoIncentivoParametros = solicitudHttp.CodigoIncentivoParametros
            };

            var resultado = await _consultarResumenIncentivosVentasPorPeriodoCasoDeUso
                .EjecutarAsync(solicitudDto, context.CancellationToken)
                .ConfigureAwait(false);

            var filtros = ResumenIncentivosVentasMensualFiltrosExportacionHelper.Construir(solicitudHttp);
            var datosJson = JsonSerializer.Serialize(resultado.Datos, OpcionesJson);

            return new ConsultarResumenIncentivosVentasMensualExportacionRespuesta
            {
                DatosJson = datosJson,
                FiltrosJson = JsonSerializer.Serialize(filtros),
                SponsorId = string.IsNullOrWhiteSpace(solicitudHttp.IdCompania) ? string.Empty : solicitudHttp.IdCompania.Trim(),
                FechaDesdeIso = solicitudHttp.FechaInicio.ToString("O", CultureInfo.InvariantCulture),
                FechaHastaIso = solicitudHttp.FechaFin.ToString("O", CultureInfo.InvariantCulture)
            };
        }
        catch (Exception ex)
        {
            throw CrearRpcExceptionDesdeExcepcion(
                ex,
                "gRPC resumen incentivos ventas mensual",
                "Error al consultar resumen de incentivos por ventas mensual.",
                "solicitud_consulta_json no es JSON válido.");
        }
    }

    /// <summary>
    /// Valida y deserializa el JSON de la solicitud de resumen mensual incentivos por ventas.
    /// </summary>
    /// <param name="solicitudConsultaJson">Cuerpo JSON recibido por gRPC.</param>
    /// <returns>Solicitud materializada.</returns>
    /// <exception cref="RpcException">Cuando falta el JSON o no es válido.</exception>
    private ConsultarResumenIncentivosVentasMensualRequest DeserializarSolicitudResumenVentasMensual(string? solicitudConsultaJson)
    {
        if (string.IsNullOrWhiteSpace(solicitudConsultaJson))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "solicitud_consulta_json es requerido."));
        }

        return JsonSerializer.Deserialize<ConsultarResumenIncentivosVentasMensualRequest>(
            solicitudConsultaJson,
            OpcionesJsonResumenVentasMensual) ?? new ConsultarResumenIncentivosVentasMensualRequest();
    }

    /// <summary>
    /// Valida y deserializa el JSON de la solicitud de consulta por agencia.
    /// </summary>
    /// <param name="solicitudConsultaJson">Cuerpo JSON recibido por gRPC.</param>
    /// <returns>Solicitud materializada.</returns>
    /// <exception cref="RpcException">Cuando falta el JSON o no es válido.</exception>
    private ConsultarIncentivosPorAgenciaRequest DeserializarSolicitudConsultaPorAgencia(string? solicitudConsultaJson)
    {
        if (string.IsNullOrWhiteSpace(solicitudConsultaJson))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "solicitud_consulta_json es requerido."));
        }

        return JsonSerializer.Deserialize<ConsultarIncentivosPorAgenciaRequest>(
            solicitudConsultaJson,
            OpcionesJsonConsultaPorAgencia) ?? new ConsultarIncentivosPorAgenciaRequest();
    }

    /// <summary>
    /// Sincroniza <see cref="ConsultarIncentivosPorAgenciaRequest.IdCompania"/> y <c>CompaniaId</c> cuando uno viene vacío.
    /// </summary>
    private static void NormalizarIdentificadoresCompaniaEnSolicitud(ConsultarIncentivosPorAgenciaRequest solicitud)
    {
        if (string.IsNullOrEmpty(solicitud.IdCompania))
        {
            solicitud.IdCompania = solicitud.CompaniaId;
        }

        if (string.IsNullOrEmpty(solicitud.CompaniaId) && !string.IsNullOrEmpty(solicitud.IdCompania))
        {
            solicitud.CompaniaId = solicitud.IdCompania;
        }
    }

    /// <summary>
    /// Aplica filtros dinámicos, valida el modo flujo ejecutivo y anula la paginación para exportación.
    /// </summary>
    /// <exception cref="RpcException">Cuando la solicitud no corresponde al resumen por agencia requerido.</exception>
    private static void PrepararSolicitudParaExportacionFlujoEjecutivo(ConsultarIncentivosPorAgenciaRequest solicitud)
    {
        FiltrosIncentivosPorAgenciaHelper.AplicarFiltrosDinamicos(solicitud);

        if (!IncentivosPorAgenciaDetalleVentasHelper.DebeIncluirResumenVentasPorAgencia(solicitud))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, MensajeExportacionRequiereFlujoEjecutivo));
        }

        solicitud.Pagina = null;
        solicitud.TamanoPagina = null;
    }

    /// <summary>
    /// Arma la respuesta gRPC con datos, filtros serializados y fechas en ISO cuando existen.
    /// </summary>
    private static ObtenerDatosExportacionIncentivosPorAgenciaRespuesta ConstruirRespuestaExportacionIncentivosPorAgencia(
        ConsultarIncentivosPorAgenciaConsultaSalidaDto salida,
        ConsultarIncentivosPorAgenciaRequest solicitud)
    {
        var filtros = IncentivosPorAgenciaFiltrosExportacionHelper.Construir(solicitud);
        var sponsorIdCabecera = !string.IsNullOrWhiteSpace(solicitud.IdTenant)
            ? solicitud.IdTenant
            : solicitud.CompaniaId;

        var respuesta = new ObtenerDatosExportacionIncentivosPorAgenciaRespuesta
        {
            DatosJson = JsonSerializer.Serialize(salida, OpcionesJson),
            FiltrosJson = JsonSerializer.Serialize(filtros),
            SponsorId = sponsorIdCabecera ?? string.Empty
        };

        if (solicitud.FechaInicio.HasValue)
        {
            respuesta.FechaDesdeIso = solicitud.FechaInicio.Value.ToString("O", CultureInfo.InvariantCulture);
        }

        if (solicitud.FechaFin.HasValue)
        {
            respuesta.FechaHastaIso = solicitud.FechaFin.Value.ToString("O", CultureInfo.InvariantCulture);
        }

        return respuesta;
    }

    /// <summary>
    /// Registra la excepción y la convierte en <see cref="RpcException"/> (o devuelve la misma instancia si ya lo es).
    /// </summary>
    /// <param name="ex">Excepción capturada.</param>
    /// <param name="etiquetaLog">Prefijo del mensaje de log.</param>
    /// <param name="mensajeErrorInterno">Texto del cliente cuando el error es genérico (500).</param>
    /// <param name="mensajeJsonInvalido">Si <paramref name="ex"/> es <see cref="JsonException"/>, mensaje de argumento inválido; opcional.</param>
    private RpcException CrearRpcExceptionDesdeExcepcion(
        Exception ex,
        string etiquetaLog,
        string mensajeErrorInterno,
        string? mensajeJsonInvalido = null)
    {
        if (ex is RpcException rpc)
        {
            return rpc;
        }

        if (ex is JsonException jsonEx && !string.IsNullOrEmpty(mensajeJsonInvalido))
        {
            _loggerEventGrid.Error($"{etiquetaLog}: JSON de solicitud inválido", jsonEx);
            return new RpcException(new Status(StatusCode.InvalidArgument, mensajeJsonInvalido));
        }

        var prefijoLog = ex switch
        {
            UnauthorizedAccessException => $"{etiquetaLog}: no autorizado",
            ValidacionDominioException => $"{etiquetaLog}: validación dominio",
            InvalidOperationException => $"{etiquetaLog}: validación",
            ErrorOperacionException => $"{etiquetaLog}: error operación",
            _ => etiquetaLog
        };
        _loggerEventGrid.Error(prefijoLog, ex);

        return new RpcException(ex switch
        {
            UnauthorizedAccessException u => new Status(StatusCode.PermissionDenied, u.Message),
            ValidacionDominioException v => new Status(StatusCode.InvalidArgument, v.Message),
            InvalidOperationException i => new Status(StatusCode.InvalidArgument, i.Message),
            ErrorOperacionException e => new Status(StatusCode.Internal, e.Message),
            _ => new Status(StatusCode.Internal, mensajeErrorInterno)
        });
    }

    private static DateTime? ParseFechaOpcional(string? iso)
    {
        if (string.IsNullOrWhiteSpace(iso))
            return null;
        if (DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt))
            return dt;
        return null;
    }
}
