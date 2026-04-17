using System.Linq;
using SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;
using SaludSa.Ventas.Api.PuntosFinales.Venta.v1;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.Puertos;

namespace SaludSa.Ventas.Api.Servicios.Incentivos;

/// <summary>
/// Implementación del orquestador de respuesta incentivos mis ventas.
/// </summary>
public sealed class ConsultarIncentivoMisVentasRespuestaOrquestadorServicio
    : IConsultarIncentivoMisVentasRespuestaOrquestadorServicio
{
    private readonly IConsultarIncentivosPorAgenciaCasoDeUso _consultarIncentivosPorAgenciaCasoDeUso;
    private readonly IParametrizacionIncentivoRepositorio _parametrizacionIncentivoRepositorio;
    private readonly IProveedorContextoPerfilZonificacionVentaPort _proveedorContextoPerfilZonificacionVenta;

    /// <summary>
    /// Inicializa el orquestador.
    /// </summary>
    public ConsultarIncentivoMisVentasRespuestaOrquestadorServicio(
        IConsultarIncentivosPorAgenciaCasoDeUso consultarIncentivosPorAgenciaCasoDeUso,
        IParametrizacionIncentivoRepositorio parametrizacionIncentivoRepositorio,
        IProveedorContextoPerfilZonificacionVentaPort proveedorContextoPerfilZonificacionVenta)
    {
        _consultarIncentivosPorAgenciaCasoDeUso = consultarIncentivosPorAgenciaCasoDeUso
            ?? throw new ArgumentNullException(nameof(consultarIncentivosPorAgenciaCasoDeUso));
        _parametrizacionIncentivoRepositorio = parametrizacionIncentivoRepositorio
            ?? throw new ArgumentNullException(nameof(parametrizacionIncentivoRepositorio));
        _proveedorContextoPerfilZonificacionVenta = proveedorContextoPerfilZonificacionVenta
            ?? throw new ArgumentNullException(nameof(proveedorContextoPerfilZonificacionVenta));
    }

    /// <inheritdoc />
    public async Task<ConsultaIncentivoMisVentasResultadoOrquestacion> EjecutarAsync(
        ConsultarIncentivosPorAgenciaRequest solicitudAgencia,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(solicitudAgencia);
        var salida = await _consultarIncentivosPorAgenciaCasoDeUso
            .EjecutarAsync(solicitudAgencia, cancellationToken)
            .ConfigureAwait(false);

        var tramosComisionMeta = await ConstruirTramosComisionMetaMensualAsync(
            solicitudAgencia,
            cancellationToken).ConfigureAwait(false);

        var referenciasPuntosPorProducto = await ConstruirReferenciasPuntosPorProductoAsync(
            solicitudAgencia,
            cancellationToken).ConfigureAwait(false);

        var (ciudad, departamento) = IncentivosPorVentasConsultaEtiquetasGeografiaHelper
            .ResolverCiudadYDepartamentoDesdeSolicitud(solicitudAgencia);
        var (lineasCobrosMesActual, lineasCobrosMesesAnteriores) = await ConstruirLineasCobrosPorAgrupacionAsync(
            salida,
            solicitudAgencia,
            cancellationToken).ConfigureAwait(false);

        var respuesta = IncentivosMisVentasConsultarRespuestaMapeoHelper.Construir(
            salida,
            solicitudAgencia,
            ciudad,
            departamento,
            new IncentivosMisVentasConsultarRespuestaMapeoHelper.ParametrosEnriquecimientoConsultarRespuesta(
                tramosComisionMeta,
                referenciasPuntosPorProducto,
                lineasCobrosMesActual,
                lineasCobrosMesesAnteriores));

        return new ConsultaIncentivoMisVentasResultadoOrquestacion(respuesta, salida);
    }

    private async Task<IReadOnlyList<IncentivosMisVentasTramoComisionMetaDto>> ConstruirTramosComisionMetaMensualAsync(
        ConsultarIncentivosPorAgenciaRequest solicitud,
        CancellationToken cancellationToken)
    {
        if (!IntentarResolverIdCompaniaVentas(solicitud, out var idCompania))
        {
            return Array.Empty<IncentivosMisVentasTramoComisionMetaDto>();
        }

        Guid? idPerfilUsuario = null;
        if (solicitud.IdUsuarioVendedorConsulta is { } idUsuario && idUsuario != Guid.Empty)
        {
            var contexto = await _proveedorContextoPerfilZonificacionVenta
                .ObtenerParaUsuarioAsync(idUsuario, cancellationToken)
                .ConfigureAwait(false);
            idPerfilUsuario = contexto.IdPerfil;
        }

        var grupos = await _parametrizacionIncentivoRepositorio
            .ObtenerParametrosMetaValorMonetarioYCantidadVigenciaAbiertaAgrupadosPorIdPerfilAsync(
                idCompania,
                cancellationToken)
            .ConfigureAwait(false);

        var grupo = IncentivosMisVentasTramosComisionMetaDesdeParametrosHelper.SeleccionarGrupoPorIdPerfil(
            grupos,
            idPerfilUsuario);

        if (grupo == null)
        {
            return Array.Empty<IncentivosMisVentasTramoComisionMetaDto>();
        }

        return IncentivosMisVentasTramosComisionMetaDesdeParametrosHelper.MapearDesdeTramosPareados(grupo.TramosMeta);
    }

    private async Task<(IReadOnlyList<IncentivosMisVentasLineaMetricaDto> MesActual, IReadOnlyList<IncentivosMisVentasLineaMetricaDto> MesesAnteriores)>
        ConstruirLineasCobrosPorAgrupacionAsync(
            ConsultarIncentivosPorAgenciaConsultaSalidaDto salida,
            ConsultarIncentivosPorAgenciaRequest solicitud,
            CancellationToken cancellationToken)
    {
        if (!IntentarResolverIdCompaniaVentas(solicitud, out var idCompania) || !solicitud.FechaFin.HasValue)
        {
            return (Array.Empty<IncentivosMisVentasLineaMetricaDto>(), Array.Empty<IncentivosMisVentasLineaMetricaDto>());
        }

        var fechaFinDt = solicitud.FechaFin!.Value.Date;
        var fechaInicioDt = solicitud.FechaInicio?.Date ?? fechaFinDt;
        if (fechaInicioDt > fechaFinDt)
        {
            (fechaInicioDt, fechaFinDt) = (fechaFinDt, fechaInicioDt);
        }

        var fechaVigencia = DateOnly.FromDateTime(fechaFinDt);
        var fechaInicioRango = DateOnly.FromDateTime(fechaInicioDt);
        var fechaFinRango = DateOnly.FromDateTime(fechaFinDt);

        var parametros = await _parametrizacionIncentivoRepositorio
            .ObtenerParametrosPorCodigoIncentivoAsync(
                IncentivosPorAgenciaParametrizacionConstantes.CodigoIncentivo,
                idCompania,
                fechaVigencia,
                cancellationToken)
            .ConfigureAwait(false);

        var candidatosAgrupacion = await _parametrizacionIncentivoRepositorio
            .ObtenerParametrosPorCompaniaTiposParametroYRangoVigenciaAsync(
                idCompania,
                new[]
                {
                    IncentivosPorAgenciaParametrizacionConstantes.TipoParametroAgrupacionPorProducto,
                    IncentivosPorAgenciaParametrizacionConstantes.TipoParametroAgrupacionPorGrupoProducto
                },
                fechaInicioRango,
                fechaFinRango,
                cancellationToken)
            .ConfigureAwait(false);

        IncentivoParametrosListaFusionAgrupacionHelper.FusionarFilasAgrupacionSiFaltanEnLista(parametros, candidatosAgrupacion);

        var agrupadasPorMes = VentasPrimeraCuotaCubPeriodoFilasDominioDesdeRespuestaDtoHelper.MapearLista(salida.VentasPrimeraCuotaCubPorPeriodo);
        var filasMensualesTabla = salida.Filas
            .Where(f => !f.EsFilaTotales)
            .OrderBy(f => f.ReferenciaPrimerDiaMesCalendario ?? DateTime.MaxValue)
            .ToList();

        var (lineasAct, lineasAnt) = IncentivosMisVentasCobrosAgrupacionPuntosPorMesHelper
            .ConstruirLineasCobrosPorAgrupacionMesActualYMesesAnteriores(agrupadasPorMes, filasMensualesTabla, parametros);

        return (
            IncentivosMisVentasCobrosAgrupacionLineasApiMapeoHelper.MapearALineasMetricas(lineasAct),
            IncentivosMisVentasCobrosAgrupacionLineasApiMapeoHelper.MapearALineasMetricas(lineasAnt));
    }

    private async Task<IReadOnlyList<IncentivosMisVentasProductoPuntosDto>> ConstruirReferenciasPuntosPorProductoAsync(
        ConsultarIncentivosPorAgenciaRequest solicitud,
        CancellationToken cancellationToken)
    {
        if (!IntentarResolverIdCompaniaVentas(solicitud, out var idCompania))
        {
            return Array.Empty<IncentivosMisVentasProductoPuntosDto>();
        }

        var parametros = await _parametrizacionIncentivoRepositorio
            .ObtenerParametrosAgrupacionCatalogoYPuntosNumeroPuntosVigenciaAbiertaPorCompaniaAsync(
                idCompania,
                cancellationToken)
            .ConfigureAwait(false);

        var catalogo = IncentivosReferenciasCatalogoPuntosDesdeParametrosHelper.ConstruirLista(
            parametros,
            FiltroTipoFilaCatalogoAgrupacionPuntos.TipoContieneAgrupa);

        return IncentivosMisVentasReferenciasPuntosPorProductoDesdeCatalogoHelper.MapearDesdeReferenciasCatalogo(catalogo);
    }

    private static bool IntentarResolverIdCompaniaVentas(
        ConsultarIncentivosPorAgenciaRequest solicitud,
        out Guid idCompania)
    {
        idCompania = Guid.Empty;
        if (Guid.TryParse(solicitud.IdCompania, out var g1) && g1 != Guid.Empty)
        {
            idCompania = g1;
            return true;
        }

        if (Guid.TryParse(solicitud.CompaniaId, out var g2) && g2 != Guid.Empty)
        {
            idCompania = g2;
            return true;
        }

        return false;
    }
}
