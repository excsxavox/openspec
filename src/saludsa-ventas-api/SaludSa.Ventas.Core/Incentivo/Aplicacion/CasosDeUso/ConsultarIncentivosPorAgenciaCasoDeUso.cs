using System.Collections.Generic;
using System.Linq;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.CadenaResponsabilidad;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;
using SaludSa.Ventas.Core.Incentivo.Dominio.Repositorios;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;
using ZonificacionVentaEntidad = SaludSa.Ventas.Core.ZonificacionVenta.Entidades.ZonificacionVenta;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que consulta incentivos por agencia: dos flujos por cliente (internacional u otros), cadena interna de tabla (filas mensuales y totales)
/// y precarga vía <see cref="IIncentivosPorAgenciaVentasPrimeraCuotaCubPrecargaServicio"/>: internacional (CUB + digitalización) o Hunter (conteo por mes con zonificación por vendedor).
/// </summary>
public class ConsultarIncentivosPorAgenciaCasoDeUso : IConsultarIncentivosPorAgenciaCasoDeUso
{
    private const string MensajeNingunFlujoClienteAplica =
        "Ningún manejador de flujo por cliente pudo procesar la solicitud de incentivos por agencia.";

    private const string MensajeSponsorRequerido =
        "Debe indicar el sponsor: idTenant (GUID o IdAffinity numérico), idAffinity o idCompania/companiaId (GUID).";
    private const string MensajePeriodoRequerido = "El periodo es requerido.";
    private const string MensajeFechasRequeridas = "Las fechas de inicio y fin del rango son requeridas.";
    private const string MensajeFechaInicioMayorQueFin = "La fecha de inicio no puede ser posterior a la fecha de fin.";

    private readonly IEnumerable<IIncentivosPorAgenciaFlujoClienteManejador> _manejadoresFlujoCliente;
    private readonly IVentasPeriodoServicio _ventasPeriodoServicio;
    private readonly IIncentivosPorAgenciaVentasPrimeraCuotaCubPrecargaServicio _precargaVentasPrimeraCuotaCub;
    private readonly IParametrizacionIncentivoRepositorio _parametrizacionIncentivoRepositorio;
    private readonly IServicioUsuarios _servicioUsuarios;
    private readonly IPresupuestoRepositorio _presupuestoRepositorio;
    private readonly IObtenerNombrePerfilPorId _obtenerNombrePerfilPorId;
    private readonly IZonificacionVentaRepositorio _zonificacionVentaRepositorio;

    /// <summary>
    /// Inicializa el caso de uso con los manejadores de flujo por cliente, el servicio de ventas por periodo (contexto para CUB)
    /// y la precarga compartida de ventas + CUB tras el flujo elegido.
    /// </summary>
    /// <param name="manejadoresFlujoCliente">Cadena por IdAffinity registrada en infraestructura.</param>
    /// <param name="ventasPeriodoServicio">Consulta ventas + primera cuota CUB agrupadas por mes.</param>
    /// <param name="precargaVentasPrimeraCuotaCub">Resolución de compañía, lugares y relleno del contexto CUB.</param>
    /// <param name="parametrizacionIncentivoRepositorio">Lectura de <c>IncentivoParametros</c> para meta Hunter (presupuesto por ejecutivo).</param>
    /// <param name="servicioUsuarios">Resolución de <c>IdCompania</c> alineada con la precarga.</param>
    /// <param name="presupuestoRepositorio">Lectura de <c>Incentivos.Presupuesto</c> para número de ejecutivos cuando la solicitud lo indica.</param>
    /// <param name="obtenerNombrePerfilPorId">Resolución del nombre de perfil (gRPC Perfil) para identificar filas «asesor» en <c>CMP_NUMERO_METAS</c>.</param>
    /// <param name="zonificacionVentaRepositorio">Zonificación vendedor–lugar para vigencias y perfil en el desglose «ventas realizadas».</param>
    public ConsultarIncentivosPorAgenciaCasoDeUso(
        IEnumerable<IIncentivosPorAgenciaFlujoClienteManejador> manejadoresFlujoCliente,
        IVentasPeriodoServicio ventasPeriodoServicio,
        IIncentivosPorAgenciaVentasPrimeraCuotaCubPrecargaServicio precargaVentasPrimeraCuotaCub,
        IParametrizacionIncentivoRepositorio parametrizacionIncentivoRepositorio,
        IServicioUsuarios servicioUsuarios,
        IPresupuestoRepositorio presupuestoRepositorio,
        IObtenerNombrePerfilPorId obtenerNombrePerfilPorId,
        IZonificacionVentaRepositorio zonificacionVentaRepositorio)
    {
        _manejadoresFlujoCliente = manejadoresFlujoCliente ?? throw new ArgumentNullException(nameof(manejadoresFlujoCliente));
        _ventasPeriodoServicio = ventasPeriodoServicio ?? throw new ArgumentNullException(nameof(ventasPeriodoServicio));
        _precargaVentasPrimeraCuotaCub = precargaVentasPrimeraCuotaCub
            ?? throw new ArgumentNullException(nameof(precargaVentasPrimeraCuotaCub));
        _parametrizacionIncentivoRepositorio = parametrizacionIncentivoRepositorio
            ?? throw new ArgumentNullException(nameof(parametrizacionIncentivoRepositorio));
        _servicioUsuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
        _presupuestoRepositorio = presupuestoRepositorio ?? throw new ArgumentNullException(nameof(presupuestoRepositorio));
        _obtenerNombrePerfilPorId = obtenerNombrePerfilPorId ?? throw new ArgumentNullException(nameof(obtenerNombrePerfilPorId));
        _zonificacionVentaRepositorio = zonificacionVentaRepositorio
            ?? throw new ArgumentNullException(nameof(zonificacionVentaRepositorio));
    }

    /// <inheritdoc />
    public async Task<ConsultarIncentivosPorAgenciaConsultaSalidaDto> EjecutarAsync(
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(solicitud);

        AjustarRangoFechasSiPeriodoMensual(solicitud);
        ValidarFiltrosObligatorios(solicitud);

        var contexto = new ConsultaIncentivosPorAgenciaContextoConstruccion(solicitud)
        {
            VentasPeriodoServicio = _ventasPeriodoServicio
        };

        var procesado = false;
        foreach (var manejador in _manejadoresFlujoCliente.OrderBy(m => m.Orden))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await manejador.IntentarManejarAsync(contexto, cancellationToken).ConfigureAwait(false))
            {
                procesado = true;
                break;
            }
        }

        if (!procesado)
        {
            throw new InvalidOperationException(MensajeNingunFlujoClienteAplica);
        }

        await _precargaVentasPrimeraCuotaCub
            .PrecargarAsync(contexto, cancellationToken)
            .ConfigureAwait(false);

        if (!contexto.EsFlujoHunterIncentivosPorAgencia)
        {
            await AplicarFiltroVentasCubPorParametrosAgrupacionProductoSiAplicaAsync(
                    contexto,
                    solicitud,
                    cancellationToken)
                .ConfigureAwait(false);
        }

        var metricasVentasPeriodo = contexto.EsFlujoHunterIncentivosPorAgencia
            ? contexto.VentasPrimeraCuotaCubPorMesAgrupadas
            : contexto.MetricasVentasPeriodoContratoAffinityPorMes ?? contexto.VentasPrimeraCuotaCubPorMesAgrupadas;
        IncentivosPorAgenciaTablaVentasPeriodoCubSincronizacionHelper.SincronizarVentasPeriodoDesdeMetricasMensuales(
            contexto.Filas,
            metricasVentasPeriodo);

        await AplicarEjecutivosDesdePresupuestoIncentivosSiSolicitudLoIndicaAsync(
                contexto,
                solicitud,
                cancellationToken)
            .ConfigureAwait(false);

        await AplicarMetaCmpNumeroMetasSiSolicitudLoIndicaAsync(
                solicitud,
                contexto.Filas,
                cancellationToken)
            .ConfigureAwait(false);

        if (contexto.EsFlujoHunterIncentivosPorAgencia && !solicitud.UsarEjecutivosDesdePresupuestoIncentivos)
        {
            await AplicarMetaPresupuestoHunterSiAplicaAsync(
                    solicitud,
                    contexto.Filas,
                    cancellationToken)
                .ConfigureAwait(false);
        }

        if (!contexto.EsFlujoHunterIncentivosPorAgencia)
        {
            await AplicarMetaPuntosGerenteNivel1InternacionalSiAplicaAsync(
                    contexto,
                    solicitud,
                    cancellationToken)
                .ConfigureAwait(false);

            IncentivosPorAgenciaTablaVentasDigitalizadasSincronizacionHelper.SincronizarVentasDigitalizadasPeriodoDesdePrecarga(
                contexto.Filas,
                contexto.VentasPrimeraCuotaCubPorMesAgrupadas,
                contexto.IdsVentasPrecargaCubConNumeroCertificado);

            await SincronizarPuntosCobradosPeriodoInternacionalSiAplicaAsync(
                    contexto,
                    solicitud,
                    cancellationToken)
                .ConfigureAwait(false);
        }

        var ventasCubDto = VentasPrimeraCuotaCubPeriodoRespuestaMapeoHelper.MapearLista(contexto.VentasPrimeraCuotaCubPorMesAgrupadas);
        var distribucionZonaDto = VentasPrimeraCuotaCubPeriodoRespuestaMapeoHelper.MapearDistribucionPorZona(
            contexto.DistribucionPrimeraCuotaCubPorZona);

        var ventasRealizadasPorEjecutivo = await CompletarVentasRealizadasPorEjecutivoSiSolicitudAsync(
                contexto,
                solicitud,
                cancellationToken)
            .ConfigureAwait(false);

        return ConstruirSalidaConsulta(
            contexto.Filas,
            ventasCubDto,
            distribucionZonaDto,
            solicitud.Pagina,
            solicitud.TamanoPagina,
            ventasRealizadasPorEjecutivo);
    }

    private async Task<List<IncentivoVentaRealizadaEjecutivoDto>> CompletarVentasRealizadasPorEjecutivoSiSolicitudAsync(
        ConsultaIncentivosPorAgenciaContextoConstruccion contexto,
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        CancellationToken cancellationToken)
    {
        if (!solicitud.IncluirDesgloseVentasRealizadasPorEjecutivo)
        {
            return new List<IncentivoVentaRealizadaEjecutivoDto>();
        }

        if (contexto.EsFlujoHunterIncentivosPorAgencia)
        {
            return new List<IncentivoVentaRealizadaEjecutivoDto>();
        }

        var agrupadas = contexto.VentasPrimeraCuotaCubPorMesAgrupadas;
        if (agrupadas == null || agrupadas.Count == 0)
        {
            return new List<IncentivoVentaRealizadaEjecutivoDto>();
        }

        var (tieneCompania, idCompania, _) =
            await IncentivosPorAgenciaIdCompaniaConsultaResolutor.ResolverIdCompaniaParaConsultaVentasAsync(
                solicitud,
                _servicioUsuarios,
                cancellationToken).ConfigureAwait(false);

        if (!tieneCompania || !solicitud.FechaFin.HasValue)
        {
            return new List<IncentivoVentaRealizadaEjecutivoDto>();
        }

        var fechaVigencia = DateOnly.FromDateTime(solicitud.FechaFin.Value.Date);
        var parametros = await _parametrizacionIncentivoRepositorio
            .ObtenerParametrosPorCodigoIncentivoAsync(
                IncentivosPorAgenciaParametrizacionConstantes.CodigoIncentivo,
                idCompania,
                fechaVigencia,
                cancellationToken)
            .ConfigureAwait(false);

        var agregados = IncentivosPorAgenciaVentasRealizadasPuntosAgregacionHelper.AgregarRubrosPuntosPorVendedorYLugar(
            agrupadas,
            parametros,
            contexto.IdsVentasPrecargaCubConNumeroCertificado);

        if (agregados.Count == 0)
        {
            return agregados;
        }

        var idsVendedores = agregados.Select(x => x.IdUsuarioVendedor).Where(x => x != Guid.Empty).Distinct().ToList();
        var idsLugares = agregados.Select(x => x.IdLugar).Where(x => x != Guid.Empty).Distinct().ToList();

        var infoUsuarios = idsVendedores.Count == 0
            ? new Dictionary<Guid, (string? NombreCompleto, string? NumeroIdentificacion, string? Usuario)>()
            : await _servicioUsuarios
                .ObtenerInformacionUsuariosAsync(idsVendedores, idCompania, cancellationToken)
                .ConfigureAwait(false);

        var nombresLugares = idsLugares.Count == 0
            ? new Dictionary<Guid, string>()
            : await _servicioUsuarios
                .ObtenerNombresLugaresAsync(idsLugares, idCompania, cancellationToken)
                .ConfigureAwait(false);

        var zonasPorUsuario = new Dictionary<Guid, List<ZonificacionVentaEntidad>>();
        foreach (var idUsuario in idsVendedores)
        {
            var filasZona = await _zonificacionVentaRepositorio
                .ObtenerPorUsuarioAsync(idUsuario, idCompania, cancellationToken)
                .ConfigureAwait(false);
            zonasPorUsuario[idUsuario] = filasZona;
        }

        var idsPerfilParaNombre = new HashSet<Guid>();
        foreach (var fila in agregados)
        {
            if (!zonasPorUsuario.TryGetValue(fila.IdUsuarioVendedor, out var listaZ))
            {
                continue;
            }

            var z = listaZ
                .Where(x => x.Activo && x.IdLugar == fila.IdLugar)
                .OrderByDescending(x => x.FechaInicioCambio ?? x.FechaCreacion)
                .FirstOrDefault();
            if (z?.IdPerfil is { } idP && idP != Guid.Empty && string.IsNullOrWhiteSpace(z.CodigoPerfil))
            {
                idsPerfilParaNombre.Add(idP);
            }
        }

        var nombrePerfilCache = new Dictionary<Guid, string?>();
        foreach (var idPerfil in idsPerfilParaNombre)
        {
            var nombre = await _obtenerNombrePerfilPorId
                .ObtenerNombrePerfilAsync(idPerfil, cancellationToken)
                .ConfigureAwait(false);
            nombrePerfilCache[idPerfil] = nombre;
        }

        foreach (var fila in agregados)
        {
            if (nombresLugares.TryGetValue(fila.IdLugar, out var nombreLugar))
            {
                fila.NombreAgencia = nombreLugar;
            }

            if (infoUsuarios.TryGetValue(fila.IdUsuarioVendedor, out var u))
            {
                fila.NombreVendedor = u.NombreCompleto;
                fila.IdentificacionVendedor = u.NumeroIdentificacion;
                fila.IdVendedor = !string.IsNullOrWhiteSpace(u.NumeroIdentificacion)
                    ? u.NumeroIdentificacion!
                    : fila.IdUsuarioVendedor.ToString();
            }

            if (!zonasPorUsuario.TryGetValue(fila.IdUsuarioVendedor, out var listaZon))
            {
                continue;
            }

            var zonaSel = listaZon
                .Where(x => x.Activo && x.IdLugar == fila.IdLugar)
                .OrderByDescending(x => x.FechaInicioCambio ?? x.FechaCreacion)
                .FirstOrDefault();
            if (zonaSel == null)
            {
                continue;
            }

            fila.ZonificacionVigenciaDesde = zonaSel.FechaInicioCambio ?? zonaSel.FechaCreacion;
            fila.ZonificacionVigenciaHasta = zonaSel.FechaFinCambio;
            if (!string.IsNullOrWhiteSpace(zonaSel.CodigoPerfil))
            {
                fila.Perfil = zonaSel.CodigoPerfil.Trim();
            }
            else if (zonaSel.IdPerfil is { } idPf
                     && idPf != Guid.Empty
                     && nombrePerfilCache.TryGetValue(idPf, out var nombrePerfil))
            {
                fila.Perfil = nombrePerfil;
            }
        }

        return agregados;
    }

    private async Task AplicarMetaPuntosGerenteNivel1InternacionalSiAplicaAsync(
        ConsultaIncentivosPorAgenciaContextoConstruccion contexto,
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        CancellationToken cancellationToken)
    {
        var (tieneCompania, idCompania, _) =
            await IncentivosPorAgenciaIdCompaniaConsultaResolutor.ResolverIdCompaniaParaConsultaVentasAsync(
                solicitud,
                _servicioUsuarios,
                cancellationToken).ConfigureAwait(false);

        if (!tieneCompania || !solicitud.FechaInicio.HasValue || !solicitud.FechaFin.HasValue)
        {
            return;
        }

        var inicio = DateOnly.FromDateTime(solicitud.FechaInicio.Value.Date);
        var fin = DateOnly.FromDateTime(solicitud.FechaFin.Value.Date);
        var parametrosMetaEjecutivo = await _parametrizacionIncentivoRepositorio
            .ObtenerParametrosPresupuestoMetaPorEjecutivoPorCompaniaYRangoAsync(idCompania, inicio, fin, cancellationToken)
            .ConfigureAwait(false) ?? [];

        var fechaVigenciaCodigo = DateOnly.FromDateTime(solicitud.FechaFin.Value.Date);
        var parametrosCodigo = await _parametrizacionIncentivoRepositorio
            .ObtenerParametrosPorCodigoIncentivoAsync(
                IncentivosPorAgenciaParametrizacionConstantes.CodigoIncentivo,
                idCompania,
                fechaVigenciaCodigo,
                cancellationToken)
            .ConfigureAwait(false);

        IncentivosPorAgenciaTablaMetaPuntosGerenteInternacionalHelper.AplicarMetaPuntosGerenteNivel1PorMesRecalcularCumplimientoYTotales(
            contexto.Filas,
            parametrosMetaEjecutivo,
            parametrosCodigo);
    }

    /// <summary>
    /// Si existen parámetros <c>AGRUPACION</c> con ids de grupo o plan, reduce el merge CUB mensual y alinea métricas de ventas del periodo y distribución por zona.
    /// </summary>
    private async Task AplicarFiltroVentasCubPorParametrosAgrupacionProductoSiAplicaAsync(
        ConsultaIncentivosPorAgenciaContextoConstruccion contexto,
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        CancellationToken cancellationToken)
    {
        var (tieneCompania, idCompania, _) =
            await IncentivosPorAgenciaIdCompaniaConsultaResolutor.ResolverIdCompaniaParaConsultaVentasAsync(
                solicitud,
                _servicioUsuarios,
                cancellationToken).ConfigureAwait(false);

        if (!tieneCompania
            || !solicitud.FechaFin.HasValue
            || contexto.VentasPrimeraCuotaCubPorMesAgrupadas == null
            || contexto.VentasPrimeraCuotaCubPorMesAgrupadas.Count == 0)
        {
            return;
        }

        var fechaVigencia = DateOnly.FromDateTime(solicitud.FechaFin.Value.Date);
        var parametros = await _parametrizacionIncentivoRepositorio
            .ObtenerParametrosPorCodigoIncentivoAsync(
                IncentivosPorAgenciaParametrizacionConstantes.CodigoIncentivo,
                idCompania,
                fechaVigencia,
                cancellationToken)
            .ConfigureAwait(false);

        if (!IncentivosPorAgenciaAgrupacionProductoVentasFiltroHelper.IntentarObtenerCriteriosAgrupacion(
                parametros,
                out var idsGrupoProducto,
                out var idsPlan))
        {
            return;
        }

        var filtradas = IncentivosPorAgenciaAgrupacionProductoVentasFiltroHelper.FiltrarAgrupadasPorMesPorCriteriosProducto(
            contexto.VentasPrimeraCuotaCubPorMesAgrupadas,
            idsGrupoProducto,
            idsPlan);

        contexto.VentasPrimeraCuotaCubPorMesAgrupadas = filtradas;
        contexto.MetricasVentasPeriodoContratoAffinityPorMes =
            IncentivosPorAgenciaAgrupacionProductoVentasFiltroHelper.ConstruirMetricasVentasPeriodoDesdeAgrupadasCub(filtradas);

        await ActualizarDistribucionCubPorZonaTrasFiltroProductoAsync(
                contexto,
                idCompania,
                filtradas,
                cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task ActualizarDistribucionCubPorZonaTrasFiltroProductoAsync(
        ConsultaIncentivosPorAgenciaContextoConstruccion contexto,
        Guid idCompania,
        IReadOnlyList<VentasPrimeraCuotaCubPorMesLectura> agrupadasFiltradas,
        CancellationToken cancellationToken)
    {
        var planas = agrupadasFiltradas.SelectMany(m => m.Filas).ToList();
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

        contexto.DistribucionPrimeraCuotaCubPorZona = VentasPrimeraCuotaCubPorZonaPeriodoHelper.CalcularDistribucionConteoPorZona(
            planas,
            lugarIdZona,
            zonasConRuta);
    }

    private async Task SincronizarPuntosCobradosPeriodoInternacionalSiAplicaAsync(
        ConsultaIncentivosPorAgenciaContextoConstruccion contexto,
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        CancellationToken cancellationToken)
    {
        var (tieneCompania, idCompania, _) =
            await IncentivosPorAgenciaIdCompaniaConsultaResolutor.ResolverIdCompaniaParaConsultaVentasAsync(
                solicitud,
                _servicioUsuarios,
                cancellationToken).ConfigureAwait(false);

        if (!tieneCompania
            || contexto.VentasPrimeraCuotaCubPorMesAgrupadas == null
            || contexto.VentasPrimeraCuotaCubPorMesAgrupadas.Count == 0)
        {
            return;
        }

        var fechaVigencia = DateOnly.FromDateTime(solicitud.FechaFin!.Value.Date);
        var parametros = await _parametrizacionIncentivoRepositorio
            .ObtenerParametrosPorCodigoIncentivoAsync(
                IncentivosPorAgenciaParametrizacionConstantes.CodigoIncentivo,
                idCompania,
                fechaVigencia,
                cancellationToken)
            .ConfigureAwait(false);

        IncentivosPorAgenciaTablaPuntosCobradosPeriodoSincronizacionHelper.SincronizarPuntosCobradosPeriodoDesdeVentasCubPorMes(
            contexto.Filas,
            contexto.VentasPrimeraCuotaCubPorMesAgrupadas,
            parametros,
            contexto.IdsVentasPrecargaCubConNumeroCertificado);
    }

    private async Task AplicarEjecutivosDesdePresupuestoIncentivosSiSolicitudLoIndicaAsync(
        ConsultaIncentivosPorAgenciaContextoConstruccion contexto,
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        CancellationToken cancellationToken)
    {
        if (!solicitud.UsarEjecutivosDesdePresupuestoIncentivos)
        {
            return;
        }

        var idsLugar = contexto.IdsLugarAlcanceConsultaPresupuesto;
        if (idsLugar == null)
        {
            return;
        }

        var (tieneCompania, idCompania, _) =
            await IncentivosPorAgenciaIdCompaniaConsultaResolutor.ResolverIdCompaniaParaConsultaVentasAsync(
                solicitud,
                _servicioUsuarios,
                cancellationToken).ConfigureAwait(false);

        if (!tieneCompania || !solicitud.FechaInicio.HasValue || !solicitud.FechaFin.HasValue)
        {
            return;
        }

        IReadOnlyDictionary<(int Anio, int Mes), int> sumasPorMes;
        if (idsLugar.Count == 0)
        {
            sumasPorMes = new Dictionary<(int Anio, int Mes), int>();
        }
        else
        {
            sumasPorMes = await _presupuestoRepositorio
                .SumarNumeroVendedoresActivosPorMesCalendarioAsync(
                    idCompania,
                    idsLugar,
                    solicitud.FechaInicio.Value.Date,
                    solicitud.FechaFin.Value.Date,
                    cancellationToken)
                .ConfigureAwait(false);
        }

        IncentivosPorAgenciaTablaNumeroEjecutivosPresupuestoSincronizacionHelper.SincronizarNumeroEjecutivosDesdePresupuestoPorMes(
            contexto.Filas,
            sumasPorMes);
    }

    private async Task AplicarMetaCmpNumeroMetasSiSolicitudLoIndicaAsync(
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        List<FilaTablaIncentivosPorAgenciaDto> filas,
        CancellationToken cancellationToken)
    {
        if (!solicitud.UsarEjecutivosDesdePresupuestoIncentivos)
        {
            return;
        }

        var (tieneCompania, idCompania, _) =
            await IncentivosPorAgenciaIdCompaniaConsultaResolutor.ResolverIdCompaniaParaConsultaVentasAsync(
                solicitud,
                _servicioUsuarios,
                cancellationToken).ConfigureAwait(false);

        if (!tieneCompania)
        {
            return;
        }

        var parametros = await _parametrizacionIncentivoRepositorio
            .ObtenerParametrosMetaCmpNumeroMetasVigenciaAbiertaPorCompaniaAsync(idCompania, cancellationToken)
            .ConfigureAwait(false);

        if (parametros.Count == 0)
        {
            return;
        }

        var idsPerfil = parametros
            .Select(p => p.IdPerfil)
            .Where(id => id.HasValue && id.Value != Guid.Empty)
            .Select(id => id!.Value);

        var idPerfilAsesor = await IncentivosPorAgenciaTablaMetaCmpNumeroMetasHelper
            .ResolverIdPerfilAsesorPorNombreAsync(idsPerfil, _obtenerNombrePerfilPorId, cancellationToken)
            .ConfigureAwait(false);

        var parametrosAsesor = IncentivosPorAgenciaTablaMetaCmpNumeroMetasHelper.FiltrarParametrosPerfilAsesor(
            parametros,
            idPerfilAsesor);

        IncentivosPorAgenciaTablaMetaCmpNumeroMetasHelper.AplicarMetaCmpNumeroMetasPorMesRecalcularCumplimientoYTotales(
            filas,
            parametrosAsesor);
    }

    private async Task AplicarMetaPresupuestoHunterSiAplicaAsync(
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        List<FilaTablaIncentivosPorAgenciaDto> filas,
        CancellationToken cancellationToken)
    {
        var (tieneCompania, idCompania, _) =
            await IncentivosPorAgenciaIdCompaniaConsultaResolutor.ResolverIdCompaniaParaConsultaVentasAsync(
                solicitud,
                _servicioUsuarios,
                cancellationToken).ConfigureAwait(false);

        if (!tieneCompania || !solicitud.FechaInicio.HasValue || !solicitud.FechaFin.HasValue)
        {
            return;
        }

        var inicio = DateOnly.FromDateTime(solicitud.FechaInicio.Value.Date);
        var fin = DateOnly.FromDateTime(solicitud.FechaFin.Value.Date);
        var parametros = await _parametrizacionIncentivoRepositorio
            .ObtenerParametrosPresupuestoMetaPorEjecutivoPorCompaniaYRangoAsync(idCompania, inicio, fin, cancellationToken)
            .ConfigureAwait(false);

        IncentivosPorAgenciaTablaMetaPresupuestoHunterHelper.AplicarMetaPresupuestoPorMesRecalcularCumplimientoYTotales(
            filas,
            parametros);
    }

    private static ConsultarIncentivosPorAgenciaConsultaSalidaDto ConstruirSalidaConsulta(
        List<FilaTablaIncentivosPorAgenciaDto> filasCompletas,
        List<VentasPrimeraCuotaCubMesRespuestaDto> ventasPrimeraCuotaCubPorPeriodo,
        List<VentasPrimeraCuotaCubDistribucionPorZonaRespuestaDto> distribucionPrimeraCuotaCubPorZona,
        int? pagina,
        int? tamanoPagina,
        List<IncentivoVentaRealizadaEjecutivoDto> ventasRealizadasPorEjecutivo)
    {
        if (!pagina.HasValue || !tamanoPagina.HasValue)
        {
            return new ConsultarIncentivosPorAgenciaConsultaSalidaDto
            {
                Filas = new List<FilaTablaIncentivosPorAgenciaDto>(filasCompletas),
                VentasPrimeraCuotaCubPorPeriodo = ventasPrimeraCuotaCubPorPeriodo,
                DistribucionPrimeraCuotaCubPorZona = distribucionPrimeraCuotaCubPorZona,
                Paginado = null,
                VentasRealizadasPorEjecutivo = ventasRealizadasPorEjecutivo
            };
        }

        var total = filasCompletas.Count;
        var tamano = tamanoPagina.Value > 0 ? tamanoPagina.Value : 1;
        var indiceBaseCero = pagina.Value - 1;
        if (indiceBaseCero < 0)
        {
            indiceBaseCero = 0;
        }

        var slice = filasCompletas
            .Skip(indiceBaseCero * tamano)
            .Take(tamano)
            .ToList();

        var totalPaginas = total <= 0 ? 0 : (int)Math.Ceiling(total / (double)tamano);

        return new ConsultarIncentivosPorAgenciaConsultaSalidaDto
        {
            Filas = slice,
            VentasPrimeraCuotaCubPorPeriodo = ventasPrimeraCuotaCubPorPeriodo,
            DistribucionPrimeraCuotaCubPorZona = distribucionPrimeraCuotaCubPorZona,
            Paginado = new InformacionPaginacion(total, pagina.Value, tamano, totalPaginas),
            VentasRealizadasPorEjecutivo = ventasRealizadasPorEjecutivo
        };
    }

    private static void ValidarFiltrosObligatorios(ConsultarIncentivosPorAgenciaSolicitudDto solicitud)
    {
        if (!TieneIdentificadorSponsorValido(solicitud))
        {
            throw new InvalidOperationException(MensajeSponsorRequerido);
        }

        if (string.IsNullOrWhiteSpace(solicitud.Periodo) && string.IsNullOrWhiteSpace(solicitud.TipoPeriodo))
        {
            throw new InvalidOperationException(MensajePeriodoRequerido);
        }

        if (!solicitud.FechaInicio.HasValue || !solicitud.FechaFin.HasValue)
        {
            throw new InvalidOperationException(MensajeFechasRequeridas);
        }

        if (solicitud.FechaInicio.Value.Date > solicitud.FechaFin.Value.Date)
        {
            throw new InvalidOperationException(MensajeFechaInicioMayorQueFin);
        }
    }

    private static bool TieneIdentificadorSponsorValido(ConsultarIncentivosPorAgenciaSolicitudDto solicitud)
    {
        if (EsGuidNoVacio(solicitud.IdCompania) || EsGuidNoVacio(solicitud.CompaniaId))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(solicitud.IdAffinity) && int.TryParse(solicitud.IdAffinity.Trim(), out var a) && a > 0)
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(solicitud.IdTenant))
        {
            return false;
        }

        var idTenantTrim = solicitud.IdTenant.Trim();
        if (Guid.TryParse(idTenantTrim, out var g) && g != Guid.Empty)
        {
            return true;
        }

        return int.TryParse(idTenantTrim, out var affinity) && affinity > 0;
    }

    private static bool EsGuidNoVacio(string? valor)
    {
        return !string.IsNullOrWhiteSpace(valor)
            && Guid.TryParse(valor.Trim(), out var g)
            && g != Guid.Empty;
    }

    /// <summary>
    /// En vista mensual, la UI suele mostrar un solo mes pero a veces envía <c>fechaInicio</c> en el mes anterior
    /// (p. ej. desfase UTC o rango mal armado), generando dos filas. Se fija el rango al mes calendario de <see cref="ConsultarIncentivosPorAgenciaSolicitudDto.FechaFin"/>.
    /// </summary>
    private static void AjustarRangoFechasSiPeriodoMensual(ConsultarIncentivosPorAgenciaSolicitudDto solicitud)
    {
        if (!EsPeriodoMensualPantalla(solicitud)
            || !solicitud.FechaInicio.HasValue
            || !solicitud.FechaFin.HasValue)
        {
            return;
        }

        var referencia = solicitud.FechaFin.Value;
        var anio = referencia.Year;
        var mes = referencia.Month;
        var kind = referencia.Kind;
        var primerDia = new DateTime(anio, mes, 1, 0, 0, 0, kind);
        var diasMes = DateTime.DaysInMonth(anio, mes);
        var ultimoDia = new DateTime(anio, mes, diasMes, 0, 0, 0, kind);
        solicitud.FechaInicio = primerDia;
        solicitud.FechaFin = ultimoDia;
    }

    private static bool EsPeriodoMensualPantalla(ConsultarIncentivosPorAgenciaSolicitudDto solicitud)
    {
        return TextoEsPeriodoMensual(solicitud.TipoPeriodo) || TextoEsPeriodoMensual(solicitud.Periodo);
    }

    private static bool TextoEsPeriodoMensual(string? texto)
    {
        return !string.IsNullOrWhiteSpace(texto)
               && texto.Trim().Equals("mensual", StringComparison.OrdinalIgnoreCase);
    }
}
