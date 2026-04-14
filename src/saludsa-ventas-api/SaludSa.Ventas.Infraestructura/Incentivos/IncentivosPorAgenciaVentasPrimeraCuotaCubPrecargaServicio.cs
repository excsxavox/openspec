using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;

namespace SaludSa.Ventas.Infraestructura.Incentivos;

/// <summary>
/// Implementación de precarga para incentivos por agencia: CUB primera cuota, distribución por zona, métricas Affinity y certificados.
/// </summary>
public sealed class IncentivosPorAgenciaVentasPrimeraCuotaCubPrecargaServicio
    : IIncentivosPorAgenciaVentasPrimeraCuotaCubPrecargaServicio
{
    private const string ClaveLogIdCompania = "IdCompania";

    private readonly IZonificacionVentaRepositorio _zonificacionVentaRepositorio;
    private readonly IServicioUsuarios _servicioUsuarios;
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly ILogger<IncentivosPorAgenciaVentasPrimeraCuotaCubPrecargaServicio> _loggerCalculoConsola;

    /// <summary>
    /// Inicializa el servicio con repositorio de zonificación, servicio de usuarios, repositorio de ventas y loggers.
    /// </summary>
    /// <param name="loggerCalculoConsola">Logger de consola para diagnosticar CUB, lugares y filtro por zona.</param>
    public IncentivosPorAgenciaVentasPrimeraCuotaCubPrecargaServicio(
        IZonificacionVentaRepositorio zonificacionVentaRepositorio,
        IServicioUsuarios servicioUsuarios,
        IVentaRepositorio ventaRepositorio,
        ILoggerPort loggerEventGrid,
        ILogger<IncentivosPorAgenciaVentasPrimeraCuotaCubPrecargaServicio> loggerCalculoConsola)
    {
        _zonificacionVentaRepositorio = zonificacionVentaRepositorio
            ?? throw new ArgumentNullException(nameof(zonificacionVentaRepositorio));
        _servicioUsuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _loggerCalculoConsola = loggerCalculoConsola ?? throw new ArgumentNullException(nameof(loggerCalculoConsola));
    }

    /// <inheritdoc />
    public async Task PrecargarAsync(
        ConsultaIncentivosPorAgenciaContextoConstruccion contexto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contexto);
        cancellationToken.ThrowIfCancellationRequested();

        var solicitud = contexto.Solicitud;
        var idVendedorFiltroLog = ResolverIdVendedorFiltroPrecarga(solicitud);
        _loggerCalculoConsola.LogInformation(
            "[incentivos-precarga-cub] Inicio: FiltroVendedorEnPrecargaTieneValor={Tiene} PrefijoVendedor={Pref} ExcluirCub={Excluir}",
            idVendedorFiltroLog.HasValue,
            idVendedorFiltroLog.HasValue ? idVendedorFiltroLog.Value.ToString("N")[..8] + "…" : "(null)",
            solicitud.ExcluirCubEnPrecargaIncentivosPorAgencia);
        var (tieneCompania, idCompania, _) =
            await IncentivosPorAgenciaIdCompaniaConsultaResolutor.ResolverIdCompaniaParaConsultaVentasAsync(
                solicitud,
                _servicioUsuarios,
                cancellationToken).ConfigureAwait(false);

        if (!tieneCompania)
        {
            contexto.IdsLugarAlcanceConsultaPresupuesto = null;
            contexto.VentasPrimeraCuotaCubPorMesAgrupadas = new List<VentasPrimeraCuotaCubPorMesLectura>();
            contexto.DistribucionPrimeraCuotaCubPorZona = new List<VentasPrimeraCuotaCubPorZonaConteoLectura>();
            contexto.IdsVentasPrecargaCubConNumeroCertificado = new HashSet<Guid>();
            _loggerEventGrid.Info(
                "Incentivos por agencia: no se resolvió IdCompania para ventas (idTenant, idAffinity o GUID compañía); precarga CUB vacía.",
                new Dictionary<string, string>
                {
                    { "IdTenant", solicitud.IdTenant ?? string.Empty },
                    { "IdAffinity", solicitud.IdAffinity ?? string.Empty }
                });
            return;
        }

        var idsLugarFiltrados = await ResolverIdsLugarSegunFiltrosAsync(
                idCompania,
                solicitud,
                cancellationToken)
            .ConfigureAwait(false);

        if (idsLugarFiltrados != null && idsLugarFiltrados.Count == 0)
        {
            contexto.IdsLugarAlcanceConsultaPresupuesto = Array.Empty<Guid>();
            contexto.VentasPrimeraCuotaCubPorMesAgrupadas = new List<VentasPrimeraCuotaCubPorMesLectura>();
            contexto.DistribucionPrimeraCuotaCubPorZona = new List<VentasPrimeraCuotaCubPorZonaConteoLectura>();
            contexto.IdsVentasPrecargaCubConNumeroCertificado = new HashSet<Guid>();
            _loggerEventGrid.Info(
                "Incentivos por agencia: idLugar explícitos no coinciden con zonificación activa; precarga CUB vacía.",
                new Dictionary<string, string>
                {
                    { ClaveLogIdCompania, idCompania.ToString() }
                });
            return;
        }

        IReadOnlyCollection<Guid>? idsParaVentas = idsLugarFiltrados == null
            ? null
            : (idsLugarFiltrados as List<Guid> ?? idsLugarFiltrados.ToList());
        contexto.IdsLugarAlcanceConsultaPresupuesto = idsParaVentas as IReadOnlyList<Guid>;
        if (idsLugarFiltrados == null)
        {
            _loggerCalculoConsola.LogInformation(
                "[incentivos-precarga-cub] Sin idLugar en solicitud: consultas de ventas sin filtro por IdLugar.");
        }
        else
        {
            _loggerCalculoConsola.LogInformation(
                "[incentivos-precarga-cub] IdsLugar explícitos en zonificación activa: {Cantidad}",
                idsLugarFiltrados.Count);
        }

        if (solicitud.ExcluirCubEnPrecargaIncentivosPorAgencia)
        {
            contexto.VentasPrimeraCuotaCubPorMesAgrupadas = new List<VentasPrimeraCuotaCubPorMesLectura>();
            contexto.DistribucionPrimeraCuotaCubPorZona = new List<VentasPrimeraCuotaCubPorZonaConteoLectura>();
            contexto.IdsVentasPrecargaCubConNumeroCertificado = new HashSet<Guid>();
            await PrecargarMetricasVentasPeriodoContratoAffinityAsync(
                    contexto,
                    idCompania,
                    solicitud,
                    idsParaVentas,
                    ResolverIdVendedorFiltroPrecarga(solicitud),
                    cancellationToken)
                .ConfigureAwait(false);
            return;
        }

        var idVendedorFiltroPrecarga = ResolverIdVendedorFiltroPrecarga(solicitud);
        await PrecargarVentasPrimeraCuotaCubPorPeriodoEnContextoAsync(
                contexto,
                idCompania,
                solicitud,
                idsParaVentas,
                idVendedorFiltroPrecarga,
                cancellationToken)
            .ConfigureAwait(false);

        var cubTrasCarga = contexto.VentasPrimeraCuotaCubPorMesAgrupadas;
        var filasDetalleTrasCarga = cubTrasCarga?.Sum(m => m.Filas.Count) ?? 0;
        _loggerCalculoConsola.LogInformation(
            "[incentivos-precarga-cub] Tras carga CUB (antes filtro zona en solicitud): Meses={Meses} FilasDetalleCub={Filas}",
            cubTrasCarga?.Count ?? 0,
            filasDetalleTrasCarga);

        await AplicarFiltroZonaYDistribucionVentasCubEnContextoAsync(
                contexto,
                idCompania,
                solicitud,
                cancellationToken)
            .ConfigureAwait(false);

        await RellenarIdsVentasPrecargaCubConNumeroCertificadoAsync(contexto, cancellationToken)
            .ConfigureAwait(false);

        var cubTrasZona = contexto.VentasPrimeraCuotaCubPorMesAgrupadas;
        var filasTrasZona = cubTrasZona?.Sum(m => m.Filas.Count) ?? 0;
        _loggerCalculoConsola.LogInformation(
            "[incentivos-precarga-cub] Tras filtro zona CUB (criterios solicitud): Meses={Meses} FilasDetalleCub={Filas} IdsVentasConCertificado={Cert}",
            cubTrasZona?.Count ?? 0,
            filasTrasZona,
            contexto.IdsVentasPrecargaCubConNumeroCertificado?.Count ?? 0);

        await PrecargarMetricasVentasPeriodoContratoAffinityAsync(
                contexto,
                idCompania,
                solicitud,
                idsParaVentas,
                idVendedorFiltroPrecarga,
                cancellationToken)
            .ConfigureAwait(false);

        var met = contexto.MetricasVentasPeriodoContratoAffinityPorMes;
        var sumCantMet = met?.Sum(m => m.Cantidad) ?? 0;
        _loggerCalculoConsola.LogInformation(
            "[incentivos-precarga-cub] Metricas ventas Affinity por mes: Meses={Meses} SumaCantidadVentasPorMes={Cant}",
            met?.Count ?? 0,
            sumCantMet);
    }

    private static Guid? ResolverIdVendedorFiltroPrecarga(ConsultarIncentivosPorAgenciaSolicitudDto solicitud)
    {
        var u = solicitud.IdUsuarioVendedorConsulta;
        return u is { } id && id != Guid.Empty ? id : null;
    }

    private async Task RellenarIdsVentasPrecargaCubConNumeroCertificadoAsync(
        ConsultaIncentivosPorAgenciaContextoConstruccion contexto,
        CancellationToken cancellationToken)
    {
        contexto.IdsVentasPrecargaCubConNumeroCertificado = new HashSet<Guid>();
        var agrupadas = contexto.VentasPrimeraCuotaCubPorMesAgrupadas;
        if (agrupadas == null || agrupadas.Count == 0)
        {
            return;
        }

        var idsVentas = agrupadas
            .SelectMany(m => m.Filas)
            .Select(f => f.IdVentas)
            .Distinct()
            .ToList();

        if (idsVentas.Count == 0)
        {
            return;
        }

        var conNumeroCertificado = await _ventaRepositorio
            .ObtenerIdsVentasConNumeroCertificadoEnDocumentosActivosAsync(idsVentas, cancellationToken)
            .ConfigureAwait(false);

        contexto.IdsVentasPrecargaCubConNumeroCertificado = conNumeroCertificado;
    }

    private static async Task PrecargarVentasPrimeraCuotaCubPorPeriodoEnContextoAsync(
        ConsultaIncentivosPorAgenciaContextoConstruccion contexto,
        Guid idCompania,
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        IReadOnlyCollection<Guid>? idsLugarFiltradosLista,
        Guid? idVendedorFiltro,
        CancellationToken cancellationToken)
    {
        if (contexto.VentasPeriodoServicio == null)
        {
            throw new InvalidOperationException(
                "Falta IVentasPeriodoServicio en el contexto de construcción de incentivos por agencia.");
        }

        contexto.VentasPrimeraCuotaCubPorMesAgrupadas =
            await contexto.VentasPeriodoServicio
                .ObtenerVentasPrimeraCuotaCubAgrupadasPorMesAsync(
                    idCompania,
                    idsLugarFiltradosLista,
                    solicitud.FechaInicio!.Value.Date,
                    solicitud.FechaFin!.Value.Date,
                    completarMesesVaciosEnRango: true,
                    idVendedor: idVendedorFiltro,
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);
    }

    private static async Task PrecargarMetricasVentasPeriodoContratoAffinityAsync(
        ConsultaIncentivosPorAgenciaContextoConstruccion contexto,
        Guid idCompania,
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        IReadOnlyCollection<Guid>? idsLugarFiltradosLista,
        Guid? idVendedorFiltro,
        CancellationToken cancellationToken)
    {
        if (contexto.VentasPeriodoServicio == null)
        {
            throw new InvalidOperationException(
                "Falta IVentasPeriodoServicio en el contexto de construcción de incentivos por agencia.");
        }

        contexto.MetricasVentasPeriodoContratoAffinityPorMes =
            await contexto.VentasPeriodoServicio
                .ObtenerVentasCompletadasConContratoAffinityAgrupadasPorMesAsync(
                    idCompania,
                    idsLugarFiltradosLista,
                    solicitud.FechaInicio!.Value.Date,
                    solicitud.FechaFin!.Value.Date,
                    completarMesesVaciosEnRango: true,
                    idVendedor: idVendedorFiltro,
                    cancellationToken)
                .ConfigureAwait(false);
    }

    private async Task AplicarFiltroZonaYDistribucionVentasCubEnContextoAsync(
        ConsultaIncentivosPorAgenciaContextoConstruccion contexto,
        Guid idCompania,
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        CancellationToken cancellationToken)
    {
        var agrupadas = contexto.VentasPrimeraCuotaCubPorMesAgrupadas;
        if (agrupadas == null || agrupadas.Count == 0)
        {
            contexto.DistribucionPrimeraCuotaCubPorZona = new List<VentasPrimeraCuotaCubPorZonaConteoLectura>();
            return;
        }

        var planas = agrupadas.SelectMany(m => m.Filas).ToList();
        if (planas.Count == 0)
        {
            contexto.DistribucionPrimeraCuotaCubPorZona = new List<VentasPrimeraCuotaCubPorZonaConteoLectura>();
            return;
        }

        var idsLugar = planas.Select(f => f.IdLugar).Where(id => id != Guid.Empty).Distinct().ToList();
        var lugarIdZona = await _servicioUsuarios
            .ObtenerIdZonaPorIdsLugarAsync(idsLugar, cancellationToken)
            .ConfigureAwait(false);
        var idsZonas = lugarIdZona.Values.Where(z => z != Guid.Empty).Distinct().ToList();
        var zonasConRuta = idsZonas.Count > 0
            ? await _servicioUsuarios
                .ObtenerZonasConRutaAsync(idsZonas, idCompania, cancellationToken)
                .ConfigureAwait(false)
            : new Dictionary<Guid, (string? Nombre, string? RutaJerarquia)>();

        var criteriosZona = await ResolverTextosJerarquiaDesdeListaAsync(solicitud.Zona, cancellationToken)
            .ConfigureAwait(false);
        var filtradas = VentasPrimeraCuotaCubPorZonaPeriodoHelper.FiltrarFilasCubPorCriteriosZona(
            planas,
            lugarIdZona,
            zonasConRuta,
            criteriosZona);

        contexto.VentasPrimeraCuotaCubPorMesAgrupadas = VentaPrimeraCuotaCubPorRangoAgrupacionPorMesHelper
            .AgruparPorMesCalendarioFechaVentaCompletandoRango(
                filtradas,
                solicitud.FechaInicio!.Value.Date,
                solicitud.FechaFin!.Value.Date);

        contexto.DistribucionPrimeraCuotaCubPorZona = VentasPrimeraCuotaCubPorZonaPeriodoHelper
            .CalcularDistribucionConteoPorZona(filtradas, lugarIdZona, zonasConRuta);
    }

    private async Task<IReadOnlyList<Guid>?> ResolverIdsLugarSegunFiltrosAsync(
        Guid idCompania,
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        CancellationToken cancellationToken)
    {
        var idsSolicitadosExplicitos = ParsearGuidsDesdeCadenas(solicitud.IdLugar);
        if (idsSolicitadosExplicitos.Count == 0)
        {
            return null;
        }

        var zonificaciones = await _zonificacionVentaRepositorio
            .ConsultarTodosAsync(
                new ConsultarZonificacionVentaFiltros(IdCompania: idCompania, Activo: true),
                cancellationToken)
            .ConfigureAwait(false);

        var idsLugaresConAsignacion = zonificaciones
            .Select(z => z.IdLugar)
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();

        if (idsLugaresConAsignacion.Count == 0)
        {
            return Array.Empty<Guid>();
        }

        var permitidos = idsLugaresConAsignacion.ToHashSet();
        return idsSolicitadosExplicitos.Where(permitidos.Contains).ToList();
    }

    private async Task<List<string>> ResolverTextosJerarquiaDesdeListaAsync(
        List<string>? valores,
        CancellationToken cancellationToken)
    {
        if (valores == null || valores.Count == 0)
        {
            return new List<string>();
        }

        var salida = new List<string>();
        foreach (var v in valores)
        {
            if (string.IsNullOrWhiteSpace(v) || IncentivosPorAgenciaJerarquiaGeograficaFiltroHelper.EsValorFiltroTodas(v))
            {
                continue;
            }

            if (int.TryParse(v.AsSpan().Trim(), out var aff) && aff > 0)
            {
                var nombre = await _servicioUsuarios
                    .ObtenerNombreZonaPorIdAffinityAsync(aff, cancellationToken)
                    .ConfigureAwait(false);
                if (!string.IsNullOrWhiteSpace(nombre))
                {
                    salida.Add(nombre);
                }
            }
            else
            {
                salida.Add(v.Trim());
            }
        }

        return salida;
    }

    private static List<Guid> ParsearGuidsDesdeCadenas(List<string>? valores)
    {
        if (valores == null || valores.Count == 0)
        {
            return new List<Guid>();
        }

        var vistos = new HashSet<Guid>();
        var resultado = new List<Guid>();
        foreach (var v in valores)
        {
            if (string.IsNullOrWhiteSpace(v))
            {
                continue;
            }

            if (Guid.TryParse(v.AsSpan().Trim(), out var g) && g != Guid.Empty && vistos.Add(g))
            {
                resultado.Add(g);
            }
        }

        return resultado;
    }
}
