using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Api.PuntosFinales.Venta.v1;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// API de consulta de incentivos por puntos: <see cref="Consultar"/> usa el reporte orquestado (<see cref="IConsultarReporteIncentivosCasoDeUso"/>).
/// <see cref="ConsultarTotal"/> y <see cref="ConsultarNormal"/> usan el caso de uso de tabla por agencia con presupuesto; <see cref="ConsultarAgencias"/> devuelve el desglose «Ventas realizadas» por vendedor y agencia.
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1/incentivos-por-puntos")]
[Produces("application/json")]
[Tags("Incentivos")]
public class IncentivosPorPuntosControlador : VentasControladorBase
{
    private readonly IConsultarReporteIncentivosCasoDeUso _consultarReporteIncentivosCasoDeUso;
    private readonly IConsultarIncentivosPorAgenciaCasoDeUso _consultarIncentivosPorAgenciaCasoDeUso;

    /// <summary>
    /// Inicializa el controlador con el caso de uso de reporte de incentivos y el de tabla por agencia (puntos).
    /// </summary>
    /// <param name="loggerEventGrid">Logger de eventos.</param>
    /// <param name="consultarReporteIncentivosCasoDeUso">Caso de uso de reporte orquestado.</param>
    /// <param name="consultarIncentivosPorAgenciaCasoDeUso">Caso de uso de tabla mensual por agencia.</param>
    public IncentivosPorPuntosControlador(
        ILoggerPort loggerEventGrid,
        IConsultarReporteIncentivosCasoDeUso consultarReporteIncentivosCasoDeUso,
        IConsultarIncentivosPorAgenciaCasoDeUso consultarIncentivosPorAgenciaCasoDeUso)
        : base(loggerEventGrid)
    {
        _consultarReporteIncentivosCasoDeUso = consultarReporteIncentivosCasoDeUso
            ?? throw new ArgumentNullException(nameof(consultarReporteIncentivosCasoDeUso));
        _consultarIncentivosPorAgenciaCasoDeUso = consultarIncentivosPorAgenciaCasoDeUso
            ?? throw new ArgumentNullException(nameof(consultarIncentivosPorAgenciaCasoDeUso));
    }

    /// <summary>
    /// Consulta incentivos por modelo de puntos (reporte). Si se envía uno de <c>pagina</c>/<c>tamanoPagina</c>, deben enviarse ambos.
    /// </summary>
    /// <param name="request">Contexto del reporte, compañía e incentivo.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Filas del reporte paginadas o lista completa.</returns>
    [HttpPost("consultar")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<Dictionary<string, object?>>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<Dictionary<string, object?>>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Consultar(
        [FromBody] ConsultarReporteIncentivosRequest? request,
        CancellationToken cancellationToken = default)
    {
        request ??= new ConsultarReporteIncentivosRequest();

        if (request.Pagina.HasValue != request.TamanoPagina.HasValue)
        {
            return BadRequest("Si se proporciona paginación, ambos 'pagina' y 'tamanoPagina' son requeridos.");
        }

        if (string.IsNullOrEmpty(request.IdCompania))
        {
            request.IdCompania = request.CompaniaId;
        }

        if (string.IsNullOrEmpty(request.CompaniaId) && !string.IsNullOrEmpty(request.IdCompania))
        {
            request.CompaniaId = request.IdCompania;
        }

        try
        {
            var resultado = await _consultarReporteIncentivosCasoDeUso
                .EjecutarAsync(request.CompaniaId, request.CodigoIncentivo, request, cancellationToken)
                .ConfigureAwait(false);

            return this.RespuestaDesdeRepositorio(resultado, "Incentivos por puntos consultados exitosamente");
        }
        catch (ValidacionDominioException ex)
        {
            return BadRequest(ex.Message);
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
            if (ex is UnauthorizedAccessException uex)
            {
                return ManejarErrorAutorizacion(uex, "consultar incentivos por puntos");
            }

            return ManejarErrorGeneral(ex, "consultar incentivos por puntos");
        }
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

        var solicitudSinPaginacion = PrepararSolicitudConsultaIncentivosPorPuntosIgualQueConsultarTotal(request, false);

        try
        {
            var salida = await _consultarIncentivosPorAgenciaCasoDeUso
                .EjecutarAsync(solicitudSinPaginacion, cancellationToken)
                .ConfigureAwait(false);

            var filasDto = salida.Filas
                .Select(IncentivosPorPuntosTablaPorMesFilaDto.DesdeFilaDominio)
                .ToList();

            var respuesta = new IncentivosPorPuntosConsultarTotalRespuestaDto { Filas = filasDto };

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
            if (ex is UnauthorizedAccessException uex)
            {
                return ManejarErrorAutorizacion(uex, "consultar tabla de incentivos por puntos");
            }

            return ManejarErrorGeneral(ex, "consultar tabla de incentivos por puntos");
        }
    }

    /// <summary>
    /// Igual que <see cref="ConsultarTotal"/> pero devuelve solo las columnas de la vista «normal» (meta, ventas, puntos cobrados, no digitalizados, cumplimiento).
    /// </summary>
    /// <param name="request">Sponsor, fechas, periodo y filtros (mismo cuerpo que <c>consultar-total</c>).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns><see cref="IncentivosPorPuntosConsultarNormalRespuestaDto"/> con <c>filas</c>.</returns>
    [HttpPost("consultar-normal")]
    [ProducesResponseType(typeof(RespuestaApi<IncentivosPorPuntosConsultarNormalRespuestaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarNormal(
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

        var solicitudSinPaginacion = PrepararSolicitudConsultaIncentivosPorPuntosIgualQueConsultarTotal(request, false);

        try
        {
            var salida = await _consultarIncentivosPorAgenciaCasoDeUso
                .EjecutarAsync(solicitudSinPaginacion, cancellationToken)
                .ConfigureAwait(false);

            var filasDto = salida.Filas
                .Select(IncentivosPorPuntosConsultarNormalFilaDto.DesdeFilaDominio)
                .ToList();

            var respuesta = new IncentivosPorPuntosConsultarNormalRespuestaDto { Filas = filasDto };

            return this.Respuesta(
                RespuestaApi<IncentivosPorPuntosConsultarNormalRespuestaDto>.Exito(
                    respuesta,
                    "Vista normal de incentivos por puntos obtenida exitosamente"));
        }
        catch (UnauthorizedAccessException ex)
        {
            return ManejarErrorAutorizacion(ex, "consultar vista normal de incentivos por puntos");
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            if (ex is UnauthorizedAccessException uex)
            {
                return ManejarErrorAutorizacion(uex, "consultar vista normal de incentivos por puntos");
            }

            return ManejarErrorGeneral(ex, "consultar vista normal de incentivos por puntos");
        }
    }

    /// <summary>
    /// Vista «Ventas realizadas» por vendedor y agencia (puntos vendidos, cobrados, no cobrados, meses anteriores, no digitalizados).
    /// Misma solicitud y reglas de filtro que <c>consultar-total</c>; en flujo Hunter o sin CUB la lista viene vacía.
    /// </summary>
    /// <param name="request">Mismo cuerpo que <c>consultar-total</c>.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns><see cref="SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos.IncentivosPorPuntosConsultarAgenciasRespuestaDto"/> con <c>ventasRealizadas</c>.</returns>
    [HttpPost("consultar-agencias")]
    [ProducesResponseType(typeof(RespuestaApi<IncentivosPorPuntosConsultarAgenciasRespuestaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarAgencias(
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

        var solicitudSinPaginacion = PrepararSolicitudConsultaIncentivosPorPuntosIgualQueConsultarTotal(request, true);

        try
        {
            var salida = await _consultarIncentivosPorAgenciaCasoDeUso
                .EjecutarAsync(solicitudSinPaginacion, cancellationToken)
                .ConfigureAwait(false);

            var filasDto = salida.VentasRealizadasPorEjecutivo
                .Select(IncentivosPorPuntosConsultarAgenciasVentasRealizadasFilaDto.DesdeDominio)
                .ToList();

            var respuesta = new IncentivosPorPuntosConsultarAgenciasRespuestaDto { VentasRealizadas = filasDto };

            return this.Respuesta(
                RespuestaApi<IncentivosPorPuntosConsultarAgenciasRespuestaDto>.Exito(
                    respuesta,
                    "Ventas realizadas por agencia obtenidas exitosamente"));
        }
        catch (UnauthorizedAccessException ex)
        {
            return ManejarErrorAutorizacion(ex, "consultar ventas realizadas por agencia");
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            if (ex is UnauthorizedAccessException uex)
            {
                return ManejarErrorAutorizacion(uex, "consultar ventas realizadas por agencia");
            }

            return ManejarErrorGeneral(ex, "consultar ventas realizadas por agencia");
        }
    }

    /// <summary>
    /// Aplica filtros dinámicos, elimina paginación y activa ejecutivos desde presupuesto, alineado a <see cref="ConsultarTotal"/>.
    /// </summary>
    /// <param name="request">Solicitud ya normalizada en <c>IdCompania</c> / <c>CompaniaId</c>.</param>
    /// <param name="incluirDesgloseVentasRealizadasPorEjecutivo">Si es <c>true</c> (solo <see cref="ConsultarAgencias"/>), la salida incluye el desglose por vendedor y lugar.</param>
    /// <returns>Solicitud lista para <see cref="IConsultarIncentivosPorAgenciaCasoDeUso"/>.</returns>
    private static ConsultarIncentivosPorAgenciaRequest PrepararSolicitudConsultaIncentivosPorPuntosIgualQueConsultarTotal(
        ConsultarIncentivosPorAgenciaRequest request,
        bool incluirDesgloseVentasRealizadasPorEjecutivo)
    {
        ArgumentNullException.ThrowIfNull(request);
        FiltrosIncentivosPorAgenciaHelper.AplicarFiltrosDinamicos(request);
        var solicitudSinPaginacion = ClonarSolicitudAgenciaSinPaginacion(request);
        solicitudSinPaginacion.UsarEjecutivosDesdePresupuestoIncentivos = true;
        solicitudSinPaginacion.IncluirDesgloseVentasRealizadasPorEjecutivo = incluirDesgloseVentasRealizadasPorEjecutivo;
        return solicitudSinPaginacion;
    }

    /// <summary>
    /// Copia la solicitud de incentivos por agencia sin paginación para devolver todas las filas del periodo.
    /// </summary>
    private static ConsultarIncentivosPorAgenciaRequest ClonarSolicitudAgenciaSinPaginacion(ConsultarIncentivosPorAgenciaRequest origen)
    {
        return new ConsultarIncentivosPorAgenciaRequest
        {
            IdTenant = origen.IdTenant,
            IdAffinity = origen.IdAffinity,
            Periodo = origen.Periodo,
            TipoPeriodo = origen.TipoPeriodo,
            IdLugar = origen.IdLugar?.ToList(),
            Region = origen.Region?.ToList(),
            Zona = origen.Zona?.ToList(),
            Agencia = origen.Agencia?.ToList(),
            SeleccionadoTodos = origen.SeleccionadoTodos?.ToList(),
            FechaInicio = origen.FechaInicio,
            FechaFin = origen.FechaFin,
            IdCompania = origen.IdCompania,
            CompaniaId = origen.CompaniaId,
            FiltrosDinamicos = origen.FiltrosDinamicos == null
                ? null
                : new Dictionary<string, JsonElement>(origen.FiltrosDinamicos),
            Pagina = null,
            TamanoPagina = null
        };
    }
}
