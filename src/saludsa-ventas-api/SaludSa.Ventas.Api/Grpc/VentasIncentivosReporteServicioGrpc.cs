using System.Globalization;
using System.Text.Json;
using Grpc.Core;
using SaludSa.Compartido.Aplicacion.Incentivos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.VentasIncentivosReporte;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;
using SaludSa.Ventas.Api.PuntosFinales.Venta.v1;
using SaludSa.Ventas.Api.Servicios.Incentivos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Api.Grpc;

/// <summary>
/// Servidor gRPC para exportación desde Reportes: incentivos por agencia (flujo ejecutivo) y resumen incentivos por ventas.
/// El RPC <c>ConsultarResumenIncentivosVentasMensualParaExportacion</c> delega en
/// <see cref="IConsultarResumenIncentivosVentasPorPeriodoCasoDeUso"/> (periodos de 1, 3 o 12 meses calendario), alineado con
/// <c>POST api/ventas/v1/resumen-incentivos-ventas/consultar</c>.
/// El RPC <c>ConsultarIncentivoMisVentasParaExportacion</c> usa
/// <see cref="IConsultarIncentivoMisVentasRespuestaOrquestadorServicio"/> (misma respuesta que
/// <c>POST api/ventas/v1/incentivo-mis-ventas/consultar</c> sin paginación ni detalle de cobros por celda).
/// El RPC <c>ObtenerDatosExportacionIncentivosPorPuntosConsultaYTotal</c> usa
/// <see cref="IIncentivosPorPuntosConsultaAgenciaTablaServicio"/> (misma data que
/// <c>POST .../incentivos-por-puntos/consultar</c> y <c>.../consultar-total</c> sin paginación en consultar).
/// El RPC <c>ObtenerDatosExportacionIncentivosPorVentasConsultaYTotal</c> usa
/// <see cref="IConsultarIncentivosPorAgenciaCasoDeUso"/> con precarga sin CUB (misma data que
/// <c>POST .../incentivos-por-ventas/consultar</c> y <c>.../consultar-total</c> sin paginación en consultar).
/// Sin <c>[Authorize]</c>: consumo previsto desde API Reportes en red interna (mismo criterio que otros gRPC de integración).
/// </summary>
public sealed class VentasIncentivosReporteServicioGrpc
    : global::SaludSa.Compartido.Grpc.VentasIncentivosReporte.VentasIncentivosReporte.VentasIncentivosReporteBase
{
    private const string MensajeExportacionRequiereFlujoEjecutivo =
        "La exportación Excel del flujo ejecutivo requiere la misma solicitud que la vista resumen por agencia/sucursal: use resumen por sucursal (sin modo detalle por vendedor).";

    private const string DetalleRpcSolicitudConsultaJsonNoValido =
        "solicitud_consulta_json no es JSON válido.";

    private const string MensajeRpcSolicitudConsultaJsonRequerido =
        "solicitud_consulta_json es requerido.";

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

    private static readonly JsonSerializerOptions OpcionesJsonMisVentasSolicitud = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IConsultarIncentivosPorAgenciaCasoDeUso _consultarIncentivosPorAgenciaCasoDeUso;
    private readonly IConsultarResumenIncentivosVentasPorPeriodoCasoDeUso _consultarResumenIncentivosVentasPorPeriodoCasoDeUso;
    private readonly IConsultarIncentivoMisVentasRespuestaOrquestadorServicio _orquestadorIncentivoMisVentas;
    private readonly IIncentivosPorPuntosConsultaAgenciaTablaServicio _incentivosPorPuntosConsultaAgenciaTablaServicio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el servicio gRPC de reporte de incentivos.
    /// </summary>
    public VentasIncentivosReporteServicioGrpc(
        IConsultarIncentivosPorAgenciaCasoDeUso consultarIncentivosPorAgenciaCasoDeUso,
        IConsultarResumenIncentivosVentasPorPeriodoCasoDeUso consultarResumenIncentivosVentasPorPeriodoCasoDeUso,
        IConsultarIncentivoMisVentasRespuestaOrquestadorServicio orquestadorIncentivoMisVentas,
        IIncentivosPorPuntosConsultaAgenciaTablaServicio incentivosPorPuntosConsultaAgenciaTablaServicio,
        ILoggerPort loggerEventGrid)
    {
        _consultarIncentivosPorAgenciaCasoDeUso = consultarIncentivosPorAgenciaCasoDeUso
            ?? throw new ArgumentNullException(nameof(consultarIncentivosPorAgenciaCasoDeUso));
        _consultarResumenIncentivosVentasPorPeriodoCasoDeUso = consultarResumenIncentivosVentasPorPeriodoCasoDeUso
            ?? throw new ArgumentNullException(nameof(consultarResumenIncentivosVentasPorPeriodoCasoDeUso));
        _orquestadorIncentivoMisVentas = orquestadorIncentivoMisVentas
            ?? throw new ArgumentNullException(nameof(orquestadorIncentivoMisVentas));
        _incentivosPorPuntosConsultaAgenciaTablaServicio = incentivosPorPuntosConsultaAgenciaTablaServicio
            ?? throw new ArgumentNullException(nameof(incentivosPorPuntosConsultaAgenciaTablaServicio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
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
                DetalleRpcSolicitudConsultaJsonNoValido);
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

            if (request.Perfiles.Count == 0)
            {
                throw new RpcException(new Status(
                    StatusCode.InvalidArgument,
                    IncentivosExportacionPerfilesValidador.MensajeContratoPerfilesRequerido));
            }

            var entradasPerfilesGrpc = IncentivosExportacionPerfilesGrpcEntradaFabrica.DesdeGrpcReporte(request.Perfiles);
            IncentivosExportacionPerfilesGrpcValidador.AsegurarValidosOThrowRpc(entradasPerfilesGrpc);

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
                CodigoIncentivoParametros = solicitudHttp.CodigoIncentivoParametros,
                Perfiles = entradasPerfilesGrpc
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
                DetalleRpcSolicitudConsultaJsonNoValido);
        }
    }

    /// <inheritdoc />
    public override async Task<ConsultarIncentivoMisVentasParaExportacionRespuesta> ConsultarIncentivoMisVentasParaExportacion(
        ConsultarIncentivoMisVentasParaExportacionSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.SolicitudConsultaJson))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, MensajeRpcSolicitudConsultaJsonRequerido));
            }

            var cuerpo = JsonSerializer.Deserialize<ConsultarIncentivosPorVentasRequest>(
                request.SolicitudConsultaJson,
                OpcionesJsonMisVentasSolicitud) ?? new ConsultarIncentivosPorVentasRequest();

            var solicitudAgencia = IncentivosMisVentasSolicitudPreparacionHelper.PrepararSolicitudAgencia(
                cuerpo,
                _loggerEventGrid);
            solicitudAgencia.Pagina = null;
            solicitudAgencia.TamanoPagina = null;

            var resultado = await _orquestadorIncentivoMisVentas
                .EjecutarAsync(solicitudAgencia, context.CancellationToken)
                .ConfigureAwait(false);

            var filtros = IncentivosPorAgenciaFiltrosExportacionHelper.Construir(solicitudAgencia);
            var sponsorIdCabecera = !string.IsNullOrWhiteSpace(solicitudAgencia.IdTenant)
                ? solicitudAgencia.IdTenant
                : solicitudAgencia.CompaniaId;

            var respuesta = new ConsultarIncentivoMisVentasParaExportacionRespuesta
            {
                DatosJson = JsonSerializer.Serialize(resultado.Respuesta, OpcionesJson),
                FiltrosJson = JsonSerializer.Serialize(filtros),
                SponsorId = sponsorIdCabecera ?? string.Empty
            };

            if (solicitudAgencia.FechaInicio.HasValue)
            {
                respuesta.FechaDesdeIso = solicitudAgencia.FechaInicio.Value.ToString("O", CultureInfo.InvariantCulture);
            }

            if (solicitudAgencia.FechaFin.HasValue)
            {
                respuesta.FechaHastaIso = solicitudAgencia.FechaFin.Value.ToString("O", CultureInfo.InvariantCulture);
            }

            return respuesta;
        }
        catch (Exception ex)
        {
            throw CrearRpcExceptionDesdeExcepcion(
                ex,
                "gRPC incentivo mis ventas exportación",
                "Error al consultar incentivo mis ventas para exportación.",
                DetalleRpcSolicitudConsultaJsonNoValido);
        }
    }

    /// <inheritdoc />
    public override async Task<ObtenerDatosExportacionIncentivosPorPuntosConsultaYTotalRespuesta> ObtenerDatosExportacionIncentivosPorPuntosConsultaYTotal(
        ObtenerDatosExportacionIncentivosPorPuntosConsultaYTotalSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.SolicitudConsultaJson))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, MensajeRpcSolicitudConsultaJsonRequerido));
            }

            var cuerpo = JsonSerializer.Deserialize<ConsultarIncentivosPorVentasRequest>(
                request.SolicitudConsultaJson,
                OpcionesJsonMisVentasSolicitud) ?? new ConsultarIncentivosPorVentasRequest();

            cuerpo.Pagina = null;
            cuerpo.TamanoPagina = null;
            SincronizarIdCompaniaYCompaniaIdVentas(cuerpo);

            var solicitudAgencia = IncentivosPorPuntosConsultarAgenciaTablaHelper.MapearReporteIncentivosAAgencia(cuerpo);
            NormalizarIdentificadoresCompaniaEnSolicitud(solicitudAgencia);

            var plantillaConsultar = IncentivosPorPuntosSolicitudConsultaPreparacionHelper
                .PrepararSolicitudConsultaIncentivosPorPuntosIgualQueConsultarTotal(solicitudAgencia);
            plantillaConsultar.IncluirDesgloseVentasRealizadasPorEjecutivo = true;
            var idsLugarEnOrden = IncentivosPorPuntosConsultarAgenciaTablaHelper.ObtenerIdsLugarValidosEnOrden(plantillaConsultar);
            if ((plantillaConsultar.IdLugar?.Count ?? 0) > 0 && idsLugarEnOrden.Count == 0)
            {
                throw new RpcException(new Status(
                    StatusCode.InvalidArgument,
                    "Si se envía idLugar, cada elemento debe ser un GUID válido de lugar."));
            }

            var dtoConsultar = await _incentivosPorPuntosConsultaAgenciaTablaServicio
                .ConstruirRespuestaConsultarSinPaginacionAsync(
                    plantillaConsultar,
                    idsLugarEnOrden,
                    cuerpo,
                    context.CancellationToken)
                .ConfigureAwait(false);

            var plantillaTotal = IncentivosPorPuntosSolicitudConsultaPreparacionHelper
                .PrepararSolicitudConsultaIncentivosPorPuntosIgualQueConsultarTotal(solicitudAgencia);
            var dtoTotal = await _incentivosPorPuntosConsultaAgenciaTablaServicio
                .ConstruirRespuestaTotalAsync(plantillaTotal, context.CancellationToken)
                .ConfigureAwait(false);

            var filtros = IncentivosPorAgenciaFiltrosExportacionHelper.Construir(plantillaTotal);
            var sponsorIdCabecera = !string.IsNullOrWhiteSpace(plantillaTotal.IdTenant)
                ? plantillaTotal.IdTenant
                : plantillaTotal.CompaniaId;

            var respuesta = new ObtenerDatosExportacionIncentivosPorPuntosConsultaYTotalRespuesta
            {
                DatosConsultarJson = JsonSerializer.Serialize(dtoConsultar, OpcionesJson),
                DatosTotalJson = JsonSerializer.Serialize(dtoTotal, OpcionesJson),
                FiltrosJson = JsonSerializer.Serialize(filtros),
                SponsorId = sponsorIdCabecera ?? string.Empty
            };

            if (plantillaTotal.FechaInicio.HasValue)
            {
                respuesta.FechaDesdeIso = plantillaTotal.FechaInicio.Value.ToString("O", CultureInfo.InvariantCulture);
            }

            if (plantillaTotal.FechaFin.HasValue)
            {
                respuesta.FechaHastaIso = plantillaTotal.FechaFin.Value.ToString("O", CultureInfo.InvariantCulture);
            }

            return respuesta;
        }
        catch (Exception ex)
        {
            throw CrearRpcExceptionDesdeExcepcion(
                ex,
                "gRPC incentivos por puntos consulta y total exportación",
                "Error al obtener datos de exportación incentivos por puntos (consultar + consultar-total).",
                DetalleRpcSolicitudConsultaJsonNoValido);
        }
    }

    /// <inheritdoc />
    public override async Task<ObtenerDatosExportacionIncentivosPorVentasConsultaYTotalRespuesta> ObtenerDatosExportacionIncentivosPorVentasConsultaYTotal(
        ObtenerDatosExportacionIncentivosPorVentasConsultaYTotalSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.SolicitudConsultaJson))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, MensajeRpcSolicitudConsultaJsonRequerido));
            }

            var cuerpo = JsonSerializer.Deserialize<ConsultarIncentivosPorVentasRequest>(
                request.SolicitudConsultaJson,
                OpcionesJsonMisVentasSolicitud) ?? new ConsultarIncentivosPorVentasRequest();

            cuerpo.Pagina = null;
            cuerpo.TamanoPagina = null;

            var solicitudAgencia = IncentivosPorVentasConsultaExportacionHelper.PrepararSolicitudParaConsulta(cuerpo);

            var salidaConsultar = await _consultarIncentivosPorAgenciaCasoDeUso
                .EjecutarAsync(solicitudAgencia, context.CancellationToken)
                .ConfigureAwait(false);

            var dtoConsultar = IncentivosPorVentasConsultaExportacionHelper.MapearConsultarPorVentasRespuesta(
                salidaConsultar,
                solicitudAgencia);
            dtoConsultar.Paginado = null;

            var solicitudSinPaginacion = IncentivosPorVentasConsultaExportacionHelper.ClonarSolicitudSinPaginacion(solicitudAgencia);
            var salidaTotal = await _consultarIncentivosPorAgenciaCasoDeUso
                .EjecutarAsync(solicitudSinPaginacion, context.CancellationToken)
                .ConfigureAwait(false);

            var filaTotales = IncentivosPorVentasConsultaExportacionHelper.ObtenerFilaTotales(salidaTotal.Filas);
            var dtoTotal = filaTotales != null
                ? IncentivosPorVentasConsultarTotalRespuestaDto.DesdeFilaTotales(filaTotales)
                : new IncentivosPorVentasConsultarTotalRespuestaDto { Cumplimiento = "0%" };

            var filtros = IncentivosPorAgenciaFiltrosExportacionHelper.Construir(solicitudSinPaginacion);
            var sponsorIdCabecera = !string.IsNullOrWhiteSpace(solicitudSinPaginacion.IdTenant)
                ? solicitudSinPaginacion.IdTenant
                : solicitudSinPaginacion.CompaniaId;

            var respuesta = new ObtenerDatosExportacionIncentivosPorVentasConsultaYTotalRespuesta
            {
                DatosConsultarJson = JsonSerializer.Serialize(dtoConsultar, OpcionesJson),
                DatosTotalJson = JsonSerializer.Serialize(dtoTotal, OpcionesJson),
                FiltrosJson = JsonSerializer.Serialize(filtros),
                SponsorId = sponsorIdCabecera ?? string.Empty
            };

            if (solicitudSinPaginacion.FechaInicio.HasValue)
            {
                respuesta.FechaDesdeIso = solicitudSinPaginacion.FechaInicio.Value.ToString("O", CultureInfo.InvariantCulture);
            }

            if (solicitudSinPaginacion.FechaFin.HasValue)
            {
                respuesta.FechaHastaIso = solicitudSinPaginacion.FechaFin.Value.ToString("O", CultureInfo.InvariantCulture);
            }

            return respuesta;
        }
        catch (Exception ex)
        {
            throw CrearRpcExceptionDesdeExcepcion(
                ex,
                "gRPC incentivos por ventas consulta y total exportación",
                "Error al obtener datos de exportación incentivos por ventas (consultar + consultar-total).",
                DetalleRpcSolicitudConsultaJsonNoValido);
        }
    }

    private static void SincronizarIdCompaniaYCompaniaIdVentas(ConsultarIncentivosPorVentasRequest solicitud)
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
    /// Valida y deserializa el JSON de la solicitud de resumen mensual incentivos por ventas.
    /// </summary>
    /// <param name="solicitudConsultaJson">Cuerpo JSON recibido por gRPC.</param>
    /// <returns>Solicitud materializada.</returns>
    /// <exception cref="RpcException">Cuando falta el JSON o no es válido.</exception>
    private static ConsultarResumenIncentivosVentasMensualRequest DeserializarSolicitudResumenVentasMensual(string? solicitudConsultaJson)
    {
        if (string.IsNullOrWhiteSpace(solicitudConsultaJson))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, MensajeRpcSolicitudConsultaJsonRequerido));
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
    private static ConsultarIncentivosPorAgenciaRequest DeserializarSolicitudConsultaPorAgencia(string? solicitudConsultaJson)
    {
        if (string.IsNullOrWhiteSpace(solicitudConsultaJson))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, MensajeRpcSolicitudConsultaJsonRequerido));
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

        if (ex is OperationCanceledException)
        {
            return new RpcException(new Status(StatusCode.Cancelled, "Operación cancelada."));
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
            _ => new Status(StatusCode.Internal, mensajeErrorInterno)
        });
    }
}
