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
/// Implementación de precarga para incentivos por agencia: flujo internacional (CUB + digitalización opcional) o Hunter (conteo por mes con <c>Ventas</c> y <c>ZonificacionVenta</c> por vendedor, sin CUB ni digitalización).
/// </summary>
public sealed class IncentivosPorAgenciaVentasPrimeraCuotaCubPrecargaServicio
    : IIncentivosPorAgenciaVentasPrimeraCuotaCubPrecargaServicio
{
    private const string ClaveLogIdCompania = "IdCompania";

    private readonly IZonificacionVentaRepositorio _zonificacionVentaRepositorio;
    private readonly IServicioUsuarios _servicioUsuarios;
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el servicio con repositorio de zonificación, servicio de usuarios, repositorio de ventas y logger.
    /// </summary>
    public IncentivosPorAgenciaVentasPrimeraCuotaCubPrecargaServicio(
        IZonificacionVentaRepositorio zonificacionVentaRepositorio,
        IServicioUsuarios servicioUsuarios,
        IVentaRepositorio ventaRepositorio,
        ILoggerPort loggerEventGrid)
    {
        _zonificacionVentaRepositorio = zonificacionVentaRepositorio
            ?? throw new ArgumentNullException(nameof(zonificacionVentaRepositorio));
        _servicioUsuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task PrecargarAsync(
        ConsultaIncentivosPorAgenciaContextoConstruccion contexto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contexto);
        cancellationToken.ThrowIfCancellationRequested();

        var solicitud = contexto.Solicitud;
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

        if (idsLugarFiltrados.Count == 0)
        {
            contexto.IdsLugarAlcanceConsultaPresupuesto = Array.Empty<Guid>();
            contexto.VentasPrimeraCuotaCubPorMesAgrupadas = new List<VentasPrimeraCuotaCubPorMesLectura>();
            contexto.DistribucionPrimeraCuotaCubPorZona = new List<VentasPrimeraCuotaCubPorZonaConteoLectura>();
            contexto.IdsVentasPrecargaCubConNumeroCertificado = new HashSet<Guid>();
            _loggerEventGrid.Info(
                "Incentivos por agencia: sin IdLugar tras filtros geográficos; precarga CUB vacía.",
                new Dictionary<string, string>
                {
                    { ClaveLogIdCompania, idCompania.ToString() }
                });
            return;
        }

        var idsLista = idsLugarFiltrados as List<Guid> ?? idsLugarFiltrados.ToList();
        contexto.IdsLugarAlcanceConsultaPresupuesto = idsLista;
        if (contexto.EsFlujoHunterIncentivosPorAgencia)
        {
            await PrecargarHunterVentasPorMesEnContextoAsync(
                    contexto,
                    idCompania,
                    solicitud,
                    idsLista,
                    cancellationToken)
                .ConfigureAwait(false);
            return;
        }

        await PrecargarVentasPrimeraCuotaCubPorPeriodoEnContextoAsync(
                contexto,
                idCompania,
                solicitud,
                idsLista,
                cancellationToken)
            .ConfigureAwait(false);

        await AplicarFiltroZonaYDistribucionVentasCubEnContextoAsync(
                contexto,
                idCompania,
                solicitud,
                cancellationToken)
            .ConfigureAwait(false);

        await RellenarIdsVentasPrecargaCubConNumeroCertificadoAsync(contexto, cancellationToken)
            .ConfigureAwait(false);

        await PrecargarMetricasVentasPeriodoContratoAffinityAsync(
                contexto,
                idCompania,
                solicitud,
                idsLista,
                cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task PrecargarHunterVentasPorMesEnContextoAsync(
        ConsultaIncentivosPorAgenciaContextoConstruccion contexto,
        Guid idCompania,
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        List<Guid> idsLugarFiltradosLista,
        CancellationToken cancellationToken)
    {
        var mesesConDatos = await _ventaRepositorio
            .AgruparConteoVentasCompletadasPorMesConZonificacionPorVendedorAsync(
                idCompania,
                idsLugarFiltradosLista,
                solicitud.FechaInicio!.Value.Date,
                solicitud.FechaFin!.Value.Date,
                cancellationToken)
            .ConfigureAwait(false);

        contexto.VentasPrimeraCuotaCubPorMesAgrupadas =
            VentaPrimeraCuotaCubPorRangoAgrupacionPorMesHelper.CompletarRangoMesesVacios(
                mesesConDatos,
                solicitud.FechaInicio.Value.Date,
                solicitud.FechaFin!.Value.Date);

        contexto.DistribucionPrimeraCuotaCubPorZona = new List<VentasPrimeraCuotaCubPorZonaConteoLectura>();
        contexto.IdsVentasPrecargaCubConNumeroCertificado = new HashSet<Guid>();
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
        List<Guid> idsLugarFiltradosLista,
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
                    idVendedor: null,
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);
    }

    private static async Task PrecargarMetricasVentasPeriodoContratoAffinityAsync(
        ConsultaIncentivosPorAgenciaContextoConstruccion contexto,
        Guid idCompania,
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        List<Guid> idsLugarFiltradosLista,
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

    private async Task<IReadOnlyList<Guid>> ResolverIdsLugarSegunFiltrosAsync(
        Guid idCompania,
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        CancellationToken cancellationToken)
    {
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

        var idsSolicitadosExplicitos = ParsearGuidsDesdeCadenas(solicitud.IdLugar);
        if (idsSolicitadosExplicitos.Count > 0)
        {
            var permitidos = idsLugaresConAsignacion.ToHashSet();
            return idsSolicitadosExplicitos.Where(permitidos.Contains).ToList();
        }

        var lugarIdZona = await _servicioUsuarios
            .ObtenerIdZonaPorIdsLugarAsync(idsLugaresConAsignacion, cancellationToken)
            .ConfigureAwait(false);

        var idsZonas = lugarIdZona.Values.Distinct().ToList();
        var zonasConRuta = await _servicioUsuarios
            .ObtenerZonasConRutaAsync(idsZonas, idCompania, cancellationToken)
            .ConfigureAwait(false);

        var criteriosRegion = await ResolverTextosJerarquiaDesdeListaAsync(solicitud.Region, cancellationToken)
            .ConfigureAwait(false);
        var criteriosZona = await ResolverTextosJerarquiaDesdeListaAsync(solicitud.Zona, cancellationToken)
            .ConfigureAwait(false);

        var porJerarquia = idsLugaresConAsignacion
            .Where(id =>
            {
                if (!lugarIdZona.TryGetValue(id, out var idZona))
                {
                    return false;
                }

                if (!zonasConRuta.TryGetValue(idZona, out var datosZona))
                {
                    return false;
                }

                return IncentivosPorAgenciaJerarquiaGeograficaFiltroHelper.CoincideRutaJerarquiaConCriteriosRegionYZona(
                    datosZona.RutaJerarquia ?? datosZona.Nombre,
                    criteriosRegion,
                    criteriosZona);
            })
            .ToHashSet();

        if (porJerarquia.Count == 0)
        {
            return Array.Empty<Guid>();
        }

        var refinado = await ResolverLugaresDesdeListaAgenciaAsync(
                idCompania,
                solicitud.Agencia,
                porJerarquia,
                cancellationToken)
            .ConfigureAwait(false);

        if (refinado != null)
        {
            return refinado;
        }

        if (!ListaAgenciaEsSoloTodas(solicitud.Agencia))
        {
            _loggerEventGrid.Info(
                "Agencia: valores no resueltos como GUID o IdAffinity; se aplican todos los lugares que coinciden con región y zona.",
                new Dictionary<string, string>());
        }

        return porJerarquia.ToList();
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

    private async Task<List<Guid>> ObtenerRaicesLugarDesdeValoresAgenciaAsync(
        IReadOnlyList<string> agencia,
        CancellationToken cancellationToken)
    {
        var raices = new List<Guid>();
        foreach (var item in agencia)
        {
            if (IncentivosPorAgenciaJerarquiaGeograficaFiltroHelper.EsValorFiltroTodas(item))
            {
                continue;
            }

            if (Guid.TryParse(item.AsSpan().Trim(), out var g) && g != Guid.Empty)
            {
                raices.Add(g);
            }
            else if (int.TryParse(item.AsSpan().Trim(), out var aff) && aff > 0)
            {
                var idL = await _servicioUsuarios
                    .ObtenerIdLugarPorIdAffinityAsync(aff, cancellationToken)
                    .ConfigureAwait(false);
                if (idL.HasValue)
                {
                    raices.Add(idL.Value);
                }
            }
        }

        return raices;
    }

    private async Task<IReadOnlyList<Guid>?> ResolverLugaresDesdeListaAgenciaAsync(
        Guid idCompania,
        IReadOnlyList<string>? agencia,
        HashSet<Guid> permitidos,
        CancellationToken cancellationToken)
    {
        if (ListaAgenciaEsSoloTodas(agencia))
        {
            return null;
        }

        var raices = await ObtenerRaicesLugarDesdeValoresAgenciaAsync(agencia!, cancellationToken)
            .ConfigureAwait(false);
        if (raices.Count == 0)
        {
            return null;
        }

        var union = new HashSet<Guid>();
        foreach (var raiz in raices.Distinct())
        {
            var expandidos = await _servicioUsuarios
                .ObtenerIdsLugaresIncluyendoHijosAsync(raiz, idCompania, cancellationToken)
                .ConfigureAwait(false);
            foreach (var x in expandidos.Where(permitidos.Contains))
            {
                union.Add(x);
            }
        }

        return union.ToList();
    }

    private static bool ListaAgenciaEsSoloTodas(IReadOnlyList<string>? agencia)
    {
        return agencia == null || agencia.Count == 0
            || agencia.All(IncentivosPorAgenciaJerarquiaGeograficaFiltroHelper.EsValorFiltroTodas);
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
