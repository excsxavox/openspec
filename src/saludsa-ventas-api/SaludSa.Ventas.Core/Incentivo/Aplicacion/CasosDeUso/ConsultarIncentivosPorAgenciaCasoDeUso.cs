using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Extensions.Logging;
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
using ZonificacionVentaEntidad = SaludSa.Ventas.Core.ZonificacionVenta.Entidades.ZonificacionVenta;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que consulta incentivos por agencia: cadena de tabla (filas mensuales y totales) y precarga CUB, métricas Affinity y enriquecimientos de parametrización.
/// </summary>
public class ConsultarIncentivosPorAgenciaCasoDeUso : IConsultarIncentivosPorAgenciaCasoDeUso
{
    private const string MensajeSinManejadoresTabla =
        "No hay manejadores de tabla registrados para construir incentivos por agencia.";

    private const string MensajeSponsorRequerido =
        "Debe indicar el sponsor: idCompania o companiaId (GUID de Ventas), y/o idTenant (GUID de compañía negocio; opcionalmente IdAffinity numérico como texto en idTenant). Otras APIs pueden enviar además idAffinity numérico en su propio campo.";
    private const string MensajePeriodoRequerido = "El periodo es requerido.";
    private const string MensajeFechasRequeridas = "Las fechas de inicio y fin del rango son requeridas.";
    private const string MensajeFechaInicioMayorQueFin = "La fecha de inicio no puede ser posterior a la fecha de fin.";

    private const string PrefijoLogMetaAgenciaPuntos = "[incentivos-meta-agencia-puntos] ";

    private readonly IEnumerable<IIncentivosPorAgenciaTablaManejador> _manejadoresTabla;
    private readonly IVentasPeriodoServicio _ventasPeriodoServicio;
    private readonly IIncentivosPorAgenciaVentasPrimeraCuotaCubPrecargaServicio _precargaVentasPrimeraCuotaCub;
    private readonly IParametrizacionIncentivoRepositorio _parametrizacionIncentivoRepositorio;
    private readonly IServicioUsuarios _servicioUsuarios;
    private readonly IPresupuestoRepositorio _presupuestoRepositorio;
    private readonly IIncentivosPorAgenciaZonificacionNombrePerfilPuerto _zonificacionNombrePerfilPuerto;
    private readonly ILogger<ConsultarIncentivosPorAgenciaCasoDeUso> _loggerCalculoConsola;

    /// <summary>
    /// Inicializa el caso de uso con los manejadores de tabla, el servicio de ventas por periodo (contexto para CUB)
    /// y la precarga de ventas + CUB.
    /// </summary>
    /// <param name="manejadoresTabla">Eslabones de construcción de tabla registrados en infraestructura.</param>
    /// <param name="ventasPeriodoServicio">Consulta ventas + primera cuota CUB agrupadas por mes.</param>
    /// <param name="precargaVentasPrimeraCuotaCub">Resolución de compañía, lugares y relleno del contexto CUB.</param>
    /// <param name="parametrizacionIncentivoRepositorio">Lectura de <c>IncentivoParametros</c> para metas y reglas de la tabla.</param>
    /// <param name="servicioUsuarios">Resolución de <c>IdCompania</c> alineada con la precarga.</param>
    /// <param name="presupuestoRepositorio">Lectura de <c>Incentivos.Presupuesto</c> para número de ejecutivos cuando la solicitud lo indica.</param>
    /// <param name="zonificacionNombrePerfilPuerto">Zonificación vendedor–lugar y nombre de perfil (gRPC) para «ventas realizadas» y <c>CMP_NUMERO_METAS</c>.</param>
    /// <param name="loggerCalculoConsola">Registro hacia consola (ILogger) para diagnosticar sumas de ventas/puntos en el pipeline.</param>
    public ConsultarIncentivosPorAgenciaCasoDeUso(
        IEnumerable<IIncentivosPorAgenciaTablaManejador> manejadoresTabla,
        IVentasPeriodoServicio ventasPeriodoServicio,
        IIncentivosPorAgenciaVentasPrimeraCuotaCubPrecargaServicio precargaVentasPrimeraCuotaCub,
        IParametrizacionIncentivoRepositorio parametrizacionIncentivoRepositorio,
        IServicioUsuarios servicioUsuarios,
        IPresupuestoRepositorio presupuestoRepositorio,
        IIncentivosPorAgenciaZonificacionNombrePerfilPuerto zonificacionNombrePerfilPuerto,
        ILogger<ConsultarIncentivosPorAgenciaCasoDeUso> loggerCalculoConsola)
    {
        _manejadoresTabla = manejadoresTabla ?? throw new ArgumentNullException(nameof(manejadoresTabla));
        _ventasPeriodoServicio = ventasPeriodoServicio ?? throw new ArgumentNullException(nameof(ventasPeriodoServicio));
        _precargaVentasPrimeraCuotaCub = precargaVentasPrimeraCuotaCub
            ?? throw new ArgumentNullException(nameof(precargaVentasPrimeraCuotaCub));
        _parametrizacionIncentivoRepositorio = parametrizacionIncentivoRepositorio
            ?? throw new ArgumentNullException(nameof(parametrizacionIncentivoRepositorio));
        _servicioUsuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
        _presupuestoRepositorio = presupuestoRepositorio ?? throw new ArgumentNullException(nameof(presupuestoRepositorio));
        _zonificacionNombrePerfilPuerto = zonificacionNombrePerfilPuerto
            ?? throw new ArgumentNullException(nameof(zonificacionNombrePerfilPuerto));
        _loggerCalculoConsola = loggerCalculoConsola ?? throw new ArgumentNullException(nameof(loggerCalculoConsola));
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

        var manejadoresOrdenados = _manejadoresTabla.OrderBy(m => m.Orden).ToList();
        if (manejadoresOrdenados.Count == 0)
        {
            throw new InvalidOperationException(MensajeSinManejadoresTabla);
        }

        foreach (var manejador in manejadoresOrdenados)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await manejador.ManejarAsync(contexto, cancellationToken).ConfigureAwait(false);
        }

        await _precargaVentasPrimeraCuotaCub
            .PrecargarAsync(contexto, cancellationToken)
            .ConfigureAwait(false);

        RegistrarEnConsolaContextoTrasPrecarga(contexto, solicitud);

        if (!solicitud.ExcluirCubEnPrecargaIncentivosPorAgencia)
        {
            await AplicarFiltroVentasCubPorParametrosAgrupacionProductoSiAplicaAsync(
                    contexto,
                    solicitud,
                    cancellationToken)
                .ConfigureAwait(false);
        }

        var metricasVentasPeriodo = contexto.MetricasVentasPeriodoContratoAffinityPorMes
            ?? contexto.VentasPrimeraCuotaCubPorMesAgrupadas;
        var origenMetricasVentas = contexto.MetricasVentasPeriodoContratoAffinityPorMes != null
            ? "MetricasContratoAffinity"
            : "CubAgrupadas";
        _loggerCalculoConsola.LogInformation(
            "[incentivos-calculo] Fuente filas ventas periodo (Affinity por mes): {Origen} MesesEnFuente={Meses}",
            origenMetricasVentas,
            metricasVentasPeriodo?.Count ?? 0);
        IncentivosPorAgenciaTablaVentasPeriodoCubSincronizacionHelper.SincronizarVentasPeriodoDesdeMetricasMensuales(
            contexto.Filas,
            metricasVentasPeriodo);
        RegistrarEnConsolaResumenFilasMensuales(contexto.Filas, "Tras sincronizar VentasPeriodo desde metricas mensuales");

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

        await AplicarMetaPuntosGerenteNivel1InternacionalSiAplicaAsync(
                contexto,
                solicitud,
                cancellationToken)
            .ConfigureAwait(false);

        IncentivosPorAgenciaTablaVentasDigitalizadasSincronizacionHelper.SincronizarVentasDigitalizadasPeriodoDesdePrecarga(
            contexto.Filas,
            contexto.VentasPrimeraCuotaCubPorMesAgrupadas,
            contexto.IdsVentasPrecargaCubConNumeroCertificado);
        RegistrarEnConsolaResumenFilasMensuales(contexto.Filas, "Tras sincronizar ventas digitalizadas desde precarga");

        if (!solicitud.ExcluirCubEnPrecargaIncentivosPorAgencia)
        {
            await SincronizarPuntosCobradosPeriodoInternacionalSiAplicaAsync(
                    contexto,
                    solicitud,
                    cancellationToken)
                .ConfigureAwait(false);
        }
        else
        {
            AlinearCumplimientoConVentasPeriodoCuandoPrecargaSinCub(contexto.Filas);
            _loggerCalculoConsola.LogInformation(
                "[incentivos-calculo] Precarga sin CUB (ExcluirCubEnPrecarga=true): puntos internacional no aplican; cumplimiento alineado a ventas periodo.");
        }

        RegistrarEnConsolaResumenFilasMensuales(contexto.Filas, "Antes de construir DTO salida (filas finales para API)");
        RegistrarEnConsolaFilaTotalesSiExiste(contexto.Filas);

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

        var agrupadas = contexto.VentasPrimeraCuotaCubPorMesAgrupadas;
        if (agrupadas == null || agrupadas.Count == 0)
        {
            return new List<IncentivoVentaRealizadaEjecutivoDto>();
        }

        var (idCompania, agregados) = await ObtenerIdCompaniaYAgregadosVentasRealizadasAsync(
                agrupadas,
                solicitud,
                contexto,
                cancellationToken)
            .ConfigureAwait(false);

        if (agregados.Count == 0 || idCompania == Guid.Empty)
        {
            return agregados;
        }

        await EnriquecerAgregadosVentasRealizadasAsync(agregados, idCompania, cancellationToken).ConfigureAwait(false);
        return FiltrarAgregadosVentasRealizadasPorUsuarioConsultaSiCorresponde(solicitud, agregados);
    }

    /// <summary>
    /// Cuando la solicitud trae <see cref="ConsultarIncentivosPorAgenciaSolicitudDto.IdUsuarioVendedorConsulta"/>, deja solo filas de ese vendedor.
    /// </summary>
    private static List<IncentivoVentaRealizadaEjecutivoDto> FiltrarAgregadosVentasRealizadasPorUsuarioConsultaSiCorresponde(
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        List<IncentivoVentaRealizadaEjecutivoDto> agregados)
    {
        if (solicitud.IdUsuarioVendedorConsulta is not { } idFiltro || idFiltro == Guid.Empty)
        {
            return agregados;
        }

        return agregados.Where(x => x.IdUsuarioVendedor == idFiltro).ToList();
    }

    /// <summary>
    /// Resuelve compañía y construye la lista agregada de rubros por vendedor–lugar; devuelve <see cref="Guid.Empty"/> si no aplica.
    /// </summary>
    private async Task<(Guid IdCompania, List<IncentivoVentaRealizadaEjecutivoDto> Agregados)>
        ObtenerIdCompaniaYAgregadosVentasRealizadasAsync(
            List<VentasPrimeraCuotaCubPorMesLectura> agrupadas,
            ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
            ConsultaIncentivosPorAgenciaContextoConstruccion contexto,
            CancellationToken cancellationToken)
    {
        var (tieneCompania, idCompania, _) =
            await IncentivosPorAgenciaIdCompaniaConsultaResolutor.ResolverIdCompaniaParaConsultaVentasAsync(
                solicitud,
                _servicioUsuarios,
                cancellationToken).ConfigureAwait(false);

        if (!tieneCompania || !solicitud.FechaFin.HasValue)
        {
            return (Guid.Empty, new List<IncentivoVentaRealizadaEjecutivoDto>());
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

        return (idCompania, agregados);
    }

    /// <summary>
    /// Completa nombres de agencia, datos de usuario, zonificación y perfil en cada fila de ventas realizadas.
    /// </summary>
    private async Task EnriquecerAgregadosVentasRealizadasAsync(
        List<IncentivoVentaRealizadaEjecutivoDto> agregados,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        var idsVendedores = agregados.Select(x => x.IdUsuarioVendedor).Where(x => x != Guid.Empty).Distinct().ToList();
        var idsLugares = agregados.Select(x => x.IdLugar).Where(x => x != Guid.Empty).Distinct().ToList();

        var infoUsuarios = await ObtenerDiccionarioInformacionUsuariosAsync(idsVendedores, idCompania, cancellationToken)
            .ConfigureAwait(false);
        var nombresLugares = await ObtenerDiccionarioNombresLugaresAsync(idsLugares, idCompania, cancellationToken)
            .ConfigureAwait(false);
        var zonasPorUsuario = await CargarZonificacionesPorVendedoresAsync(idsVendedores, idCompania, cancellationToken)
            .ConfigureAwait(false);
        var nombrePerfilCache = await ConstruirCacheNombresPerfilParaAgregadosAsync(
                agregados,
                zonasPorUsuario,
                cancellationToken)
            .ConfigureAwait(false);

        AplicarEnriquecimientoAVentasRealizadas(
            agregados,
            infoUsuarios,
            nombresLugares,
            zonasPorUsuario,
            nombrePerfilCache);
    }

    /// <summary>
    /// Obtiene información de usuarios o un diccionario vacío si no hay ids.
    /// </summary>
    private async Task<Dictionary<Guid, (string? NombreCompleto, string? NumeroIdentificacion, string? Usuario)>>
        ObtenerDiccionarioInformacionUsuariosAsync(
            List<Guid> idsVendedores,
            Guid idCompania,
            CancellationToken cancellationToken)
    {
        if (idsVendedores.Count == 0)
        {
            return new Dictionary<Guid, (string? NombreCompleto, string? NumeroIdentificacion, string? Usuario)>();
        }

        return await _servicioUsuarios
            .ObtenerInformacionUsuariosAsync(idsVendedores, idCompania, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Obtiene nombres de lugares o un diccionario vacío si no hay ids.
    /// </summary>
    private async Task<Dictionary<Guid, string>> ObtenerDiccionarioNombresLugaresAsync(
        List<Guid> idsLugares,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        if (idsLugares.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        return await _servicioUsuarios
            .ObtenerNombresLugaresAsync(idsLugares, idCompania, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Carga zonificación por cada vendedor distinto.
    /// </summary>
    private async Task<Dictionary<Guid, List<ZonificacionVentaEntidad>>> CargarZonificacionesPorVendedoresAsync(
        List<Guid> idsVendedores,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        var zonasPorUsuario = new Dictionary<Guid, List<ZonificacionVentaEntidad>>();
        foreach (var idUsuario in idsVendedores)
        {
            var filasZona = await _zonificacionNombrePerfilPuerto
                .ObtenerZonificacionesPorUsuarioAsync(idUsuario, idCompania, cancellationToken)
                .ConfigureAwait(false);
            zonasPorUsuario[idUsuario] = filasZona;
        }

        return zonasPorUsuario;
    }

    /// <summary>
    /// Resuelve y cachea nombres de perfil Nexsa cuando la zonificación trae <c>IdPerfil</c> sin <c>CodigoPerfil</c>.
    /// </summary>
    private async Task<Dictionary<Guid, string?>> ConstruirCacheNombresPerfilParaAgregadosAsync(
        List<IncentivoVentaRealizadaEjecutivoDto> agregados,
        Dictionary<Guid, List<ZonificacionVentaEntidad>> zonasPorUsuario,
        CancellationToken cancellationToken)
    {
        var idsPerfil = RecolectarIdsPerfilSinCodigoDesdeAgregadosYzonas(agregados, zonasPorUsuario);
        return await ConstruirCacheNombresPerfilAsync(idsPerfil, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Obtiene el texto de nombre de perfil para cada id distinto.
    /// </summary>
    private async Task<Dictionary<Guid, string?>> ConstruirCacheNombresPerfilAsync(
        HashSet<Guid> idsPerfilParaNombre,
        CancellationToken cancellationToken)
    {
        var nombrePerfilCache = new Dictionary<Guid, string?>();
        foreach (var idPerfil in idsPerfilParaNombre)
        {
            var nombre = await _zonificacionNombrePerfilPuerto
                .ObtenerNombrePerfilAsync(idPerfil, cancellationToken)
                .ConfigureAwait(false);
            nombrePerfilCache[idPerfil] = nombre;
        }

        return nombrePerfilCache;
    }

    /// <summary>
    /// Elige la fila de zonificación activa más reciente para el lugar indicado.
    /// </summary>
    private static ZonificacionVentaEntidad? SeleccionarZonificacionActivaPorLugar(
        IEnumerable<ZonificacionVentaEntidad> zonas,
        Guid idLugar)
    {
        return zonas
            .Where(x => x.Activo && x.IdLugar == idLugar)
            .OrderByDescending(x => x.FechaInicioCambio ?? x.FechaCreacion)
            .FirstOrDefault();
    }

    /// <summary>
    /// Recolecta ids de perfil que requieren resolución de nombre (sin código en zonificación).
    /// </summary>
    private static HashSet<Guid> RecolectarIdsPerfilSinCodigoDesdeAgregadosYzonas(
        List<IncentivoVentaRealizadaEjecutivoDto> agregados,
        Dictionary<Guid, List<ZonificacionVentaEntidad>> zonasPorUsuario)
    {
        var idsPerfilParaNombre = new HashSet<Guid>();
        foreach (var fila in agregados)
        {
            if (!zonasPorUsuario.TryGetValue(fila.IdUsuarioVendedor, out var listaZ))
            {
                continue;
            }

            var z = SeleccionarZonificacionActivaPorLugar(listaZ, fila.IdLugar);
            if (z?.IdPerfil is { } idP && idP != Guid.Empty && string.IsNullOrWhiteSpace(z.CodigoPerfil))
            {
                idsPerfilParaNombre.Add(idP);
            }
        }

        return idsPerfilParaNombre;
    }

    /// <summary>
    /// Asigna agencia, usuario y datos de zonificación/perfil a cada fila agregada.
    /// </summary>
    private static void AplicarEnriquecimientoAVentasRealizadas(
        List<IncentivoVentaRealizadaEjecutivoDto> agregados,
        Dictionary<Guid, (string? NombreCompleto, string? NumeroIdentificacion, string? Usuario)> infoUsuarios,
        Dictionary<Guid, string> nombresLugares,
        Dictionary<Guid, List<ZonificacionVentaEntidad>> zonasPorUsuario,
        Dictionary<Guid, string?> nombrePerfilCache)
    {
        foreach (var fila in agregados)
        {
            AplicarNombreLugarYDatosUsuarioAVentaRealizada(fila, nombresLugares, infoUsuarios);
            AplicarZonificacionYPerfilAVentaRealizada(fila, zonasPorUsuario, nombrePerfilCache);
        }
    }

    /// <summary>
    /// Rellena nombre de agencia e identificación visible del vendedor.
    /// </summary>
    private static void AplicarNombreLugarYDatosUsuarioAVentaRealizada(
        IncentivoVentaRealizadaEjecutivoDto fila,
        Dictionary<Guid, string> nombresLugares,
        Dictionary<Guid, (string? NombreCompleto, string? NumeroIdentificacion, string? Usuario)> infoUsuarios)
    {
        if (nombresLugares.TryGetValue(fila.IdLugar, out var nombreLugar))
        {
            fila.NombreAgencia = nombreLugar;
        }

        if (!infoUsuarios.TryGetValue(fila.IdUsuarioVendedor, out var u))
        {
            return;
        }

        fila.NombreVendedor = u.NombreCompleto;
        fila.IdentificacionVendedor = u.NumeroIdentificacion;
        fila.IdVendedor = !string.IsNullOrWhiteSpace(u.NumeroIdentificacion)
            ? u.NumeroIdentificacion!
            : fila.IdUsuarioVendedor.ToString();
    }

    /// <summary>
    /// Rellena vigencia de zonificación y perfil a partir de la fila de zona seleccionada.
    /// </summary>
    private static void AplicarZonificacionYPerfilAVentaRealizada(
        IncentivoVentaRealizadaEjecutivoDto fila,
        Dictionary<Guid, List<ZonificacionVentaEntidad>> zonasPorUsuario,
        Dictionary<Guid, string?> nombrePerfilCache)
    {
        if (!zonasPorUsuario.TryGetValue(fila.IdUsuarioVendedor, out var listaZon))
        {
            return;
        }

        var zonaSel = SeleccionarZonificacionActivaPorLugar(listaZon, fila.IdLugar);
        if (zonaSel == null)
        {
            return;
        }

        fila.ZonificacionVigenciaDesde = zonaSel.FechaInicioCambio ?? zonaSel.FechaCreacion;
        fila.ZonificacionVigenciaHasta = zonaSel.FechaFinCambio;
        if (!string.IsNullOrWhiteSpace(zonaSel.CodigoPerfil))
        {
            fila.Perfil = zonaSel.CodigoPerfil.Trim();
            return;
        }

        if (zonaSel.IdPerfil is { } idPf
            && idPf != Guid.Empty
            && nombrePerfilCache.TryGetValue(idPf, out var nombrePerfil))
        {
            fila.Perfil = nombrePerfil;
        }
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
            _loggerCalculoConsola.LogInformation(
                PrefijoLogMetaAgenciaPuntos + "Meta internacional (MetaPuntosGerenteNivel1): omitida — sin compañía o sin fechas. TieneCompania={Tiene} FechaInicio={Ini} FechaFin={Fin}",
                tieneCompania,
                solicitud.FechaInicio?.ToString("o", CultureInfo.InvariantCulture) ?? "(null)",
                solicitud.FechaFin?.ToString("o", CultureInfo.InvariantCulture) ?? "(null)");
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

        var nombreMeta = IncentivosPorAgenciaParametrizacionConstantes.ParametroMetaPuntosGerenteNivel1;
        var filasMetaEnPresupuesto = parametrosMetaEjecutivo
            .Count(p => string.Equals(p.Parametro?.Trim(), nombreMeta, StringComparison.OrdinalIgnoreCase));
        _loggerCalculoConsola.LogInformation(
            PrefijoLogMetaAgenciaPuntos + "Consulta parametrización meta puntos: IdCompania={Compania} RangoDateOnly={Inicio:yyyy-MM-dd}..{Fin:yyyy-MM-dd} " +
            "FilasPresupuestoMetaEjecutivo={CantPres} FilasConParametroMetaPuntosGerenteNivel1={CantMeta} FilasCodigoIncentivoPorAgencia={CantCod}",
            idCompania,
            inicio,
            fin,
            parametrosMetaEjecutivo.Count,
            filasMetaEnPresupuesto,
            parametrosCodigo?.Count ?? 0);

        IncentivosPorAgenciaTablaMetaPuntosGerenteInternacionalHelper.AplicarMetaPuntosGerenteNivel1PorMesRecalcularCumplimientoYTotales(
            contexto.Filas,
            parametrosMetaEjecutivo,
            parametrosCodigo);

        var detallePorMes = string.Join(
            " | ",
            contexto.Filas
                .Where(f => !f.EsFilaTotales && f.ReferenciaPrimerDiaMesCalendario.HasValue)
                .OrderBy(f => f.ReferenciaPrimerDiaMesCalendario)
                .Select(f =>
                    $"{f.ReferenciaPrimerDiaMesCalendario:yyyy-MM}:Ejec={f.NumeroEjecutivos};Meta={f.MetaPeriodo.ToString(CultureInfo.InvariantCulture)};MetaEsPuntos={f.MetaPeriodoEsMetaEnPuntos}"));
        _loggerCalculoConsola.LogInformation(
            PrefijoLogMetaAgenciaPuntos + "Tras aplicar MetaPuntosGerenteNivel1×NumeroEjecutivos (fila «Meta agencia en PUNTOS»): {DetallePorMes}",
            string.IsNullOrEmpty(detallePorMes) ? "(sin filas mensuales)" : detallePorMes);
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
                out var criteriosAgrupacion))
        {
            return;
        }

        var filtradas = IncentivosPorAgenciaAgrupacionProductoVentasFiltroHelper.FiltrarAgrupadasPorMesPorCriteriosProducto(
            contexto.VentasPrimeraCuotaCubPorMesAgrupadas,
            criteriosAgrupacion);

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

        if (!tieneCompania)
        {
            _loggerCalculoConsola.LogWarning(
                "[incentivos-calculo] Sincronizar puntos cobrados (internacional): omitido — no se resolvió IdCompania para consulta ventas.");
            return;
        }

        if (contexto.VentasPrimeraCuotaCubPorMesAgrupadas == null
            || contexto.VentasPrimeraCuotaCubPorMesAgrupadas.Count == 0)
        {
            _loggerCalculoConsola.LogWarning(
                "[incentivos-calculo] Sincronizar puntos cobrados (internacional): omitido — VentasPrimeraCuotaCubPorMesAgrupadas vacío " +
                "(sin meses CUB tras precarga/filtros; el helper de puntos no corre y PuntosCobradosPeriodo puede quedar 0).");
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

        var filasCub = contexto.VentasPrimeraCuotaCubPorMesAgrupadas.Sum(m => m.Filas.Count);
        var idsCert = contexto.IdsVentasPrecargaCubConNumeroCertificado?.Count ?? 0;
        _loggerCalculoConsola.LogInformation(
            "[incentivos-calculo] Antes SincronizarPuntosCobradosPeriodo: ParametrosIncentivoPorAgencia={Parametros} " +
            "CubMeses={Meses} FilasDetalleCub={FilasCub} IdsVentasConNumeroCertificado={Cert}",
            parametros?.Count ?? 0,
            contexto.VentasPrimeraCuotaCubPorMesAgrupadas.Count,
            filasCub,
            idsCert);
        RegistrarEnConsolaResumenFilasMensuales(contexto.Filas, "Filas mensuales (puntos) justo antes del calculador CUB+parametros");

        IncentivosPorAgenciaTablaPuntosCobradosPeriodoSincronizacionHelper.SincronizarPuntosCobradosPeriodoDesdeVentasCubPorMes(
            contexto.Filas,
            contexto.VentasPrimeraCuotaCubPorMesAgrupadas,
            parametros,
            contexto.IdsVentasPrecargaCubConNumeroCertificado);

        RegistrarEnConsolaResumenFilasMensuales(contexto.Filas, "Tras SincronizarPuntosCobradosPeriodo (calculador rubros cobrados)");
    }

    private async Task AplicarEjecutivosDesdePresupuestoIncentivosSiSolicitudLoIndicaAsync(
        ConsultaIncentivosPorAgenciaContextoConstruccion contexto,
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        CancellationToken cancellationToken)
    {
        if (!solicitud.UsarEjecutivosDesdePresupuestoIncentivos)
        {
            _loggerCalculoConsola.LogInformation(
                PrefijoLogMetaAgenciaPuntos + "Presupuesto Incentivos (NumeroVendedores por mes): omitido — UsarEjecutivosDesdePresupuestoIncentivos=false.");
            return;
        }

        var idsLugar = contexto.IdsLugarAlcanceConsultaPresupuesto;

        var (tieneCompania, idCompania, _) =
            await IncentivosPorAgenciaIdCompaniaConsultaResolutor.ResolverIdCompaniaParaConsultaVentasAsync(
                solicitud,
                _servicioUsuarios,
                cancellationToken).ConfigureAwait(false);

        if (!tieneCompania || !solicitud.FechaInicio.HasValue || !solicitud.FechaFin.HasValue)
        {
            _loggerCalculoConsola.LogInformation(
                PrefijoLogMetaAgenciaPuntos + "Presupuesto Incentivos: omitido — sin compañía o sin fechas. TieneCompania={Tiene}",
                tieneCompania);
            return;
        }

        IReadOnlyDictionary<(int Anio, int Mes), int> sumasPorMes;
        if (idsLugar != null && idsLugar.Count == 0)
        {
            sumasPorMes = new Dictionary<(int Anio, int Mes), int>();
            _loggerCalculoConsola.LogWarning(
                PrefijoLogMetaAgenciaPuntos + "Presupuesto Incentivos: lista explícita de IdLugar vacía — no se consulta BD; sumas por mes vacías.");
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

        var modoFiltroLugar = idsLugar == null
            ? "sin_filtro_todos_lugares"
            : idsLugar.Count.ToString(CultureInfo.InvariantCulture);
        var resumenMeses = string.Join(
            ", ",
            sumasPorMes
                .OrderBy(kv => kv.Key.Anio)
                .ThenBy(kv => kv.Key.Mes)
                .Select(kv => $"{kv.Key.Anio}-{kv.Key.Mes:D2}={kv.Value}"));
        _loggerCalculoConsola.LogInformation(
            PrefijoLogMetaAgenciaPuntos + "Presupuesto SumarNumeroVendedoresActivosPorMesCalendarioAsync resultado: IdCompania={Compania} " +
            "FiltroIdLugar={FiltroLugar} RangoSolicitudFechas={Desde:o}..{Hasta:o} MesesConDato={CantMeses} PorMesCalendario=[{Resumen}]",
            idCompania,
            modoFiltroLugar,
            solicitud.FechaInicio!.Value,
            solicitud.FechaFin!.Value,
            sumasPorMes.Count,
            string.IsNullOrEmpty(resumenMeses) ? "(vacío)" : resumenMeses);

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
            .ResolverIdPerfilAsesorPorNombreAsync(idsPerfil, _zonificacionNombrePerfilPuerto, cancellationToken)
            .ConfigureAwait(false);

        var parametrosAsesor = IncentivosPorAgenciaTablaMetaCmpNumeroMetasHelper.FiltrarParametrosPerfilAsesor(
            parametros,
            idPerfilAsesor);

        IncentivosPorAgenciaTablaMetaCmpNumeroMetasHelper.AplicarMetaCmpNumeroMetasPorMesRecalcularCumplimientoYTotales(
            filas,
            parametrosAsesor);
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

    /// <summary>
    /// Con precarga sin CUB no se rellenan puntos cobrados; la meta sigue viniendo del helper de «puntos gerente nivel 1» con
    /// <see cref="FilaTablaIncentivosPorAgenciaDto.MetaPeriodoEsMetaEnPuntos"/> en <c>true</c>, lo que dejaría el cumplimiento en 0 %.
    /// Para la pantalla de ventas realizadas la regla debe ser <c>VentasPeriodo / MetaPeriodo</c>.
    /// </summary>
    private static void AlinearCumplimientoConVentasPeriodoCuandoPrecargaSinCub(
        List<FilaTablaIncentivosPorAgenciaDto> filas)
    {
        ArgumentNullException.ThrowIfNull(filas);
        foreach (var fila in filas.Where(f => !f.EsFilaTotales))
        {
            fila.MetaPeriodoEsMetaEnPuntos = false;
            fila.Cumplimiento = CumplimientoIncentivosPorAgenciaFormateador.FormatearReglaDeTresParaFila(fila);
        }

        IncentivosPorAgenciaTablaTotalesHelper.AgregarOReemplazarFilaTotales(filas);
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

    private void RegistrarEnConsolaContextoTrasPrecarga(
        ConsultaIncentivosPorAgenciaContextoConstruccion contexto,
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud)
    {
        var cub = contexto.VentasPrimeraCuotaCubPorMesAgrupadas;
        var metricas = contexto.MetricasVentasPeriodoContratoAffinityPorMes;
        var filasCub = cub?.Sum(m => m.Filas.Count) ?? 0;
        var cantCert = contexto.IdsVentasPrecargaCubConNumeroCertificado?.Count ?? 0;
        var idV = solicitud.IdUsuarioVendedorConsulta;
        var tieneVendedor = idV is { } idVal && idVal != Guid.Empty;
        _loggerCalculoConsola.LogInformation(
            "[incentivos-calculo] Tras precarga: IdUsuarioVendedorConsultaTieneValor={TieneVendedor} PrefijoVendedor={Pref} " +
            "ExcluirCubPrecarga={ExcluirCub} CantidadIdsLugarAlcancePresupuesto={CantLugares} " +
            "CubMeses={MesesCub} FilasDetalleCub={FilasCub} VentasConNumeroCertificadoPrecarga={Cert} " +
            "MetricasAffinityMeses={MesesMet}",
            tieneVendedor,
            tieneVendedor ? idV!.Value.ToString("N")[..8] + "…" : "(null)",
            solicitud.ExcluirCubEnPrecargaIncentivosPorAgencia,
            contexto.IdsLugarAlcanceConsultaPresupuesto?.Count ?? -1,
            cub?.Count ?? 0,
            filasCub,
            cantCert,
            metricas?.Count ?? 0);
    }

    private void RegistrarEnConsolaResumenFilasMensuales(
        List<FilaTablaIncentivosPorAgenciaDto> filas,
        string etiqueta)
    {
        var mensuales = filas.Where(f => !f.EsFilaTotales).ToList();
        var sumV = mensuales.Sum(x => x.VentasPeriodo);
        var sumP = mensuales.Sum(x => x.PuntosCobradosPeriodo);
        var sumPd = mensuales.Sum(x => x.PuntosDigitalizadosPeriodo);
        var sumM = mensuales.Sum(x => x.MetaPeriodo);
        _loggerCalculoConsola.LogInformation(
            "[incentivos-calculo] {Etiqueta}: FilasMensuales={Cant} SumaVentasPeriodo={SumV} SumaPuntosCobrados={SumP} " +
            "SumaPuntosDigitalizados={SumPd} SumaMeta={SumM}",
            etiqueta,
            mensuales.Count,
            sumV,
            sumP,
            sumPd,
            sumM);
    }

    private void RegistrarEnConsolaFilaTotalesSiExiste(List<FilaTablaIncentivosPorAgenciaDto> filas)
    {
        var t = filas.FirstOrDefault(f => f.EsFilaTotales);
        if (t == null)
        {
            _loggerCalculoConsola.LogInformation("[incentivos-calculo] Fila TOTALES: no presente en la lista.");
            return;
        }

        _loggerCalculoConsola.LogInformation(
            "[incentivos-calculo] Fila TOTALES: VentasPeriodo={V} PuntosCobradosPeriodo={Pc} PuntosDig={Pd} PuntosNoDig={Pnd} Meta={M} Cumplimiento={Cumpl}",
            t.VentasPeriodo,
            t.PuntosCobradosPeriodo,
            t.PuntosDigitalizadosPeriodo,
            t.PuntosNoDigitalizadosPeriodo,
            t.MetaPeriodo,
            t.Cumplimiento);
    }
}
