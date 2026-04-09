using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso de incentivos por puntos: delega la agregación en <see cref="IIncentivosPuntosConsultaRepositorio"/> y aplica paginación opcional.
/// </summary>
public sealed class ConsultarIncentivosPuntosCasoDeUso : IConsultarIncentivosPuntosCasoDeUso
{
    private readonly IIncentivosPuntosConsultaRepositorio _incentivosPuntosConsultaRepositorio;

    /// <summary>
    /// Inicializa el caso de uso con el repositorio de consulta de puntos.
    /// </summary>
    public ConsultarIncentivosPuntosCasoDeUso(IIncentivosPuntosConsultaRepositorio incentivosPuntosConsultaRepositorio)
    {
        _incentivosPuntosConsultaRepositorio = incentivosPuntosConsultaRepositorio
            ?? throw new ArgumentNullException(nameof(incentivosPuntosConsultaRepositorio));
    }

    /// <inheritdoc />
    public async Task<RespuestaConsultaRepositorio<IncentivosPuntosResumenMesFilaDto>> ConsultarResumenPorMesAsync(
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        cancellationToken.ThrowIfCancellationRequested();
        ValidarUnSoloMes(solicitud);
        var filas = await _incentivosPuntosConsultaRepositorio
            .ObtenerResumenPorMesAsync(solicitud, cancellationToken)
            .ConfigureAwait(false);
        return AplicarPaginacionSiCorresponde(filas, solicitud);
    }

    /// <inheritdoc />
    public async Task<RespuestaConsultaRepositorio<IncentivosPuntosDetalleListadoFilaDto>> ConsultarDetalleListadoAsync(
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        cancellationToken.ThrowIfCancellationRequested();
        ValidarUnSoloMes(solicitud);
        var filas = await _incentivosPuntosConsultaRepositorio
            .ObtenerDetalleListadoAsync(solicitud, cancellationToken)
            .ConfigureAwait(false);
        return AplicarPaginacionSiCorresponde(filas, solicitud);
    }

    /// <inheritdoc />
    public async Task<RespuestaConsultaRepositorio<IncentivosPuntosDetallePorPersonaDto>> ConsultarDetallePorPersonaAsync(
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        cancellationToken.ThrowIfCancellationRequested();
        ValidarUnSoloMes(solicitud);
        ValidarUnaSolaPersonaEnSolicitud(solicitud);
        var filas = await _incentivosPuntosConsultaRepositorio
            .ObtenerDetallePorPersonaAsync(solicitud, cancellationToken)
            .ConfigureAwait(false);
        return AplicarPaginacionSiCorresponde(filas, solicitud);
    }

    private static void ValidarUnaSolaPersonaEnSolicitud(ConsultarIncentivosPuntosSolicitudDto solicitud)
    {
        var nV = solicitud.Vendedores?.Count(v => !string.IsNullOrWhiteSpace(v)) ?? 0;
        var nG = solicitud.Gerentes?.Count(v => !string.IsNullOrWhiteSpace(v)) ?? 0;
        if (nV + nG > 1)
        {
            throw new InvalidOperationException(
                "Detalle por persona admite como máximo un vendedor o un gerente en la solicitud.");
        }
    }

    private static void ValidarUnSoloMes(ConsultarIncentivosPuntosSolicitudDto solicitud)
    {
        if (!solicitud.FechaInicio.HasValue || !solicitud.FechaFin.HasValue)
        {
            throw new ValidacionDominioException("FechaInicio y FechaFin son obligatorias.");
        }

        var inicio = solicitud.FechaInicio.Value;
        var fin = solicitud.FechaFin.Value;
        if (inicio.Year != fin.Year || inicio.Month != fin.Month)
        {
            throw new ValidacionDominioException(
                "El rango de fechas debe corresponder a un único mes calendario (mismo año y mes).");
        }
    }

    private static RespuestaConsultaRepositorio<T> AplicarPaginacionSiCorresponde<T>(
        List<T> filasCompletas,
        ConsultarIncentivosPuntosSolicitudDto solicitud)
    {
        if (solicitud.Pagina is not { } pagina || solicitud.TamanoPagina is not { } tamanoPagina)
        {
            return RespuestaConsultaRepositorio<T>.SinPaginacion(filasCompletas);
        }

        var total = filasCompletas.Count;
        var indiceBaseCero = pagina < 1 ? 0 : pagina - 1;
        var slice = filasCompletas
            .Skip(indiceBaseCero * tamanoPagina)
            .Take(tamanoPagina)
            .ToList();

        return RespuestaConsultaRepositorio<T>.ConPaginacion(slice, total, pagina, tamanoPagina);
    }
}
