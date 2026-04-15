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
        var idsLista = idsLugarEnOrden as List<Guid> ?? idsLugarEnOrden.ToList();
        var filasCompletas = new List<IncentivosPorPuntosConsultarAgenciaFilaDto>();
        var invocacionesCasoUso = 0;
        if (idsLista.Count == 0)
        {
            var salidaExploracion = await _consultarIncentivosPorAgenciaCasoDeUso
                .EjecutarAsync(plantilla, cancellationToken)
                .ConfigureAwait(false);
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
                var totalFilasPorLugares = await AgregarFilasPorCadaIdLugarAsync(
                        plantilla,
                        idsDesdeCub,
                        filasCompletas,
                        cancellationToken)
                    .ConfigureAwait(false);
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
            var totalFilasTablaDominio = await AgregarFilasPorCadaIdLugarAsync(
                    plantilla,
                    idsLista,
                    filasCompletas,
                    cancellationToken)
                .ConfigureAwait(false);
            RegistrarTrazasTrasCasoDeUso(
                "por_lugar",
                totalFilasTablaDominio,
                null,
                null);
        }

        var idCompaniaVentas = ResolverIdCompaniaVentasOpcional(requestVentas);
        await IncentivosPorPuntosConsultarAgenciaTablaHelper
            .CompletarEtiquetasLugarAsync(filasCompletas, idCompaniaVentas, _servicioUsuarios, cancellationToken)
            .ConfigureAwait(false);

        var (filasRespuesta, paginado) = IncentivosPorPuntosConsultarAgenciaTablaHelper.AplicarPaginacionFilasAgencia(
            filasCompletas,
            requestVentas.Pagina,
            requestVentas.TamanoPagina);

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
        var salida = await _consultarIncentivosPorAgenciaCasoDeUso
            .EjecutarAsync(solicitudSinPaginacion, cancellationToken)
            .ConfigureAwait(false);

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
        foreach (var idLugar in idsLugar)
        {
            var solicitudLugar = IncentivosPorPuntosConsultarAgenciaTablaHelper.ClonarPlantillaParaLugarOpcional(
                plantilla,
                idLugar.ToString());
            var salidaLugar = await _consultarIncentivosPorAgenciaCasoDeUso
                .EjecutarAsync(solicitudLugar, cancellationToken)
                .ConfigureAwait(false);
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
        int invocacionesCasoUso,
        int filasAgenciaCompletas,
        int filasTrasPaginar,
        bool hayPaginado)
    {
        var propiedades = new Dictionary<string, string>
        {
            ["InvocacionesCasoDeUso"] = invocacionesCasoUso.ToString(CultureInfo.InvariantCulture),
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
}
