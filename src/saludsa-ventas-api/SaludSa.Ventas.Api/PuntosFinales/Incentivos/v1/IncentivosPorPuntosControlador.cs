using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Api.PuntosFinales.Venta.v1;
using SaludSa.Ventas.Api.Servicios.Incentivos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// API de consulta de incentivos por puntos: <see cref="Consultar"/> usa el mismo caso de uso que <see cref="ConsultarTotal"/> con DTO de salida por agencia.
/// Sin <c>idLugar</c>, si hay ventas CUB en el periodo se devuelve una fila por cada <c>IdLugar</c> hallado en esa precarga; si no hay CUB, una sola fila <c>Consolidado</c>.
/// <see cref="ConsultarTotal"/> devuelve la tabla por mes y fila <c>TOTALES</c>; la tubería incluye precarga CUB (primera cuota), a diferencia de <see cref="IncentivosPorVentasControlador"/> que la excluye.
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1/incentivos-por-puntos")]
[Produces("application/json")]
[Tags("Incentivos")]
public class IncentivosPorPuntosControlador : VentasControladorBase
{
    private const string PREFIJO_TRAZA_INCENTIVOS_POR_PUNTOS_CONSULTAR = "[incentivos-por-puntos/consultar] ";

    private const string PrefijoConsolaRendimiento = "[PERF incentivos-por-puntos/consultar] ";

    private const string PrefijoConsolaConsultarTotal = "[PERF incentivos-por-puntos/consultar-total] ";

    private const string MensajeIdLugarSinGuidValido =
        "Si se envía idLugar, cada elemento debe ser un GUID válido de lugar.";

    private const string MensajePaginacionPaginaYTamanoRequeridos =
        "Si se proporciona paginación, ambos 'pagina' y 'tamanoPagina' son requeridos.";

    private readonly IIncentivosPorPuntosConsultaAgenciaTablaServicio _consultaAgenciaTablaServicio;

    /// <summary>
    /// Inicializa el controlador con el caso de uso de tabla por agencia (puntos) y el servicio de Usuarios para etiquetas de lugar.
    /// </summary>
    /// <param name="loggerEventGrid">Logger de eventos.</param>
    /// <param name="consultarIncentivosPorAgenciaCasoDeUso">Caso de uso de tabla mensual por agencia.</param>
    /// <param name="servicioUsuarios">Resolución de nombres y jerarquía de lugares.</param>
    public IncentivosPorPuntosControlador(
        ILoggerPort loggerEventGrid,
        IIncentivosPorPuntosConsultaAgenciaTablaServicio consultaAgenciaTablaServicio)
        : base(loggerEventGrid)
    {
        _consultaAgenciaTablaServicio = consultaAgenciaTablaServicio
            ?? throw new ArgumentNullException(nameof(consultaAgenciaTablaServicio));
    }

    /// <summary>
    /// Consulta incentivos por puntos con la misma tubería que <see cref="ConsultarTotal"/> (presupuesto, CUB, metas) y respuesta por agencia:
    /// vendedores por mes y totales del período. <c>codigoIncentivo</c>, <c>vendedores</c>, <c>gerentes</c> y <c>codigoPerfil</c> del cuerpo de reporte no aplican a esta ruta.
    /// Si se envía uno de <c>pagina</c>/<c>tamanoPagina</c>, deben enviarse ambos (paginación sobre filas de agencia).
    /// Sin <c>idLugar</c>, las filas se derivan de los <c>IdLugar</c> presentes en la precarga CUB del periodo (una fila por agencia con venta CUB).
    /// Cada fila incluye <c>ventasRealizadasPorEjecutivo</c> (misma forma que «Ventas realizadas») filtrada a ese <c>idLugar</c>; la zona figura en <c>textoAgencia</c> (jerarquía padre/hijo).
    /// </summary>
    /// <param name="request">Fechas, compañía, tenant, lista de lugares y opcionalmente paginación.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Filas por <c>idLugar</c> o una fila consolidada.</returns>
    [HttpPost("consultar")]
    [ProducesResponseType(typeof(RespuestaApi<IncentivosPorPuntosConsultarRespuestaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Consultar(
        [FromBody] ConsultarIncentivosPorVentasRequest? request,
        CancellationToken cancellationToken = default)
    {
        request ??= new ConsultarIncentivosPorVentasRequest();

        var errorPaginacion = ValidarPaginacionPaginaYTamano(request);
        if (errorPaginacion is not null)
        {
            return errorPaginacion;
        }

        SincronizarIdCompaniaYCompaniaId(request);

        var solicitudAgencia = IncentivosPorPuntosConsultarAgenciaTablaHelper.MapearReporteIncentivosAAgencia(request);
        SincronizarIdCompaniaYCompaniaId(solicitudAgencia);

        var plantilla = IncentivosPorPuntosSolicitudConsultaPreparacionHelper
            .PrepararSolicitudConsultaIncentivosPorPuntosIgualQueConsultarTotal(solicitudAgencia);
        plantilla.IncluirDesgloseVentasRealizadasPorEjecutivo = true;
        var idsLugarEnOrden = IncentivosPorPuntosConsultarAgenciaTablaHelper.ObtenerIdsLugarValidosEnOrden(plantilla);

        var errorLugares = ValidarGuidsLugarCuandoHayLista(plantilla, idsLugarEnOrden);
        if (errorLugares is not null)
        {
            return errorLugares;
        }

        try
        {
            RegistrarTrazasPipelineConsultar(plantilla, idsLugarEnOrden, request);
            var temporizadorAccion = Stopwatch.StartNew();
            var dto = await _consultaAgenciaTablaServicio
                .ConstruirRespuestaConsultarSinPaginacionAsync(
                    plantilla,
                    idsLugarEnOrden,
                    request,
                    cancellationToken)
                .ConfigureAwait(false);
            temporizadorAccion.Stop();
            Console.WriteLine(
                $"{PrefijoConsolaRendimiento}Controlador: servicio tabla + armado DTO respuesta: {temporizadorAccion.ElapsedMilliseconds} ms | Filas={dto.Filas.Count}");
            return this.Respuesta(
                RespuestaApi<IncentivosPorPuntosConsultarRespuestaDto>.Exito(
                    dto,
                    "Incentivos por puntos consultados exitosamente"));
        }
        catch (UnauthorizedAccessException ex)
        {
            return ManejarErrorAutorizacion(ex, "consultar incentivos por puntos");
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            return ManejarErrorGeneral(ex, "consultar incentivos por puntos");
        }
    }

    private BadRequestObjectResult? ValidarPaginacionPaginaYTamano(ConsultarIncentivosPorVentasRequest request)
    {
        if (request.Pagina.HasValue != request.TamanoPagina.HasValue)
        {
            return BadRequest(MensajePaginacionPaginaYTamanoRequeridos);
        }

        return null;
    }

    private static void SincronizarIdCompaniaYCompaniaId(ConsultarIncentivosPorVentasRequest request)
    {
        if (string.IsNullOrEmpty(request.IdCompania))
        {
            request.IdCompania = request.CompaniaId;
        }

        if (string.IsNullOrEmpty(request.CompaniaId) && !string.IsNullOrEmpty(request.IdCompania))
        {
            request.CompaniaId = request.IdCompania;
        }
    }

    private static void SincronizarIdCompaniaYCompaniaId(ConsultarIncentivosPorAgenciaRequest request)
    {
        if (string.IsNullOrEmpty(request.IdCompania))
        {
            request.IdCompania = request.CompaniaId;
        }

        if (string.IsNullOrEmpty(request.CompaniaId) && !string.IsNullOrEmpty(request.IdCompania))
        {
            request.CompaniaId = request.IdCompania;
        }
    }

    private BadRequestObjectResult? ValidarGuidsLugarCuandoHayLista(
        ConsultarIncentivosPorAgenciaRequest plantilla,
        List<Guid> idsLugarEnOrden)
    {
        if ((plantilla.IdLugar?.Count ?? 0) > 0 && idsLugarEnOrden.Count == 0)
        {
            return BadRequest(MensajeIdLugarSinGuidValido);
        }

        return null;
    }

    private void RegistrarTrazasPipelineConsultar(
        ConsultarIncentivosPorAgenciaRequest plantilla,
        List<Guid> idsLugarEnOrden,
        ConsultarIncentivosPorVentasRequest request)
    {
        var propiedades = new Dictionary<string, string>
        {
            ["FechaInicio"] = plantilla.FechaInicio?.ToString("o") ?? string.Empty,
            ["FechaFin"] = plantilla.FechaFin?.ToString("o") ?? string.Empty,
            ["Periodo"] = plantilla.Periodo ?? string.Empty,
            ["TipoPeriodo"] = plantilla.TipoPeriodo ?? string.Empty,
            ["IdTenant"] = TruncarParaTrazas(plantilla.IdTenant),
            ["IdAffinity"] = plantilla.IdAffinity ?? string.Empty,
            ["IdCompania"] = TruncarParaTrazas(plantilla.IdCompania ?? plantilla.CompaniaId),
            ["CantIdLugarSolicitud"] = (plantilla.IdLugar?.Count ?? 0).ToString(),
            ["IdsLugarResueltos"] = idsLugarEnOrden.Count.ToString(),
            ["ModoEjecucionCasoUso"] = idsLugarEnOrden.Count == 0
                ? "sin_idLugar_explora_y_si_hay_cub_una_fila_por_lugar"
                : "por_lugar_lista_explicita",
            ["UsarEjecutivosDesdePresupuestoIncentivos"] = plantilla.UsarEjecutivosDesdePresupuestoIncentivos.ToString(),
            ["ExcluirCubEnPrecargaIncentivosPorAgencia"] = plantilla.ExcluirCubEnPrecargaIncentivosPorAgencia.ToString(),
            ["IncluirDesgloseVentasRealizadasPorEjecutivo"] = plantilla.IncluirDesgloseVentasRealizadasPorEjecutivo.ToString(),
            ["Pagina"] = request.Pagina?.ToString() ?? string.Empty,
            ["TamanoPagina"] = request.TamanoPagina?.ToString() ?? string.Empty,
            ["PiezasUsadas"] =
                "IConsultarIncentivosPorAgenciaCasoDeUso.EjecutarAsync; IncentivosPorPuntosConsultarAgenciaTablaHelper; IServicioUsuarios (etiquetas lugar)"
        };

        const string tituloEntrada = "Entrada del pipeline tras preparación.";
        LoggerEventGrid.Info(
            PREFIJO_TRAZA_INCENTIVOS_POR_PUNTOS_CONSULTAR + tituloEntrada,
            propiedades);
    }

    private static string TruncarParaTrazas(string? texto, int longitudMaxima = 72)
    {
        if (string.IsNullOrEmpty(texto))
        {
            return string.Empty;
        }

        return texto.Length <= longitudMaxima ? texto : texto[..longitudMaxima];
    }

    /// <summary>
    /// Devuelve la tabla de incentivos por puntos por mes y la fila <c>TOTALES</c> (mismo cuerpo y reglas que <see cref="IncentivosPorAgenciaControlador.Consultar"/>).
    /// El número de ejecutivos por mes proviene de <c>Incentivos.Presupuesto</c> (suma de <c>NumeroVendedores</c> por <c>IdCompania</c> y alcance de lugares de la solicitud).
    /// Ignora <c>pagina</c> y <c>tamanoPagina</c>.
    /// </summary>
    /// <param name="request">Sponsor, fechas, periodo, filtros geográficos y opcionalmente <c>filtrosDinamicos</c>.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns><see cref="IncentivosPorPuntosConsultarTotalRespuestaDto"/> con <c>filas</c>.</returns>
    [HttpPost("consultar-total")]
    [ProducesResponseType(typeof(RespuestaApi<IncentivosPorPuntosConsultarTotalRespuestaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarTotal(
        [FromBody] ConsultarIncentivosPorAgenciaRequest? request,
        CancellationToken cancellationToken = default)
    {
        request ??= new ConsultarIncentivosPorAgenciaRequest();

        if (string.IsNullOrEmpty(request.IdCompania))
        {
            request.IdCompania = request.CompaniaId;
        }

        if (string.IsNullOrEmpty(request.CompaniaId) && !string.IsNullOrEmpty(request.IdCompania))
        {
            request.CompaniaId = request.IdCompania;
        }

        var solicitudSinPaginacion = IncentivosPorPuntosSolicitudConsultaPreparacionHelper
            .PrepararSolicitudConsultaIncentivosPorPuntosIgualQueConsultarTotal(request);

        try
        {
            var temporizadorAccion = Stopwatch.StartNew();
            var respuesta = await _consultaAgenciaTablaServicio
                .ConstruirRespuestaTotalAsync(solicitudSinPaginacion, cancellationToken)
                .ConfigureAwait(false);
            temporizadorAccion.Stop();
            Console.WriteLine(
                $"{PrefijoConsolaConsultarTotal}Controlador: ConstruirRespuestaTotalAsync terminó en {temporizadorAccion.ElapsedMilliseconds} ms | Filas={respuesta.Filas.Count}");

            return this.Respuesta(
                RespuestaApi<IncentivosPorPuntosConsultarTotalRespuestaDto>.Exito(
                    respuesta,
                    "Tabla de incentivos por puntos por mes obtenida exitosamente"));
        }
        catch (UnauthorizedAccessException ex)
        {
            return ManejarErrorAutorizacion(ex, "consultar tabla de incentivos por puntos");
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            return ManejarErrorGeneral(ex, "consultar tabla de incentivos por puntos");
        }
    }

}
