using System.Diagnostics;
using System.Globalization;
using System.Linq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;
using SaludSa.Ventas.Api.PuntosFinales.Venta.v1;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Api.Servicios.Incentivos;

/// <summary>
/// Implementación de construcción de respuestas de incentivos por puntos (tabla por agencia y por mes).
/// </summary>
public sealed class IncentivosPorPuntosConsultaAgenciaTablaServicio : IIncentivosPorPuntosConsultaAgenciaTablaServicio
{
    private const string PrefijoTrazaConsultar = "[incentivos-por-puntos/consultar] ";

    /// <summary>
    /// Prefijo de diagnóstico de rendimiento en consola (quitar o sustituir por logger cuando ya no se necesite perfilar).
    /// </summary>
    private const string PrefijoConsolaRendimiento = "[PERF incentivos-por-puntos/consultar] ";

    /// <summary>
    /// Prefijo de diagnóstico para <c>consultar-total</c> (puntos cobrados por mes y suma TOTALES).
    /// </summary>
    private const string PrefijoConsolaConsultarTotal = "[PERF incentivos-por-puntos/consultar-total] ";

    private readonly IConsultarIncentivosPorAgenciaCasoDeUso _consultarIncentivosPorAgenciaCasoDeUso;
    private readonly IServicioUsuarios _servicioUsuarios;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el servicio.
    /// </summary>
    public IncentivosPorPuntosConsultaAgenciaTablaServicio(
        IConsultarIncentivosPorAgenciaCasoDeUso consultarIncentivosPorAgenciaCasoDeUso,
        IServicioUsuarios servicioUsuarios,
        ILoggerPort loggerEventGrid)
    {
        _consultarIncentivosPorAgenciaCasoDeUso = consultarIncentivosPorAgenciaCasoDeUso
            ?? throw new ArgumentNullException(nameof(consultarIncentivosPorAgenciaCasoDeUso));
        _servicioUsuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<IncentivosPorPuntosConsultarRespuestaDto> ConstruirRespuestaConsultarSinPaginacionAsync(
        ConsultarIncentivosPorAgenciaRequest plantilla,
        IReadOnlyList<Guid> idsLugarEnOrden,
        ConsultarIncentivosPorVentasRequest requestVentas,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(plantilla);
        ArgumentNullException.ThrowIfNull(requestVentas);
        var temporizadorTotal = Stopwatch.StartNew();
        var idsLista = idsLugarEnOrden as List<Guid> ?? idsLugarEnOrden.ToList();
        var filasCompletas = new List<IncentivosPorPuntosConsultarAgenciaFilaDto>();
        var invocacionesCasoUso = 0;
        if (idsLista.Count == 0)
        {
            var temporizadorExploracion = Stopwatch.StartNew();
            var salidaExploracion = await _consultarIncentivosPorAgenciaCasoDeUso
                .EjecutarAsync(plantilla, cancellationToken)
                .ConfigureAwait(false);
            temporizadorExploracion.Stop();
            EscribirConsolaRendimiento(
                "CasoDeUso.EjecutarAsync (exploración sin idLugar)",
                temporizadorExploracion.ElapsedMilliseconds,
                $"FilasDominio={salidaExploracion.Filas.Count}; CubPeriodo={salidaExploracion.VentasPrimeraCuotaCubPorPeriodo.Count}");
            var idsDesdeCub = IncentivosPorPuntosConsultarAgenciaTablaHelper
                .ObtenerIdsLugarOrdenadosDesdeVentasCubPorPeriodo(
                    salidaExploracion.VentasPrimeraCuotaCubPorPeriodo);
            if (idsDesdeCub.Count == 0)
            {
                invocacionesCasoUso = 1;
                var filaConsolidada = IncentivosPorPuntosConsultarAgenciaTablaHelper.ConstruirFilaDesdeFilasDominio(
                    salidaExploracion.Filas,
                    string.Empty,
                    IncentivosPorPuntosConsultarAgenciaTablaHelper.TextoConsolidado());
                filaConsolidada.VentasRealizadasPorEjecutivo =
                    IncentivosPorPuntosConsultarAgenciaTablaHelper.FiltrarVentasRealizadasPorIdLugarFila(
                        salidaExploracion.VentasRealizadasPorEjecutivo,
                        string.Empty);
                filasCompletas.Add(filaConsolidada);
                RegistrarTrazasTrasCasoDeUso(
                    "consolidado",
                    salidaExploracion.Filas.Count,
                    salidaExploracion.VentasPrimeraCuotaCubPorPeriodo.Count,
                    salidaExploracion.DistribucionPrimeraCuotaCubPorZona.Count);
            }
            else
            {
                var temporizadorPorLugar = Stopwatch.StartNew();
                var totalFilasPorLugares = await AgregarFilasPorCadaIdLugarAsync(
                        plantilla,
                        idsDesdeCub,
                        filasCompletas,
                        cancellationToken)
                    .ConfigureAwait(false);
                temporizadorPorLugar.Stop();
                EscribirConsolaRendimiento(
                    "AgregarFilasPorCadaIdLugarAsync (lugares desde CUB)",
                    temporizadorPorLugar.ElapsedMilliseconds,
                    $"Invocaciones={idsDesdeCub.Count}; FilasDominioAcumuladas={totalFilasPorLugares}");
                invocacionesCasoUso = 1 + idsDesdeCub.Count;
                RegistrarTrazasTrasCasoDeUso(
                    "por_lugar_auto_cub",
                    salidaExploracion.Filas.Count + totalFilasPorLugares,
                    salidaExploracion.VentasPrimeraCuotaCubPorPeriodo.Count,
                    salidaExploracion.DistribucionPrimeraCuotaCubPorZona.Count);
            }
        }
        else
        {
            invocacionesCasoUso = idsLista.Count;
            var temporizadorListaExplicita = Stopwatch.StartNew();
            var totalFilasTablaDominio = await AgregarFilasPorCadaIdLugarAsync(
                    plantilla,
                    idsLista,
                    filasCompletas,
                    cancellationToken)
                .ConfigureAwait(false);
            temporizadorListaExplicita.Stop();
            EscribirConsolaRendimiento(
                "AgregarFilasPorCadaIdLugarAsync (idLugar en solicitud)",
                temporizadorListaExplicita.ElapsedMilliseconds,
                $"Invocaciones={idsLista.Count}; FilasDominioAcumuladas={totalFilasTablaDominio}");
            RegistrarTrazasTrasCasoDeUso(
                "por_lugar",
                totalFilasTablaDominio,
                null,
                null);
        }

        var idCompaniaVentas = ResolverIdCompaniaVentasOpcional(requestVentas);
        var temporizadorEtiquetas = Stopwatch.StartNew();
        await IncentivosPorPuntosConsultarAgenciaTablaHelper
            .CompletarEtiquetasLugarAsync(filasCompletas, idCompaniaVentas, _servicioUsuarios, cancellationToken)
            .ConfigureAwait(false);
        temporizadorEtiquetas.Stop();
        EscribirConsolaRendimiento(
            "CompletarEtiquetasLugarAsync (Usuarios)",
            temporizadorEtiquetas.ElapsedMilliseconds,
            $"FilasAgencia={filasCompletas.Count}");

        var temporizadorPaginacion = Stopwatch.StartNew();
        var (filasRespuesta, paginado) = IncentivosPorPuntosConsultarAgenciaTablaHelper.AplicarPaginacionFilasAgencia(
            filasCompletas,
            requestVentas.Pagina,
            requestVentas.TamanoPagina);
        temporizadorPaginacion.Stop();
        EscribirConsolaRendimiento(
            "AplicarPaginacionFilasAgencia",
            temporizadorPaginacion.ElapsedMilliseconds,
            $"Antes={filasCompletas.Count}; Después={filasRespuesta.Count}");

        temporizadorTotal.Stop();
        EscribirConsolaRendimiento(
            "TOTAL servicio ConstruirRespuestaConsultarSinPaginacionAsync",
            temporizadorTotal.ElapsedMilliseconds,
            $"InvocacionesCasoDeUso≈{invocacionesCasoUso}");

        RegistrarTrazasSalidaConsultar(
            invocacionesCasoUso,
            filasCompletas.Count,
            filasRespuesta.Count,
            paginado != null);

        return new IncentivosPorPuntosConsultarRespuestaDto
        {
            Filas = filasRespuesta,
            Paginado = paginado
        };
    }

    /// <inheritdoc />
    public async Task<IncentivosPorPuntosConsultarTotalRespuestaDto> ConstruirRespuestaTotalAsync(
        ConsultarIncentivosPorAgenciaRequest solicitudSinPaginacion,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(solicitudSinPaginacion);
        var temporizadorCasoDeUso = Stopwatch.StartNew();
        var salida = await _consultarIncentivosPorAgenciaCasoDeUso
            .EjecutarAsync(solicitudSinPaginacion, cancellationToken)
            .ConfigureAwait(false);
        temporizadorCasoDeUso.Stop();

        EscribirConsolaConsultarTotal(
            $"CasoDeUso.EjecutarAsync: {temporizadorCasoDeUso.ElapsedMilliseconds} ms | FilasDominio={salida.Filas.Count}");
        EscribirConsolaConsultarTotal(
            "Origen PuntosCobradosPeriodo: mensual vía tubería incentivos por agencia (p. ej. CUB + " +
            "IncentivosPorAgenciaTablaPuntosCobradosPeriodoSincronizacionHelper); fila TOTALES = suma de mensuales en " +
            "IncentivosPorAgenciaTablaTotalesHelper.");
        EscribirConsolaConsultarTotal("Puntos cobrados por fila (FilaTablaIncentivosPorAgenciaDto, antes del mapeo API):");
        foreach (var fila in salida.Filas)
        {
            EscribirConsolaConsultarTotal(
                $"  Mes={fila.Mes} | PuntosCobradosPeriodo={fila.PuntosCobradosPeriodo.ToString(CultureInfo.InvariantCulture)} " +
                $"| EsFilaTotales={fila.EsFilaTotales} | NumeroEjecutivos={fila.NumeroEjecutivos}");
        }

        var filasMensuales = salida.Filas.Where(f => !f.EsFilaTotales).ToList();
        var sumaPuntosCobradosMensuales = filasMensuales.Sum(f => f.PuntosCobradosPeriodo);
        var filaTotales = salida.Filas.FirstOrDefault(f => f.EsFilaTotales);
        EscribirConsolaConsultarTotal(
            $"Suma PuntosCobradosPeriodo en {filasMensuales.Count} fila(s) mensual(es): {sumaPuntosCobradosMensuales.ToString(CultureInfo.InvariantCulture)}");
        if (filaTotales != null)
        {
            var coincide = sumaPuntosCobradosMensuales == filaTotales.PuntosCobradosPeriodo;
            EscribirConsolaConsultarTotal(
                $"Fila TOTALES PuntosCobradosPeriodo: {filaTotales.PuntosCobradosPeriodo.ToString(CultureInfo.InvariantCulture)} | " +
                $"CoincideConSumaMensual={coincide}");
        }
        else
        {
            EscribirConsolaConsultarTotal("No hay fila TOTALES en la salida del caso de uso.");
        }

        var filasDto = salida.Filas
            .Select(IncentivosPorPuntosTablaPorMesFilaDto.DesdeFilaDominio)
            .ToList();

        return new IncentivosPorPuntosConsultarTotalRespuestaDto { Filas = filasDto };
    }

    private async Task<int> AgregarFilasPorCadaIdLugarAsync(
        ConsultarIncentivosPorAgenciaRequest plantilla,
        List<Guid> idsLugar,
        List<IncentivosPorPuntosConsultarAgenciaFilaDto> filasCompletas,
        CancellationToken cancellationToken)
    {
        var totalFilasTablaDominio = 0;
        var indice = 0;
        foreach (var idLugar in idsLugar)
        {
            indice++;
            var temporizadorLugar = Stopwatch.StartNew();
            var solicitudLugar = IncentivosPorPuntosConsultarAgenciaTablaHelper.ClonarPlantillaParaLugarOpcional(
                plantilla,
                idLugar.ToString());
            var salidaLugar = await _consultarIncentivosPorAgenciaCasoDeUso
                .EjecutarAsync(solicitudLugar, cancellationToken)
                .ConfigureAwait(false);
            temporizadorLugar.Stop();
            EscribirConsolaRendimiento(
                $"  EjecutarAsync por lugar [{indice}/{idsLugar.Count}]",
                temporizadorLugar.ElapsedMilliseconds,
                $"IdLugar={idLugar:N}; FilasDominio={salidaLugar.Filas.Count}");
            totalFilasTablaDominio += salidaLugar.Filas.Count;
            var filaAgencia = IncentivosPorPuntosConsultarAgenciaTablaHelper.ConstruirFilaDesdeFilasDominio(
                salidaLugar.Filas,
                idLugar.ToString(),
                string.Empty);
            filaAgencia.VentasRealizadasPorEjecutivo =
                IncentivosPorPuntosConsultarAgenciaTablaHelper.FiltrarVentasRealizadasPorIdLugarFila(
                    salidaLugar.VentasRealizadasPorEjecutivo,
                    idLugar.ToString());
            filasCompletas.Add(filaAgencia);
        }

        return totalFilasTablaDominio;
    }

    private void RegistrarTrazasTrasCasoDeUso(
        string modo,
        int cantidadFilasTablaDominio,
        int? cantidadCubPorPeriodo,
        int? cantidadDistribucionCubPorZona)
    {
        var propiedades = new Dictionary<string, string>
        {
            ["Modo"] = modo,
            ["FilasTablaDominio"] = cantidadFilasTablaDominio.ToString(CultureInfo.InvariantCulture)
        };

        if (cantidadCubPorPeriodo.HasValue)
        {
            propiedades["VentasPrimeraCuotaCubPorPeriodo"] = cantidadCubPorPeriodo.Value.ToString(CultureInfo.InvariantCulture);
        }

        if (cantidadDistribucionCubPorZona.HasValue)
        {
            propiedades["DistribucionPrimeraCuotaCubPorZona"] = cantidadDistribucionCubPorZona.Value.ToString(CultureInfo.InvariantCulture);
        }

        _loggerEventGrid.Info(PrefijoTrazaConsultar + "Tras EjecutarAsync del caso de uso.", propiedades);
    }

    private void RegistrarTrazasSalidaConsultar(
        int invocacionesCasoDeUso,
        int filasAgenciaCompletas,
        int filasTrasPaginar,
        bool hayPaginado)
    {
        var propiedades = new Dictionary<string, string>
        {
            ["InvocacionesCasoDeUso"] = invocacionesCasoDeUso.ToString(CultureInfo.InvariantCulture),
            ["FilasAgenciaAntesPaginar"] = filasAgenciaCompletas.ToString(CultureInfo.InvariantCulture),
            ["FilasEnRespuesta"] = filasTrasPaginar.ToString(CultureInfo.InvariantCulture),
            ["HayPaginado"] = hayPaginado.ToString()
        };

        _loggerEventGrid.Info(PrefijoTrazaConsultar + "Salida antes de serializar respuesta HTTP.", propiedades);
    }

    private static Guid? ResolverIdCompaniaVentasOpcional(ConsultarIncentivosPorVentasRequest request)
    {
        if (Guid.TryParse(request.CompaniaId, out var g) && g != Guid.Empty)
        {
            return g;
        }

        if (Guid.TryParse(request.IdCompania, out g) && g != Guid.Empty)
        {
            return g;
        }

        return null;
    }

    private static void EscribirConsolaRendimiento(string etapa, long milisegundos, string? detalle = null)
    {
        var sufijo = string.IsNullOrEmpty(detalle) ? string.Empty : " | " + detalle;
        Console.WriteLine($"{PrefijoConsolaRendimiento}{etapa}: {milisegundos} ms{sufijo}");
    }

    private static void EscribirConsolaConsultarTotal(string mensaje) =>
        Console.WriteLine(PrefijoConsolaConsultarTotal + mensaje);
}
