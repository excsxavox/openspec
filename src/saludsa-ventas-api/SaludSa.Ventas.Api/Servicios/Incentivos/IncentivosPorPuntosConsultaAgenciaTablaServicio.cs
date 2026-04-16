using System.Linq;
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
    private readonly IConsultarIncentivosPorAgenciaCasoDeUso _consultarIncentivosPorAgenciaCasoDeUso;
    private readonly IServicioUsuarios _servicioUsuarios;

    /// <summary>
    /// Inicializa el servicio.
    /// </summary>
    public IncentivosPorPuntosConsultaAgenciaTablaServicio(
        IConsultarIncentivosPorAgenciaCasoDeUso consultarIncentivosPorAgenciaCasoDeUso,
        IServicioUsuarios servicioUsuarios)
    {
        _consultarIncentivosPorAgenciaCasoDeUso = consultarIncentivosPorAgenciaCasoDeUso
            ?? throw new ArgumentNullException(nameof(consultarIncentivosPorAgenciaCasoDeUso));
        _servicioUsuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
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
                var filaConsolidada = IncentivosPorPuntosConsultarAgenciaTablaHelper.ConstruirFilaDesdeFilasDominio(
                    salidaExploracion.Filas,
                    string.Empty,
                    IncentivosPorPuntosConsultarAgenciaTablaHelper.TextoConsolidado());
                filaConsolidada.VentasRealizadasPorEjecutivo =
                    IncentivosPorPuntosConsultarAgenciaTablaHelper.FiltrarVentasRealizadasPorIdLugarFila(
                        salidaExploracion.VentasRealizadasPorEjecutivo,
                        string.Empty);
                filasCompletas.Add(filaConsolidada);
            }
            else
            {
                await AgregarFilasPorCadaIdLugarAsync(
                        plantilla,
                        idsDesdeCub,
                        filasCompletas,
                        cancellationToken)
                    .ConfigureAwait(false);
            }
        }
        else
        {
            await AgregarFilasPorCadaIdLugarAsync(
                    plantilla,
                    idsLista,
                    filasCompletas,
                    cancellationToken)
                .ConfigureAwait(false);
        }

        var idCompaniaVentas = ResolverIdCompaniaVentasOpcional(requestVentas);
        await IncentivosPorPuntosConsultarAgenciaTablaHelper
            .CompletarEtiquetasLugarAsync(filasCompletas, idCompaniaVentas, _servicioUsuarios, cancellationToken)
            .ConfigureAwait(false);

        var (filasRespuesta, paginado) = IncentivosPorPuntosConsultarAgenciaTablaHelper.AplicarPaginacionFilasAgencia(
            filasCompletas,
            requestVentas.Pagina,
            requestVentas.TamanoPagina);
        var paginadoRespuesta = paginado
            ?? IncentivosPorPuntosConsultarAgenciaTablaHelper.CrearPaginadoUnaSolaPaginaTodasLasFilas(filasCompletas.Count);

        return new IncentivosPorPuntosConsultarRespuestaDto
        {
            Filas = filasRespuesta,
            Paginado = paginadoRespuesta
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
