using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.CasosDeUso;

/// <summary>
/// Para 1 mes delega en el caso de uso mensual. Para 3 o 12 meses ejecuta el mensual en paralelo (ámbitos aislados) y fusiona filas por usuario.
/// </summary>
public sealed class ConsultarResumenIncentivosVentasPorPeriodoCasoDeUso : IConsultarResumenIncentivosVentasPorPeriodoCasoDeUso
{
    private readonly IConsultarResumenIncentivosVentasMensualCasoDeUso _consultarMensual;
    private readonly IConsultarResumenIncentivosVentasMensualEnAmbitoAisladoCasoDeUso _consultarMensualAmbitoAislado;

    /// <summary>
    /// Constructor.
    /// </summary>
    public ConsultarResumenIncentivosVentasPorPeriodoCasoDeUso(
        IConsultarResumenIncentivosVentasMensualCasoDeUso consultarMensual,
        IConsultarResumenIncentivosVentasMensualEnAmbitoAisladoCasoDeUso consultarMensualAmbitoAislado)
    {
        _consultarMensual = consultarMensual ?? throw new ArgumentNullException(nameof(consultarMensual));
        _consultarMensualAmbitoAislado = consultarMensualAmbitoAislado
            ?? throw new ArgumentNullException(nameof(consultarMensualAmbitoAislado));
    }

    /// <inheritdoc />
    public async Task<RespuestaConsultaRepositorio<ResumenIncentivosVentasMensualFilaDto>> EjecutarAsync(
        ConsultarResumenIncentivosVentasMensualSolicitudDto solicitud,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(solicitud);

        if (string.IsNullOrWhiteSpace(solicitud.CodigoPerfil))
            throw new ValidacionDominioException("El código de perfil del informe es obligatorio.");

        if (!Guid.TryParse(solicitud.IdCompania, out var idCompania) || idCompania == Guid.Empty)
            throw new ValidacionDominioException("El identificador de compañía debe ser un GUID válido.");

        var rangos = ResumenIncentivosVentasPeriodoMultimesValidador.ObtenerRangosMensuales(
            solicitud.FechaInicio,
            solicitud.FechaFin);

        if (rangos.Count == 1)
        {
            return await _consultarMensual.EjecutarAsync(solicitud, cancellationToken).ConfigureAwait(false);
        }

        var solicitudSinPaginacion = ClonarSolicitudSinPaginacion(solicitud);
        var tareas = rangos.Select(rango =>
        {
            var solMes = ClonarSolicitudPorRango(solicitudSinPaginacion, rango.Inicio, rango.Fin);
            return _consultarMensualAmbitoAislado.EjecutarAsync(solMes, cancellationToken);
        });

        var respuestas = await Task.WhenAll(tareas).ConfigureAwait(false);
        var listas = respuestas.Select(r => (IReadOnlyList<ResumenIncentivosVentasMensualFilaDto>)r.Datos).ToList();
        var fusionadas = ResumenIncentivosVentasMensualFilasFusionHelper.FusionarPorUsuario(listas);

        return AplicarPaginacion(fusionadas, solicitud);
    }

    private static ConsultarResumenIncentivosVentasMensualSolicitudDto ClonarSolicitudSinPaginacion(
        ConsultarResumenIncentivosVentasMensualSolicitudDto origen) =>
        new()
        {
            IdCompania = origen.IdCompania,
            FechaInicio = origen.FechaInicio,
            FechaFin = origen.FechaFin,
            Vendedores = origen.Vendedores,
            Gerentes = origen.Gerentes,
            Lugar = origen.Lugar,
            CodigoPerfil = origen.CodigoPerfil,
            Pagina = null,
            TamanoPagina = null,
            CodigoIncentivoParametros = origen.CodigoIncentivoParametros,
            Perfiles = origen.Perfiles?.ToList()
        };

    private static ConsultarResumenIncentivosVentasMensualSolicitudDto ClonarSolicitudPorRango(
        ConsultarResumenIncentivosVentasMensualSolicitudDto plantilla,
        DateTime inicioMes,
        DateTime finMes) =>
        new()
        {
            IdCompania = plantilla.IdCompania,
            FechaInicio = inicioMes,
            FechaFin = finMes,
            Vendedores = plantilla.Vendedores,
            Gerentes = plantilla.Gerentes,
            Lugar = plantilla.Lugar,
            CodigoPerfil = plantilla.CodigoPerfil,
            Pagina = null,
            TamanoPagina = null,
            CodigoIncentivoParametros = plantilla.CodigoIncentivoParametros,
            Perfiles = plantilla.Perfiles?.ToList()
        };

    private static RespuestaConsultaRepositorio<ResumenIncentivosVentasMensualFilaDto> AplicarPaginacion(
        List<ResumenIncentivosVentasMensualFilaDto> filasOrdenadas,
        ConsultarResumenIncentivosVentasMensualSolicitudDto solicitud)
    {
        if (solicitud.Pagina is not { } pagina || solicitud.TamanoPagina is not { } tamano || tamano <= 0 || pagina < 1)
            return RespuestaConsultaRepositorio<ResumenIncentivosVentasMensualFilaDto>.SinPaginacion(filasOrdenadas);

        var total = filasOrdenadas.Count;
        var slice = filasOrdenadas
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .ToList();

        return RespuestaConsultaRepositorio<ResumenIncentivosVentasMensualFilaDto>.ConPaginacion(slice, total, pagina, tamano);
    }
}
