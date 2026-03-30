using Microsoft.EntityFrameworkCore;
using SaludSa.IncentivoFunction.Domain.Entidades;
using SaludSa.IncentivoFunction.Infrastructure.DbContext;
using SaludSa.IncentivoFunction.Infrastructure.Entidades;
using ZonificacionHelper = SaludSa.IncentivoFunction.Infrastructure.ZonificacionVentaPerfilHelper;

namespace SaludSa.IncentivoFunction.Infrastructure.Adaptadores;

public partial class VentasConsultaAdaptador
{
    /// <summary>Valor de <see cref="ParametroIncentivoFiltro.TipoParametro"/> para puntos por upgrade (mismo <c>Parametro</c> = IdPlan que la fila de venta).</summary>
    private const string TipoParametroIncentivoUpgrade = "UPGRADE";

    /// <inheritdoc />
    public async Task<IEnumerable<DetalleIncentivosInternacionalInfo>> ConsultarDetalleInternacionalAsync(
        FiltroVentasResumen filtro,
        CancellationToken cancellationToken = default)
    {
        var cadenaConexion = await _servicioKeyVault.ObtenerSecretoAsync(_nombreSecreto);
        var dbOptions = new DbContextOptionsBuilder<VentasConsultaDbContext>()
            .UseSqlServer(cadenaConexion)
            .Options;

        await using var context = new VentasConsultaDbContext(dbOptions);

        var zonas = await VentasConsultaAdaptadorZonificacion.CargarZonificacionActivaAsync(
            context,
            VentasConsultaAdaptadorZonificacion.CrearParametrosCargaZonificacionDesdeFiltro(filtro),
            cancellationToken);
        zonas = VentasConsultaAdaptadorZonificacion.AjustarZonificacionTrasCargaSiInformeComisionaVendedor(filtro, zonas);

        var esGerenteInforme = VentasConsultaAdaptadorZonificacion.EsPerfilGerenteInforme(filtro.CodigoPerfil);
        var idsGerentesInformePrecheck =
            VentasConsultaAdaptadorZonificacion.ResolverIdsGerentesParaInformeInternacional(filtro, zonas);
        if (esGerenteInforme && idsGerentesInformePrecheck.Count == 0)
            return new List<DetalleIncentivosInternacionalInfo>();

        var idsVendedoresSet =
            VentasConsultaAdaptadorZonificacion.ObtenerConjuntoIdsVendedoresGerentesYZonasInternacional(filtro, zonas);

        var fechaInicio = filtro.FechaInicio;
        var fechaFin = filtro.FechaFin;

        var queryBase = context.Ventas.AsNoTracking()
            .Where(v => v.IdCompania == filtro.IdCompania
                && v.Activo
                && v.FechaVenta.HasValue
                && v.IdContratoAffinity.HasValue
                && (idsVendedoresSet == null || idsVendedoresSet.Contains(v.IdVendedor))
                && (filtro.IdsLugares == null || filtro.IdsLugares.Count == 0 || filtro.IdsLugares.Contains(v.IdLugar)));

        // Proyección anónima en el Join (EF traduce a SQL); FilaVentaInternacionalJoin solo en memoria tras materializar.
        var joinQuery = queryBase
            .Join(
                context.TempHisCubPrimerCuota,
                v => (int)v.IdContratoAffinity!.Value,
                c => c.IdClientePlanProducto,
                (v, c) => new
                {
                    v.IdVentas,
                    v.IdVendedor,
                    v.IdPlan,
                    v.IdGrupoProducto,
                    v.IdProducto,
                    v.IdLugar,
                    v.FechaVenta,
                    v.IdVentasPadre,
                    c.CmpFechaPagada
                })
            .Where(x =>
                (x.FechaVenta >= fechaInicio && x.FechaVenta < fechaFin) ||
                (x.FechaVenta < fechaInicio && x.CmpFechaPagada != null && x.CmpFechaPagada >= fechaInicio && x.CmpFechaPagada < fechaFin));

        var filasMaterializadas = await joinQuery.ToListAsync(cancellationToken);
        var filas = filasMaterializadas
            .Select(r => new FilaVentaInternacionalJoin(
                r.IdVentas,
                r.IdVendedor,
                r.IdPlan,
                r.IdGrupoProducto,
                r.IdProducto,
                r.IdLugar,
                r.FechaVenta!.Value,
                r.CmpFechaPagada,
                EsUpgrade: r.IdVentasPadre.HasValue))
            .ToList();

        var hashSetDigitalizadas = await ObtenerIdVentasDigitalizadasSetAsync(
            context,
            filas.Select(x => x.IdVentas).Distinct().ToList(),
            cancellationToken);

        var puntosPorIdPlan = ConstruirPuntosPorIdPlan(filtro.Parametros);
        var puntosUpgradePorIdPlan = ConstruirPuntosUpgradePorIdPlan(filtro.Parametros);

        if (esGerenteInforme)
        {
            var listaG = EjecutarDetalleInternacionalRamaGerente(
                filas,
                idsGerentesInformePrecheck,
                filtro,
                zonas,
                fechaInicio,
                fechaFin,
                hashSetDigitalizadas,
                puntosPorIdPlan,
                puntosUpgradePorIdPlan);
            return RellenarIdPerfilDetalleInternacionalDesdeZonificacion(
                listaG, zonas, filtro.IdCompania, fechaInicio, fechaFin);
        }

        return EjecutarDetalleInternacionalRamaComisionaNoGerente(
            filas,
            filtro,
            zonas,
            idsVendedoresSet,
            fechaInicio,
            fechaFin,
            hashSetDigitalizadas,
            puntosPorIdPlan,
            puntosUpgradePorIdPlan);
    }

    /// <summary>
    /// Informe gerente: una fila de resultado por gerente del filtro, filtrando ventas por zonificación.
    /// </summary>
    private static List<DetalleIncentivosInternacionalInfo> EjecutarDetalleInternacionalRamaGerente(
        List<FilaVentaInternacionalJoin> filas,
        IReadOnlyList<Guid> idsGerentesInforme,
        FiltroVentasResumen filtro,
        IReadOnlyList<ZonificacionVentaLectura> zonas,
        DateTime fechaInicio,
        DateTime fechaFin,
        HashSet<Guid> hashSetDigitalizadas,
        IReadOnlyDictionary<int, int> puntosPorIdPlan,
        IReadOnlyDictionary<int, int> puntosUpgradePorIdPlan)
    {
        var resultadoGerentes = new List<DetalleIncentivosInternacionalInfo>();
        foreach (var idGerente in idsGerentesInforme)
        {
            if (idGerente == Guid.Empty)
                continue;
            var datosG = filas.Where(r =>
                VentasConsultaAdaptadorZonificacion.IncluyeVentaParaGerenteInternacional(
                    zonas, filtro.IdCompania, idGerente, r.IdVendedor, r.IdLugar, r.FechaVenta)).ToList();
            var ventasGanadasG = ConstruirVentasGanadasInternacionalDesdeFilas(datosG, fechaInicio, fechaFin, hashSetDigitalizadas);
            var ventasCobradasAntG = ConstruirVentasCobradasAntInternacionalDesdeFilas(
                datosG, fechaInicio, fechaFin, hashSetDigitalizadas);
            var puntosGanadosPorVendedorG = AgregarPuntosDetalleInternacional(
                ventasGanadasG, puntosPorIdPlan, puntosUpgradePorIdPlan);
            var puntosCobradosAntPorVendedorG = AgregarPuntosDetalleInternacional(
                ventasCobradasAntG, puntosPorIdPlan, puntosUpgradePorIdPlan);
            var filtroGerente = VentasConsultaAdaptadorZonificacion.ConstruirFiltroGerenteDesdeZonificacion(
                zonas, filtro, idGerente);
            resultadoGerentes.AddRange(ConstruirResultadoDetalleInternacionalPorGerente(
                new[] { filtroGerente },
                puntosGanadosPorVendedorG,
                puntosCobradosAntPorVendedorG));
        }

        return resultadoGerentes.OrderBy(r => r.IdVendedor).ToList();
    }

    /// <summary>
    /// Rama comisiona / vendedor: agrega puntos por plan y rellena perfil; opcionalmente completa usuarios sin ventas.
    /// </summary>
    private static List<DetalleIncentivosInternacionalInfo> EjecutarDetalleInternacionalRamaComisionaNoGerente(
        List<FilaVentaInternacionalJoin> filas,
        FiltroVentasResumen filtro,
        IReadOnlyList<ZonificacionVentaLectura> zonas,
        HashSet<Guid>? idsVendedoresSet,
        DateTime fechaInicio,
        DateTime fechaFin,
        HashSet<Guid> hashSetDigitalizadas,
        IReadOnlyDictionary<int, int> puntosPorIdPlan,
        IReadOnlyDictionary<int, int> puntosUpgradePorIdPlan)
    {
        var ventasGanadas = ConstruirVentasGanadasInternacionalDesdeFilas(
            filas, fechaInicio, fechaFin, hashSetDigitalizadas);
        var ventasCobradasAnt = ConstruirVentasCobradasAntInternacionalDesdeFilas(
            filas, fechaInicio, fechaFin, hashSetDigitalizadas);

        var puntosGanadosPorVendedor = AgregarPuntosDetalleInternacional(ventasGanadas, puntosPorIdPlan, puntosUpgradePorIdPlan);
        var puntosCobradosAntPorVendedor = AgregarPuntosDetalleInternacional(ventasCobradasAnt, puntosPorIdPlan, puntosUpgradePorIdPlan);

        var detalle = ConstruirResultadoDetalleInternacional(puntosGanadosPorVendedor, puntosCobradosAntPorVendedor);

        /* Una fila por cada usuario del conjunto que filtra la consulta (zonificación + listas del filtro), con ceros si no hubo ventas.
           Aplica también cuando codigoPerfil es GERENTE pero no hay gerentes inferidos (rama por vendedor). */
        if (idsVendedoresSet is { Count: > 0 })
        {
            var idsOrdenados = idsVendedoresSet.OrderBy(static x => x).ToList();
            var completado = CompletarDetalleInternacionalConUsuariosZonificacionSinVentas(detalle, idsOrdenados);
            return RellenarIdPerfilDetalleInternacionalDesdeZonificacion(
                completado, zonas, filtro.IdCompania, fechaInicio, fechaFin);
        }

        return RellenarIdPerfilDetalleInternacionalDesdeZonificacion(
            detalle, zonas, filtro.IdCompania, fechaInicio, fechaFin);
    }

    /// <inheritdoc />
    public async Task<IEnumerable<DetalleIncentivosInternacionalPorPlanInfo>> ConsultarDetalleInternacionalPorPlanAsync(
        FiltroVentasResumen filtro,
        CancellationToken cancellationToken = default)
    {
        var cadenaConexion = await _servicioKeyVault.ObtenerSecretoAsync(_nombreSecreto);
        var dbOptions = new DbContextOptionsBuilder<VentasConsultaDbContext>()
            .UseSqlServer(cadenaConexion)
            .Options;

        await using var context = new VentasConsultaDbContext(dbOptions);

        var zonas = await VentasConsultaAdaptadorZonificacion.CargarZonificacionActivaAsync(
            context,
            VentasConsultaAdaptadorZonificacion.CrearParametrosCargaZonificacionDesdeFiltro(filtro),
            cancellationToken);
        zonas = VentasConsultaAdaptadorZonificacion.AjustarZonificacionTrasCargaSiInformeComisionaVendedor(filtro, zonas);

        var esGerenteInformePorPlan = VentasConsultaAdaptadorZonificacion.EsPerfilGerenteInforme(filtro.CodigoPerfil);
        var idsGerentesInformePorPlan =
            VentasConsultaAdaptadorZonificacion.ResolverIdsGerentesParaInformeInternacional(filtro, zonas);
        if (esGerenteInformePorPlan && idsGerentesInformePorPlan.Count == 0)
            return new List<DetalleIncentivosInternacionalPorPlanInfo>();

        var idsVendedoresSet =
            VentasConsultaAdaptadorZonificacion.ObtenerConjuntoIdsVendedoresGerentesYZonasInternacional(filtro, zonas);

        var fechaInicio = filtro.FechaInicio;
        var fechaFin = filtro.FechaFin;

        var queryBase = context.Ventas.AsNoTracking()
            .Where(v => v.IdCompania == filtro.IdCompania
                && v.Activo
                && v.FechaVenta.HasValue
                && v.IdContratoAffinity.HasValue
                && v.IdGrupoProducto != InternacionalMetadatoParametros.IdGrupoProductoFamiliaProtegidaNomina
                && (idsVendedoresSet == null || idsVendedoresSet.Contains(v.IdVendedor))
                && (filtro.IdsLugares == null || filtro.IdsLugares.Count == 0 || filtro.IdsLugares.Contains(v.IdLugar)));

        var puntosPorIdPlan = ConstruirPuntosPorIdPlan(filtro.Parametros);
        var puntosUpgradePorIdPlan = ConstruirPuntosUpgradePorIdPlan(filtro.Parametros);
        var parametrosLista = filtro.Parametros ?? Array.Empty<ParametroIncentivoFiltro>();

        if (esGerenteInformePorPlan)
        {
            var joinQueryGerente = queryBase
                .Join(
                    context.TempHisCubPrimerCuota,
                    v => (int)v.IdContratoAffinity!.Value,
                    c => c.IdClientePlanProducto,
                    (v, c) => new { v.IdVentas, v.IdVendedor, v.IdPlan, v.IdGrupoProducto, v.IdProducto, v.IdLugar, v.FechaVenta, v.IdVentasPadre, c.CmpFechaPagada })
                .Where(x =>
                    (x.FechaVenta >= fechaInicio && x.FechaVenta < fechaFin) ||
                    (x.FechaVenta < fechaInicio && x.CmpFechaPagada != null && x.CmpFechaPagada >= fechaInicio && x.CmpFechaPagada < fechaFin));

            var datosGerente = await joinQueryGerente.ToListAsync(cancellationToken);
            var hashSetDigitalizadasGerente = await ObtenerIdVentasDigitalizadasSetAsync(
                context,
                datosGerente.Select(x => x.IdVentas).Distinct().ToList(),
                cancellationToken);

            var filasGerente = datosGerente
                .Select(r => new FilaVentaInternacionalJoin(
                    r.IdVentas,
                    r.IdVendedor,
                    r.IdPlan,
                    r.IdGrupoProducto,
                    r.IdProducto,
                    r.IdLugar,
                    r.FechaVenta!.Value,
                    r.CmpFechaPagada,
                    EsUpgrade: r.IdVentasPadre.HasValue))
                .ToList();
            var resultadoGerentes = new List<DetalleIncentivosInternacionalPorPlanInfo>();
            foreach (var idGerente in idsGerentesInformePorPlan)
            {
                if (idGerente == Guid.Empty)
                    continue;
                var datosG = filasGerente.Where(r =>
                    VentasConsultaAdaptadorZonificacion.IncluyeVentaParaGerenteInternacional(
                        zonas, filtro.IdCompania, idGerente, r.IdVendedor, r.IdLugar, r.FechaVenta)).ToList();
                var ventasGanadasG = ConstruirVentasGanadasPorPlanDesdeFilas(datosG, fechaInicio, fechaFin, hashSetDigitalizadasGerente);
                var ventasCobradasAntG = ConstruirVentasCobradasAntPorPlanDesdeFilas(
                    datosG, fechaInicio, fechaFin, hashSetDigitalizadasGerente);
                var porVendedorPlanG = ConstruirDetallePorPlanDesdeVentas(
                        ventasGanadasG, ventasCobradasAntG, puntosPorIdPlan, puntosUpgradePorIdPlan)
                    .Select(r => CopiarDetallePorPlanInfoConHasUpgrade(r, parametrosLista))
                    .ToList();
                var filtroGerente = VentasConsultaAdaptadorZonificacion.ConstruirFiltroGerenteDesdeZonificacion(
                    zonas, filtro, idGerente);
                resultadoGerentes.AddRange(ConstruirDetallePorPlanPorGerente(new[] { filtroGerente }, porVendedorPlanG));
            }

            return resultadoGerentes.OrderBy(r => r.IdVendedor).ThenBy(r => r.IdPlan).ToList();
        }

        var joinQueryComisiona = queryBase
            .Join(
                context.TempHisCubPrimerCuota,
                v => (int)v.IdContratoAffinity!.Value,
                c => c.IdClientePlanProducto,
                (v, c) => new { v.IdVentas, v.IdVendedor, v.IdPlan, v.IdGrupoProducto, v.IdProducto, v.IdLugar, v.FechaVenta, v.IdVentasPadre, c.CmpFechaPagada })
            .Where(x =>
                x.CmpFechaPagada != null
                && x.CmpFechaPagada >= fechaInicio
                && x.CmpFechaPagada < fechaFin);

        var datosComisiona = await joinQueryComisiona.ToListAsync(cancellationToken);
        var filasComisiona = datosComisiona
            .Where(r => VentaTieneZonificacionVigenteParaDetalleInternacional(
                zonas, filtro.IdCompania, r.IdVendedor, r.IdLugar, r.FechaVenta!.Value))
            .Select(r => new FilaVentaInternacionalJoin(
                r.IdVentas,
                r.IdVendedor,
                r.IdPlan,
                r.IdGrupoProducto,
                r.IdProducto,
                r.IdLugar,
                r.FechaVenta!.Value,
                r.CmpFechaPagada,
                EsUpgrade: r.IdVentasPadre.HasValue))
            .ToList();

        var cmpPorVenta = filasComisiona
            .GroupBy(x => x.IdVentas)
            .ToDictionary(g => g.Key, g => g.First().CmpFechaPagada!.Value);
        var digitalizadasValidasCuota = await ObtenerIdsVentasDigitalizadasValidasParaCuotaAsync(
            context,
            cmpPorVenta,
            cancellationToken);

        var ventasGanadas = ConstruirConteosDetallePorPlanPorBucketFechaVenta(
            filasComisiona, fechaInicio, fechaFin, dentroRangoFechaVenta: true, digitalizadasValidasCuota);
        var ventasCobradasAnt = ConstruirConteosDetallePorPlanPorBucketFechaVenta(
            filasComisiona, fechaInicio, fechaFin, dentroRangoFechaVenta: false, digitalizadasValidasCuota);

        var porVendedorPlan = ConstruirDetallePorPlanDesdeVentasSoloPuntosDigitalizados(
            ventasGanadas, ventasCobradasAnt, puntosPorIdPlan, puntosUpgradePorIdPlan, parametrosLista);
        var agregado = AplicarAgregacionCatalogoDetalleInternacionalPorPlan(porVendedorPlan, parametrosLista);

        return agregado
            .OrderBy(r => r.IdVendedor)
            .ThenBy(r => r.EsAgregacionPorGrupoProducto ? 1 : 0)
            .ThenBy(r => r.IdPlan)
            .ThenBy(r => r.IdGrupoProducto)
            .ThenBy(r => r.IdProducto ?? 0)
            .ToList();
    }

    /// <inheritdoc />
    public async Task<IEnumerable<DetalleIncentivosInternacionalPorMesInfo>> ConsultarDetalleInternacionalPorMesAsync(
        FiltroVentasResumen filtro,
        CancellationToken cancellationToken = default)
    {
        var cadenaConexion = await _servicioKeyVault.ObtenerSecretoAsync(_nombreSecreto);
        var dbOptions = new DbContextOptionsBuilder<VentasConsultaDbContext>()
            .UseSqlServer(cadenaConexion)
            .Options;

        await using var context = new VentasConsultaDbContext(dbOptions);

        var zonas = await VentasConsultaAdaptadorZonificacion.CargarZonificacionActivaAsync(
            context,
            VentasConsultaAdaptadorZonificacion.CrearParametrosCargaZonificacionDesdeFiltro(filtro),
            cancellationToken);
        zonas = VentasConsultaAdaptadorZonificacion.AjustarZonificacionTrasCargaSiInformeComisionaVendedor(filtro, zonas);

        var esGerenteInformePorMes = VentasConsultaAdaptadorZonificacion.EsPerfilGerenteInforme(filtro.CodigoPerfil);
        var idsGerentesInformePorMes =
            VentasConsultaAdaptadorZonificacion.ResolverIdsGerentesParaInformeInternacional(filtro, zonas);
        if (esGerenteInformePorMes && idsGerentesInformePorMes.Count == 0)
            return Array.Empty<DetalleIncentivosInternacionalPorMesInfo>();

        var idsVendedoresSetPorMes =
            VentasConsultaAdaptadorZonificacion.ObtenerConjuntoIdsVendedoresGerentesYZonasInternacional(filtro, zonas);

        var fechaInicio = filtro.FechaInicio;
        var fechaFin = filtro.FechaFin;

        var queryBasePorMes = context.Ventas.AsNoTracking()
            .Where(v => v.IdCompania == filtro.IdCompania
                && v.Activo
                && v.FechaVenta.HasValue
                && v.IdContratoAffinity.HasValue
                && (idsVendedoresSetPorMes == null || idsVendedoresSetPorMes.Contains(v.IdVendedor))
                && (filtro.IdsLugares == null || filtro.IdsLugares.Count == 0 || filtro.IdsLugares.Contains(v.IdLugar)));

        var joinQueryPorMes = queryBasePorMes
            .Join(
                context.TempHisCubPrimerCuota,
                v => (int)v.IdContratoAffinity!.Value,
                c => c.IdClientePlanProducto,
                (v, c) => new { v.IdVentas, v.IdVendedor, v.IdPlan, v.IdGrupoProducto, v.IdProducto, v.IdLugar, v.FechaVenta, v.IdVentasPadre, c.CmpFechaPagada })
            .Where(x =>
                (x.FechaVenta >= fechaInicio && x.FechaVenta < fechaFin) ||
                (x.FechaVenta < fechaInicio && x.CmpFechaPagada != null && x.CmpFechaPagada >= fechaInicio && x.CmpFechaPagada < fechaFin));

        var datosPorMes = await joinQueryPorMes.ToListAsync(cancellationToken);

        var hashSetDigitalizadasPorMes = await ObtenerIdVentasDigitalizadasSetAsync(
            context,
            datosPorMes.Select(x => x.IdVentas).Distinct().ToList(),
            cancellationToken);

        var puntosPorIdPlanPorMes = ConstruirPuntosPorIdPlan(filtro.Parametros);
        var puntosUpgradePorIdPlanPorMes = ConstruirPuntosUpgradePorIdPlan(filtro.Parametros);

        var mesesCalendario = EnumerarMesesCalendarioEnPeriodoInforme(fechaInicio, fechaFin);
        var resultadoPorMes = new List<DetalleIncentivosInternacionalPorMesInfo>();

        if (esGerenteInformePorMes)
        {
            var filasGerentePorMes = datosPorMes
                .Select(r => new FilaVentaInternacionalJoin(
                    r.IdVentas,
                    r.IdVendedor,
                    r.IdPlan,
                    r.IdGrupoProducto,
                    r.IdProducto,
                    r.IdLugar,
                    r.FechaVenta!.Value,
                    r.CmpFechaPagada,
                    EsUpgrade: r.IdVentasPadre.HasValue))
                .ToList();
            foreach (var idGerente in idsGerentesInformePorMes)
            {
                if (idGerente == Guid.Empty)
                    continue;
                var datosG = filasGerentePorMes.Where(r =>
                    VentasConsultaAdaptadorZonificacion.IncluyeVentaParaGerenteInternacional(
                        zonas, filtro.IdCompania, idGerente, r.IdVendedor, r.IdLugar, r.FechaVenta)).ToList();
                var filtroGerente = VentasConsultaAdaptadorZonificacion.ConstruirFiltroGerenteDesdeZonificacion(
                    zonas, filtro, idGerente);
                foreach (var (anio, mes) in mesesCalendario)
                {
                    var ventasGanadasG = ConstruirVentasGanadasInternacionalDesdeFilasEnMesCalendario(
                        datosG, fechaInicio, fechaFin, anio, mes, hashSetDigitalizadasPorMes);
                    var ventasCobradasAntG = ConstruirVentasCobradasAntInternacionalDesdeFilasEnMesCalendario(
                        datosG, fechaInicio, fechaFin, anio, mes, hashSetDigitalizadasPorMes);
                    var puntosGanadosPorVendedorG = AgregarPuntosDetalleInternacional(
                        ventasGanadasG, puntosPorIdPlanPorMes, puntosUpgradePorIdPlanPorMes);
                    var puntosCobradosAntPorVendedorG = AgregarPuntosDetalleInternacional(
                        ventasCobradasAntG, puntosPorIdPlanPorMes, puntosUpgradePorIdPlanPorMes);
                    var filasGerenteMes = ConstruirResultadoDetalleInternacionalPorGerente(
                        new[] { filtroGerente },
                        puntosGanadosPorVendedorG,
                        puntosCobradosAntPorVendedorG);
                    var filasGerenteMesRellenas = RellenarIdPerfilDetalleInternacionalDesdeZonificacion(
                        filasGerenteMes,
                        zonas,
                        filtro.IdCompania,
                        fechaInicio,
                        fechaFin);
                    var det = filasGerenteMesRellenas.FirstOrDefault();
                    if (det == null || (det.TotalPuntos == 0 && det.TotalPuntosDigitalizados == 0))
                        continue;
                    resultadoPorMes.Add(MapearDetalleInternacionalAPorMes(anio, mes, det));
                }
            }
        }
        else
        {
            var filasComisionaPorMes = datosPorMes
                .Select(r => new FilaVentaInternacionalJoin(
                    r.IdVentas,
                    r.IdVendedor,
                    r.IdPlan,
                    r.IdGrupoProducto,
                    r.IdProducto,
                    r.IdLugar,
                    r.FechaVenta!.Value,
                    r.CmpFechaPagada,
                    EsUpgrade: r.IdVentasPadre.HasValue))
                .ToList();
            foreach (var (anio, mes) in mesesCalendario)
            {
                var ventasGanadas = ConstruirVentasGanadasInternacionalDesdeFilasEnMesCalendario(
                    filasComisionaPorMes, fechaInicio, fechaFin, anio, mes, hashSetDigitalizadasPorMes);
                var ventasCobradasAnt = ConstruirVentasCobradasAntInternacionalDesdeFilasEnMesCalendario(
                    filasComisionaPorMes, fechaInicio, fechaFin, anio, mes, hashSetDigitalizadasPorMes);
                var puntosGanadosPorVendedor = AgregarPuntosDetalleInternacional(
                    ventasGanadas, puntosPorIdPlanPorMes, puntosUpgradePorIdPlanPorMes);
                var puntosCobradosAntPorVendedor = AgregarPuntosDetalleInternacional(
                    ventasCobradasAnt, puntosPorIdPlanPorMes, puntosUpgradePorIdPlanPorMes);
                var detalleMes = ConstruirResultadoDetalleInternacional(puntosGanadosPorVendedor, puntosCobradosAntPorVendedor);
                var detalleMesRelleno = RellenarIdPerfilDetalleInternacionalDesdeZonificacion(
                    detalleMes,
                    zonas,
                    filtro.IdCompania,
                    fechaInicio,
                    fechaFin);
                foreach (var det in detalleMesRelleno)
                {
                    if (det.TotalPuntos == 0 && det.TotalPuntosDigitalizados == 0)
                        continue;
                    resultadoPorMes.Add(MapearDetalleInternacionalAPorMes(anio, mes, det));
                }
            }
        }

        return resultadoPorMes
            .OrderBy(r => r.Anio)
            .ThenBy(r => r.Mes)
            .ThenBy(r => r.IdVendedor)
            .ToList();
    }

    private static DetalleIncentivosInternacionalPorMesInfo MapearDetalleInternacionalAPorMes(
        int anio,
        int mes,
        DetalleIncentivosInternacionalInfo det) =>
        new()
        {
            Anio = anio,
            Mes = mes,
            IdVendedor = det.IdVendedor,
            PuntosGanados = det.PuntosGanados,
            PuntosCobradosMesesAnteriores = det.PuntosCobradosMesesAnteriores,
            TotalPuntos = det.TotalPuntos,
            TotalPuntosDigitalizados = det.TotalPuntosDigitalizados,
            IdLugaresConcatenados = det.IdLugaresConcatenados,
            LugaresConVigenciaZonificacion = det.LugaresConVigenciaZonificacion,
            IdPerfil = det.IdPerfil,
            NumeroVendedores = det.NumeroVendedores
        };

    private static List<(int Anio, int Mes)> EnumerarMesesCalendarioEnPeriodoInforme(DateTime fechaInicio, DateTime fechaFinExclusivo)
    {
        var lista = new List<(int Anio, int Mes)>();
        var cursor = new DateTime(fechaInicio.Year, fechaInicio.Month, 1);
        while (cursor < fechaFinExclusivo)
        {
            lista.Add((cursor.Year, cursor.Month));
            cursor = cursor.AddMonths(1);
        }

        return lista;
    }

    /// <summary>
    /// Une ventas ganadas en el período y cobradas en meses anteriores por vendedor y plan, aplicando puntos por plan (venta vs upgrade).
    /// </summary>
    /// <param name="ventasGanadas">Conteos del mes actual por vendedor y plan (ventas sin padre y upgrades con <c>IdVentasPadre</c>).</param>
    /// <param name="ventasCobradasAnt">Conteos cobrados en el período pero con venta anterior por vendedor y plan.</param>
    /// <param name="puntosPorIdPlan">Puntos por venta nueva por identificador de plan.</param>
    /// <param name="puntosUpgradePorIdPlan">Puntos por upgrade por plan (parámetros con tipo <c>UPGRADE</c>).</param>
    /// <returns>Lista de <see cref="DetalleIncentivosInternacionalPorPlanInfo"/> por cada par vendedor-plan presente en cualquiera de las dos listas.</returns>
    private static List<DetalleIncentivosInternacionalPorPlanInfo> ConstruirDetallePorPlanDesdeVentas(
        List<(Guid IdVendedor, int IdPlan, int IdGrupoProducto, int IdProducto, int CantVentas, int CantVentasDig, int CantUpg, int CantUpgDig)> ventasGanadas,
        List<(Guid IdVendedor, int IdPlan, int IdGrupoProducto, int IdProducto, int CantVentas, int CantVentasDig, int CantUpg, int CantUpgDig)> ventasCobradasAnt,
        IReadOnlyDictionary<int, int> puntosPorIdPlan,
        IReadOnlyDictionary<int, int> puntosUpgradePorIdPlan)
    {
        var todosKeys = ventasGanadas
            .Select(x => (x.IdVendedor, x.IdPlan))
            .Concat(ventasCobradasAnt.Select(x => (x.IdVendedor, x.IdPlan)))
            .Distinct()
            .ToList();

        return todosKeys.Select(key =>
        {
            var ganadas = ventasGanadas.FirstOrDefault(x => x.IdVendedor == key.IdVendedor && x.IdPlan == key.IdPlan);
            var cobradasAnt = ventasCobradasAnt.FirstOrDefault(x => x.IdVendedor == key.IdVendedor && x.IdPlan == key.IdPlan);
            var vMesAct = ganadas.IdVendedor != default ? ganadas.CantVentas : 0;
            var vMesActDig = ganadas.IdVendedor != default ? ganadas.CantVentasDig : 0;
            var uMesAct = ganadas.IdVendedor != default ? ganadas.CantUpg : 0;
            var uMesActDig = ganadas.IdVendedor != default ? ganadas.CantUpgDig : 0;
            var vMesAnt = cobradasAnt.IdVendedor != default ? cobradasAnt.CantVentas : 0;
            var vMesAntDig = cobradasAnt.IdVendedor != default ? cobradasAnt.CantVentasDig : 0;
            var uMesAnt = cobradasAnt.IdVendedor != default ? cobradasAnt.CantUpg : 0;
            var uMesAntDig = cobradasAnt.IdVendedor != default ? cobradasAnt.CantUpgDig : 0;
            var puntosVenta = puntosPorIdPlan.TryGetValue(key.IdPlan, out var p) ? p : 0;
            var puntosUpg = puntosUpgradePorIdPlan.TryGetValue(key.IdPlan, out var pu) ? pu : 0;
            var puntosGanadosVentas = (vMesAct + vMesAnt) * puntosVenta;
            var puntosGanadosUpgrades = (uMesAct + uMesAnt) * puntosUpg;
            var totalDigPlan = (vMesActDig + vMesAntDig) * puntosVenta + (uMesActDig + uMesAntDig) * puntosUpg;
            var idGrupoProducto = ganadas.IdVendedor != default
                ? ganadas.IdGrupoProducto
                : cobradasAnt.IdGrupoProducto;
            var idProducto = ganadas.IdVendedor != default
                ? ganadas.IdProducto
                : cobradasAnt.IdProducto;
            return new DetalleIncentivosInternacionalPorPlanInfo
            {
                IdVendedor = key.IdVendedor,
                IdPlan = key.IdPlan,
                IdGrupoProducto = idGrupoProducto,
                IdProducto = idProducto,
                EsAgregacionPorGrupoProducto = false,
                VentasMesActualCobradas = vMesAct,
                VentasMesesAnterioresCobradas = vMesAnt,
                VentasCobradasDigitalizadas = vMesActDig + vMesAntDig,
                UpgradesMesActualCobradas = uMesAct,
                UpgradesMesesAnterioresCobradas = uMesAnt,
                UpgradesCobradasDigitalizadas = uMesActDig + uMesAntDig,
                PuntosGanadosVentas = puntosGanadosVentas,
                PuntosGanadosUpgrades = puntosGanadosUpgrades,
                PuntosGanadosPlan = puntosGanadosVentas + puntosGanadosUpgrades,
                TotalPuntosDigitalizadosPlan = totalDigPlan,
                HasUpgrade = false
            };
        }).ToList();
    }

    /// <summary>
    /// Copia una fila de detalle por plan asignando <see cref="DetalleIncentivosInternacionalPorPlanInfo.HasUpgrade"/> desde parametrización.
    /// </summary>
    private static DetalleIncentivosInternacionalPorPlanInfo CopiarDetallePorPlanInfoConHasUpgrade(
        DetalleIncentivosInternacionalPorPlanInfo r,
        IReadOnlyList<ParametroIncentivoFiltro> parametros) =>
        new()
        {
            IdVendedor = r.IdVendedor,
            IdPlan = r.IdPlan,
            IdGrupoProducto = r.IdGrupoProducto,
            IdProducto = r.IdProducto,
            EsAgregacionPorGrupoProducto = r.EsAgregacionPorGrupoProducto,
            VentasMesActualCobradas = r.VentasMesActualCobradas,
            VentasMesesAnterioresCobradas = r.VentasMesesAnterioresCobradas,
            VentasCobradasDigitalizadas = r.VentasCobradasDigitalizadas,
            UpgradesMesActualCobradas = r.UpgradesMesActualCobradas,
            UpgradesMesesAnterioresCobradas = r.UpgradesMesesAnterioresCobradas,
            UpgradesCobradasDigitalizadas = r.UpgradesCobradasDigitalizadas,
            PuntosGanadosVentas = r.PuntosGanadosVentas,
            PuntosGanadosUpgrades = r.PuntosGanadosUpgrades,
            PuntosGanadosPlan = r.PuntosGanadosPlan,
            TotalPuntosDigitalizadosPlan = r.TotalPuntosDigitalizadosPlan,
            HasUpgrade = InternacionalMetadatoParametros.PlanAdmiteUpgrade(r.IdPlan, r.IdProducto, parametros)
        };

    /// <summary>
    /// Indica si existe fila en <c>ZonificacionVenta</c> para compañía, lugar, vendedor y <c>FechaVenta</c> en vigencia.
    /// </summary>
    private static bool VentaTieneZonificacionVigenteParaDetalleInternacional(
        IReadOnlyList<ZonificacionVentaLectura> zonas,
        Guid idCompania,
        Guid idVendedor,
        Guid idLugar,
        DateTime fechaVenta)
    {
        foreach (var z in zonas)
        {
            if (z.IdCompania != idCompania || z.IdUsuario != idVendedor || z.IdLugar != idLugar)
                continue;
            if (ZonificacionHelper.FilaVigenteEnFecha(z, fechaVenta))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Ventas digitalizadas a tiempo: documento con código y <c>MIN(FechaGeneracion) &lt;= CMP_FECHA_PAGADA</c>.
    /// </summary>
    private static async Task<HashSet<Guid>> ObtenerIdsVentasDigitalizadasValidasParaCuotaAsync(
        VentasConsultaDbContext context,
        IReadOnlyDictionary<Guid, DateTime> cmpFechaPagadaPorIdVenta,
        CancellationToken cancellationToken)
    {
        if (cmpFechaPagadaPorIdVenta.Count == 0)
            return new HashSet<Guid>();

        var ids = cmpFechaPagadaPorIdVenta.Keys.ToList();
        var mins = await context.Documentos.AsNoTracking()
            .Where(d => ids.Contains(d.IdVentas)
                && d.CodigoDigitalizacion != null
                && d.CodigoDigitalizacion.Trim() != "")
            .GroupBy(d => d.IdVentas)
            .Select(g => new { IdVentas = g.Key, MinGen = g.Min(x => x.FechaGeneracion) })
            .ToListAsync(cancellationToken);

        var resultado = new HashSet<Guid>();
        foreach (var m in mins)
        {
            if (!cmpFechaPagadaPorIdVenta.TryGetValue(m.IdVentas, out var cmp))
                continue;
            if (!m.MinGen.HasValue)
                continue;
            if (m.MinGen.Value <= cmp)
                resultado.Add(m.IdVentas);
        }

        return resultado;
    }

    /// <summary>
    /// Conteos por vendedor y plan: cobro en período y <c>FechaVenta</c> dentro o fuera del filtro.
    /// </summary>
    private static List<(Guid IdVendedor, int IdPlan, int IdGrupoProducto, int IdProducto, int CantVentas, int CantVentasDig, int CantUpg, int CantUpgDig)>
        ConstruirConteosDetallePorPlanPorBucketFechaVenta(
            IEnumerable<FilaVentaInternacionalJoin> filas,
            DateTime fechaInicio,
            DateTime fechaFin,
            bool dentroRangoFechaVenta,
            HashSet<Guid> digitalizadasValidasCuota)
    {
        IEnumerable<FilaVentaInternacionalJoin> q = filas
            .Where(r => r.CmpFechaPagada >= fechaInicio && r.CmpFechaPagada < fechaFin);
        q = dentroRangoFechaVenta
            ? q.Where(r => r.FechaVenta >= fechaInicio && r.FechaVenta < fechaFin)
            : q.Where(r => r.FechaVenta < fechaInicio || r.FechaVenta >= fechaFin);

        return q
            .GroupBy(r => r.IdVentas)
            .Select(g => g.First())
            .GroupBy(r => new { r.IdVendedor, r.IdPlan })
            .Select(g => (
                g.Key.IdVendedor,
                g.Key.IdPlan,
                IdGrupoProducto: g.First().IdGrupoProducto,
                IdProducto: g.First().IdProducto,
                CantVentas: g.Count(x => !x.EsUpgrade),
                CantVentasDig: g.Count(x => !x.EsUpgrade && digitalizadasValidasCuota.Contains(x.IdVentas)),
                CantUpg: g.Count(x => x.EsUpgrade),
                CantUpgDig: g.Count(x => x.EsUpgrade && digitalizadasValidasCuota.Contains(x.IdVentas))))
            .ToList();
    }

    /// <summary>
    /// Construye filas de detalle: puntos solo sobre cantidades digitalizadas; <see cref="DetalleIncentivosInternacionalPorPlanInfo.TotalPuntosDigitalizadosPlan"/> en 0.
    /// </summary>
    private static List<DetalleIncentivosInternacionalPorPlanInfo> ConstruirDetallePorPlanDesdeVentasSoloPuntosDigitalizados(
        List<(Guid IdVendedor, int IdPlan, int IdGrupoProducto, int IdProducto, int CantVentas, int CantVentasDig, int CantUpg, int CantUpgDig)> ventasGanadas,
        List<(Guid IdVendedor, int IdPlan, int IdGrupoProducto, int IdProducto, int CantVentas, int CantVentasDig, int CantUpg, int CantUpgDig)> ventasCobradasAnt,
        IReadOnlyDictionary<int, int> puntosPorIdPlan,
        IReadOnlyDictionary<int, int> puntosUpgradePorIdPlan,
        IReadOnlyList<ParametroIncentivoFiltro> parametros)
    {
        var baseList = ConstruirDetallePorPlanDesdeVentas(
            ventasGanadas,
            ventasCobradasAnt,
            puntosPorIdPlan,
            puntosUpgradePorIdPlan);
        return baseList.Select(r =>
        {
            var puntosV = puntosPorIdPlan.TryGetValue(r.IdPlan, out var pv) ? pv : 0;
            var puntosU = puntosUpgradePorIdPlan.TryGetValue(r.IdPlan, out var pu) ? pu : 0;
            var soloDigVentas = r.VentasCobradasDigitalizadas * puntosV;
            var soloDigUpg = r.UpgradesCobradasDigitalizadas * puntosU;
            return new DetalleIncentivosInternacionalPorPlanInfo
            {
                IdVendedor = r.IdVendedor,
                IdPlan = r.IdPlan,
                IdGrupoProducto = r.IdGrupoProducto,
                IdProducto = r.IdProducto,
                EsAgregacionPorGrupoProducto = r.EsAgregacionPorGrupoProducto,
                VentasMesActualCobradas = r.VentasMesActualCobradas,
                VentasMesesAnterioresCobradas = r.VentasMesesAnterioresCobradas,
                VentasCobradasDigitalizadas = r.VentasCobradasDigitalizadas,
                UpgradesMesActualCobradas = r.UpgradesMesActualCobradas,
                UpgradesMesesAnterioresCobradas = r.UpgradesMesesAnterioresCobradas,
                UpgradesCobradasDigitalizadas = r.UpgradesCobradasDigitalizadas,
                PuntosGanadosVentas = soloDigVentas,
                PuntosGanadosUpgrades = soloDigUpg,
                PuntosGanadosPlan = soloDigVentas + soloDigUpg,
                TotalPuntosDigitalizadosPlan = 0,
                HasUpgrade = InternacionalMetadatoParametros.PlanAdmiteUpgrade(r.IdPlan, r.IdProducto, parametros)
            };
        }).ToList();
    }

    /// <summary>
    /// Agrupa Familia Protegida por <c>IdProducto</c>; Empresa/Hogar por <c>IdGrupoProducto</c> del catálogo; el resto queda por plan.
    /// </summary>
    private static List<DetalleIncentivosInternacionalPorPlanInfo> AplicarAgregacionCatalogoDetalleInternacionalPorPlan(
        List<DetalleIncentivosInternacionalPorPlanInfo> filas,
        IReadOnlyList<ParametroIncentivoFiltro> parametros)
    {
        var idsCatalogo = InternacionalMetadatoParametros.ObtenerIdsGrupoCatalogo(parametros);
        if (idsCatalogo.Count == 0)
            return filas;

        var porProductoFamilia = new Dictionary<(Guid V, int IdProducto), List<DetalleIncentivosInternacionalPorPlanInfo>>();
        var porGrupoOtros = new Dictionary<(Guid V, int IdGrupo), List<DetalleIncentivosInternacionalPorPlanInfo>>();
        var mantener = new List<DetalleIncentivosInternacionalPorPlanInfo>();

        foreach (var fila in filas)
        {
            var idGrupo = fila.IdGrupoProducto;
            if (idGrupo == InternacionalMetadatoParametros.IdGrupoProductoFamiliaProtegida)
            {
                var key = (fila.IdVendedor, fila.IdProducto ?? 0);
                if (!porProductoFamilia.TryGetValue(key, out var lista))
                {
                    lista = new List<DetalleIncentivosInternacionalPorPlanInfo>();
                    porProductoFamilia[key] = lista;
                }

                lista.Add(fila);
                continue;
            }

            if (idsCatalogo.Contains(idGrupo))
            {
                var keyG = (fila.IdVendedor, idGrupo);
                if (!porGrupoOtros.TryGetValue(keyG, out var listaG))
                {
                    listaG = new List<DetalleIncentivosInternacionalPorPlanInfo>();
                    porGrupoOtros[keyG] = listaG;
                }

                listaG.Add(fila);
                continue;
            }

            mantener.Add(fila);
        }

        var agregadasFamilia = porProductoFamilia.Values.Select(lista =>
            FusionarFilasDetalleInternacionalPorPlan(
                lista,
                idPlan: lista.Max(x => x.IdPlan),
                idGrupoProducto: InternacionalMetadatoParametros.IdGrupoProductoFamiliaProtegida,
                idProducto: lista[0].IdProducto,
                esAgregacion: true,
                parametros)).ToList();

        var agregadasGrupo = porGrupoOtros.Values.Select(lista =>
            FusionarFilasDetalleInternacionalPorPlan(
                lista,
                idPlan: InternacionalMetadatoParametros.IdPlanSinteticoAgregacionGrupo,
                idGrupoProducto: lista[0].IdGrupoProducto,
                idProducto: null,
                esAgregacion: true,
                parametros)).ToList();

        return mantener.Concat(agregadasFamilia).Concat(agregadasGrupo).ToList();
    }

    private static DetalleIncentivosInternacionalPorPlanInfo FusionarFilasDetalleInternacionalPorPlan(
        IReadOnlyList<DetalleIncentivosInternacionalPorPlanInfo> lista,
        int idPlan,
        int idGrupoProducto,
        int? idProducto,
        bool esAgregacion,
        IReadOnlyList<ParametroIncentivoFiltro> parametros)
    {
        var idV = lista[0].IdVendedor;
        var idPlanParaUpgrade = lista.Max(x => x.IdPlan);
        return new DetalleIncentivosInternacionalPorPlanInfo
        {
            IdVendedor = idV,
            IdPlan = idPlan,
            IdGrupoProducto = idGrupoProducto,
            IdProducto = idProducto,
            EsAgregacionPorGrupoProducto = esAgregacion,
            VentasMesActualCobradas = lista.Sum(x => x.VentasMesActualCobradas),
            VentasMesesAnterioresCobradas = lista.Sum(x => x.VentasMesesAnterioresCobradas),
            VentasCobradasDigitalizadas = lista.Sum(x => x.VentasCobradasDigitalizadas),
            UpgradesMesActualCobradas = lista.Sum(x => x.UpgradesMesActualCobradas),
            UpgradesMesesAnterioresCobradas = lista.Sum(x => x.UpgradesMesesAnterioresCobradas),
            UpgradesCobradasDigitalizadas = lista.Sum(x => x.UpgradesCobradasDigitalizadas),
            PuntosGanadosVentas = lista.Sum(x => x.PuntosGanadosVentas),
            PuntosGanadosUpgrades = lista.Sum(x => x.PuntosGanadosUpgrades),
            PuntosGanadosPlan = lista.Sum(x => x.PuntosGanadosPlan),
            TotalPuntosDigitalizadosPlan = 0,
            HasUpgrade = lista.Any(x => x.HasUpgrade)
                || InternacionalMetadatoParametros.PlanAdmiteUpgrade(idPlanParaUpgrade, idProducto, parametros)
        };
    }

    /// <summary>
    /// Agrega el detalle por plan para cada gerente: promedia métricas del equipo de asesores y suma las del propio gerente por plan.
    /// </summary>
    /// <param name="gerentesVendedores">Gerentes con lista de vendedores del equipo.</param>
    /// <param name="porVendedorPlan">Detalle ya calculado por vendedor y plan (incluye gerente y asesores).</param>
    /// <returns>Filas con <c>IdVendedor</c> igual al gerente, una por plan relevante, ordenadas por vendedor y plan.</returns>
    private static List<DetalleIncentivosInternacionalPorPlanInfo> ConstruirDetallePorPlanPorGerente(
        IEnumerable<GerenteVendedoresFiltro> gerentesVendedores,
        List<DetalleIncentivosInternacionalPorPlanInfo> porVendedorPlan)
    {
        var porVendedorPlanDict = porVendedorPlan
            .GroupBy(r => r.IdVendedor)
            .ToDictionary(g => g.Key, g => g.ToDictionary(x => x.IdPlan, x => x));

        return gerentesVendedores.SelectMany(g =>
        {
            var asesores = g.Vendedores;
            var nAsesores = asesores.Count;
            var dictGerente = porVendedorPlanDict.TryGetValue(g.IdGerente, out var dg) ? dg : null;
            var todosPlanes = porVendedorPlan.Select(r => r.IdPlan).Distinct().ToList();
            var planesGerente = dictGerente != null ? dictGerente.Keys.ToList() : new List<int>();
            var planesAsesores = asesores
                .Where(porVendedorPlanDict.ContainsKey)
                .SelectMany(idV => porVendedorPlanDict[idV].Keys)
                .Distinct()
                .ToList();
            var planes = todosPlanes.Union(planesGerente).Union(planesAsesores).Distinct().ToList();

            return planes.Select(idPlan =>
            {
                var sumaVentasMesActualAsesores = asesores.Where(porVendedorPlanDict.ContainsKey).Sum(idV =>
                    porVendedorPlanDict[idV].TryGetValue(idPlan, out var r) ? r.VentasMesActualCobradas : 0);
                var sumaVentasMesesAntAsesores = asesores.Where(porVendedorPlanDict.ContainsKey).Sum(idV =>
                    porVendedorPlanDict[idV].TryGetValue(idPlan, out var r) ? r.VentasMesesAnterioresCobradas : 0);
                var sumaDigitalizadasAsesores = asesores.Where(porVendedorPlanDict.ContainsKey).Sum(idV =>
                    porVendedorPlanDict[idV].TryGetValue(idPlan, out var r) ? r.VentasCobradasDigitalizadas : 0);
                var sumaUpgMesActualAsesores = asesores.Where(porVendedorPlanDict.ContainsKey).Sum(idV =>
                    porVendedorPlanDict[idV].TryGetValue(idPlan, out var r) ? r.UpgradesMesActualCobradas : 0);
                var sumaUpgMesesAntAsesores = asesores.Where(porVendedorPlanDict.ContainsKey).Sum(idV =>
                    porVendedorPlanDict[idV].TryGetValue(idPlan, out var r) ? r.UpgradesMesesAnterioresCobradas : 0);
                var sumaUpgDigAsesores = asesores.Where(porVendedorPlanDict.ContainsKey).Sum(idV =>
                    porVendedorPlanDict[idV].TryGetValue(idPlan, out var r) ? r.UpgradesCobradasDigitalizadas : 0);
                var sumaPuntosVentasAsesores = asesores.Where(porVendedorPlanDict.ContainsKey).Sum(idV =>
                    porVendedorPlanDict[idV].TryGetValue(idPlan, out var r) ? r.PuntosGanadosVentas : 0);
                var sumaPuntosUpgradesAsesores = asesores.Where(porVendedorPlanDict.ContainsKey).Sum(idV =>
                    porVendedorPlanDict[idV].TryGetValue(idPlan, out var r) ? r.PuntosGanadosUpgrades : 0);
                var sumaPuntosDigAsesores = asesores.Where(porVendedorPlanDict.ContainsKey).Sum(idV =>
                    porVendedorPlanDict[idV].TryGetValue(idPlan, out var r) ? r.TotalPuntosDigitalizadosPlan : 0);

                var ventasMesActualGerente = dictGerente != null && dictGerente.TryGetValue(idPlan, out var rg) ? rg.VentasMesActualCobradas : 0;
                var ventasMesesAntGerente = dictGerente != null && dictGerente.TryGetValue(idPlan, out var rg2) ? rg2.VentasMesesAnterioresCobradas : 0;
                var digitalizadasGerente = dictGerente != null && dictGerente.TryGetValue(idPlan, out var rg3) ? rg3.VentasCobradasDigitalizadas : 0;
                var upgMesActualGerente = dictGerente != null && dictGerente.TryGetValue(idPlan, out var rg6) ? rg6.UpgradesMesActualCobradas : 0;
                var upgMesAntGerente = dictGerente != null && dictGerente.TryGetValue(idPlan, out var rg7) ? rg7.UpgradesMesesAnterioresCobradas : 0;
                var upgDigGerente = dictGerente != null && dictGerente.TryGetValue(idPlan, out var rg8) ? rg8.UpgradesCobradasDigitalizadas : 0;
                var puntosVentasGerente = dictGerente != null && dictGerente.TryGetValue(idPlan, out var rg9) ? rg9.PuntosGanadosVentas : 0;
                var puntosUpgGerente = dictGerente != null && dictGerente.TryGetValue(idPlan, out var rg10) ? rg10.PuntosGanadosUpgrades : 0;
                var puntosDigGerente = dictGerente != null && dictGerente.TryGetValue(idPlan, out var rg5) ? rg5.TotalPuntosDigitalizadosPlan : 0;

                var ventasMesActual = (nAsesores > 0 ? sumaVentasMesActualAsesores / nAsesores : 0) + ventasMesActualGerente;
                var ventasMesesAnt = (nAsesores > 0 ? sumaVentasMesesAntAsesores / nAsesores : 0) + ventasMesesAntGerente;
                var digitalizadas = (nAsesores > 0 ? sumaDigitalizadasAsesores / nAsesores : 0) + digitalizadasGerente;
                var upgradesMesActual = (nAsesores > 0 ? sumaUpgMesActualAsesores / nAsesores : 0) + upgMesActualGerente;
                var upgradesMesesAnt = (nAsesores > 0 ? sumaUpgMesesAntAsesores / nAsesores : 0) + upgMesAntGerente;
                var upgradesDig = (nAsesores > 0 ? sumaUpgDigAsesores / nAsesores : 0) + upgDigGerente;
                var puntosGanadosVentas = (nAsesores > 0 ? sumaPuntosVentasAsesores / nAsesores : 0) + puntosVentasGerente;
                var puntosGanadosUpgrades = (nAsesores > 0 ? sumaPuntosUpgradesAsesores / nAsesores : 0) + puntosUpgGerente;
                var puntosPlan = puntosGanadosVentas + puntosGanadosUpgrades;
                var puntosDigPlan = (nAsesores > 0 ? sumaPuntosDigAsesores / nAsesores : 0) + puntosDigGerente;

                var muestraPlan = porVendedorPlan.FirstOrDefault(r => r.IdPlan == idPlan);

                return new DetalleIncentivosInternacionalPorPlanInfo
                {
                    IdVendedor = g.IdGerente,
                    IdPlan = idPlan,
                    IdGrupoProducto = muestraPlan?.IdGrupoProducto ?? 0,
                    IdProducto = muestraPlan?.IdProducto,
                    EsAgregacionPorGrupoProducto = muestraPlan?.EsAgregacionPorGrupoProducto ?? false,
                    VentasMesActualCobradas = ventasMesActual,
                    VentasMesesAnterioresCobradas = ventasMesesAnt,
                    VentasCobradasDigitalizadas = digitalizadas,
                    UpgradesMesActualCobradas = upgradesMesActual,
                    UpgradesMesesAnterioresCobradas = upgradesMesesAnt,
                    UpgradesCobradasDigitalizadas = upgradesDig,
                    PuntosGanadosVentas = puntosGanadosVentas,
                    PuntosGanadosUpgrades = puntosGanadosUpgrades,
                    PuntosGanadosPlan = puntosPlan,
                    TotalPuntosDigitalizadosPlan = puntosDigPlan,
                    HasUpgrade = muestraPlan?.HasUpgrade ?? false
                };
            });
        }).OrderBy(r => r.IdVendedor).ThenBy(r => r.IdPlan).ToList();
    }

    /// <summary>
    /// Construye el detalle Internacional agregado por gerente: promedia puntos del equipo y suma los del gerente, uniendo lugares.
    /// </summary>
    /// <param name="gerentesVendedores">Gerentes con sus asesores.</param>
    /// <param name="puntosGanadosPorVendedor">Puntos ganados en el período por vendedor (total, digitalizados, lugares).</param>
    /// <param name="puntosCobradosAntPorVendedor">Puntos por cobros de ventas anteriores por vendedor.</param>
    /// <returns>Lista de <see cref="DetalleIncentivosInternacionalInfo"/> por gerente ordenada por <c>IdVendedor</c>.</returns>
    private static List<DetalleIncentivosInternacionalInfo> ConstruirResultadoDetalleInternacionalPorGerente(
        IEnumerable<GerenteVendedoresFiltro> gerentesVendedores,
        Dictionary<Guid, (int Puntos, int PuntosDigitalizados, List<Guid> IdLugares)> puntosGanadosPorVendedor,
        Dictionary<Guid, (int Puntos, int PuntosDigitalizados, List<Guid> IdLugares)> puntosCobradosAntPorVendedor)
    {
        return gerentesVendedores
            .Select(g =>
            {
                var asesores = g.Vendedores;
                var nAsesores = asesores.Count;

                var sumaGanadosAsesores = asesores.Where(puntosGanadosPorVendedor.ContainsKey).Sum(idV => puntosGanadosPorVendedor[idV].Puntos);
                var sumaCobradosAntAsesores = asesores.Where(puntosCobradosAntPorVendedor.ContainsKey).Sum(idV => puntosCobradosAntPorVendedor[idV].Puntos);
                var sumaGanadosDigitalizadosAsesores = asesores.Where(puntosGanadosPorVendedor.ContainsKey).Sum(idV => puntosGanadosPorVendedor[idV].PuntosDigitalizados);
                var sumaCobradosAntDigitalizadosAsesores = asesores.Where(puntosCobradosAntPorVendedor.ContainsKey).Sum(idV => puntosCobradosAntPorVendedor[idV].PuntosDigitalizados);
                var idLugaresAsesores = asesores
                    .SelectMany(idV =>
                        (puntosGanadosPorVendedor.ContainsKey(idV) ? puntosGanadosPorVendedor[idV].IdLugares ?? Enumerable.Empty<Guid>() : Enumerable.Empty<Guid>())
                        .Concat(puntosCobradosAntPorVendedor.ContainsKey(idV) ? puntosCobradosAntPorVendedor[idV].IdLugares ?? Enumerable.Empty<Guid>() : Enumerable.Empty<Guid>()))
                    .Distinct()
                    .ToList();

                var promedioGanadosAsesores = nAsesores > 0 ? sumaGanadosAsesores / nAsesores : 0;
                var promedioCobradosAntAsesores = nAsesores > 0 ? sumaCobradosAntAsesores / nAsesores : 0;
                var promedioGanadosDigitalizadosAsesores = nAsesores > 0 ? sumaGanadosDigitalizadosAsesores / nAsesores : 0;
                var promedioCobradosAntDigitalizadosAsesores = nAsesores > 0 ? sumaCobradosAntDigitalizadosAsesores / nAsesores : 0;

                var puntosGerente = puntosGanadosPorVendedor.TryGetValue(g.IdGerente, out var pg)
                    ? pg
                    : (Puntos: 0, PuntosDigitalizados: 0, IdLugares: new List<Guid>());
                var cobradosGerente = puntosCobradosAntPorVendedor.TryGetValue(g.IdGerente, out var cg)
                    ? cg
                    : (Puntos: 0, PuntosDigitalizados: 0, IdLugares: new List<Guid>());

                var puntosGanados = promedioGanadosAsesores + puntosGerente.Puntos;
                var puntosCobradosMesesAnteriores = promedioCobradosAntAsesores + cobradosGerente.Puntos;
                var totalPuntos = puntosGanados + puntosCobradosMesesAnteriores;
                var puntosDigitalizadosGanados = promedioGanadosDigitalizadosAsesores + puntosGerente.PuntosDigitalizados;
                var puntosDigitalizadosCobradosAnt = promedioCobradosAntDigitalizadosAsesores + cobradosGerente.PuntosDigitalizados;
                var totalPuntosDigitalizados = puntosDigitalizadosGanados + puntosDigitalizadosCobradosAnt;

                var idLugaresGerente = (puntosGerente.IdLugares ?? Enumerable.Empty<Guid>())
                    .Concat(cobradosGerente.IdLugares ?? Enumerable.Empty<Guid>());
                var idLugaresUnicos = idLugaresAsesores.Concat(idLugaresGerente).Distinct();

                return new DetalleIncentivosInternacionalInfo
                {
                    IdVendedor = g.IdGerente,
                    PuntosGanados = puntosGanados,
                    PuntosCobradosMesesAnteriores = puntosCobradosMesesAnteriores,
                    TotalPuntos = totalPuntos,
                    TotalPuntosDigitalizados = totalPuntosDigitalizados,
                    IdLugaresConcatenados = UnirIdLugaresDesdeGuids(idLugaresUnicos),
                    NumeroVendedores = nAsesores
                };
            })
            .OrderBy(r => r.IdVendedor)
            .ToList();
    }

    /// <summary>
    /// Consulta en documentos los identificadores de venta que tienen código de digitalización no vacío.
    /// </summary>
    /// <param name="context">Contexto de solo lectura de ventas y documentos.</param>
    /// <param name="idVentasEnConsulta">Ventas candidatas a marcar como digitalizadas.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Conjunto de <c>IdVentas</c> digitalizadas; vacío si la lista de entrada está vacía.</returns>
    private static async Task<HashSet<Guid>> ObtenerIdVentasDigitalizadasSetAsync(
        VentasConsultaDbContext context,
        List<Guid> idVentasEnConsulta,
        CancellationToken cancellationToken)
    {
        if (idVentasEnConsulta.Count == 0)
            return new HashSet<Guid>();

        var idVentasDigitalizadas = await context.Documentos
            .Where(d => idVentasEnConsulta.Contains(d.IdVentas)
                && d.CodigoDigitalizacion != null
                && d.CodigoDigitalizacion.Trim() != "")
            .Select(d => d.IdVentas)
            .Distinct()
            .ToListAsync(cancellationToken);

        return new HashSet<Guid>(idVentasDigitalizadas);
    }

    /// <summary>
    /// Asigna <see cref="DetalleIncentivosInternacionalInfo.IdPerfil"/> y <see cref="DetalleIncentivosInternacionalInfo.LugaresConVigenciaZonificacion"/>
    /// desde <c>ZonificacionVenta</c>, manteniendo <see cref="DetalleIncentivosInternacionalInfo.IdLugaresConcatenados"/> como GUID separados por coma.
    /// </summary>
    private static List<DetalleIncentivosInternacionalInfo> RellenarIdPerfilDetalleInternacionalDesdeZonificacion(
        List<DetalleIncentivosInternacionalInfo> detalle,
        IReadOnlyList<ZonificacionVentaLectura> zonas,
        Guid idCompania,
        DateTime fechaInicioReporte,
        DateTime fechaFinReporte)
    {
        return detalle
            .Select(r =>
            {
                var idPerfil = ZonificacionVentaPerfilHelper.ResolverIdPerfilDesdeZonificacionParaUsuario(
                    zonas, idCompania, r.IdVendedor, fechaInicioReporte, fechaFinReporte);
                var lugaresVigencia = ZonificacionVentaPerfilHelper.ConstruirLugaresConVigenciaZonificacionInternacional(
                    zonas, idCompania, r.IdVendedor, r.IdLugaresConcatenados, fechaInicioReporte, fechaFinReporte);
                return CopiarDetalleInternacionalConZonificacionEnriquecida(r, idPerfil, lugaresVigencia);
            })
            .ToList();
    }

    private static DetalleIncentivosInternacionalInfo CopiarDetalleInternacionalConZonificacionEnriquecida(
        DetalleIncentivosInternacionalInfo r,
        Guid? idPerfil,
        IReadOnlyList<LugarVigenciaZonificacionInternacional> lugaresConVigenciaZonificacion) =>
        new()
        {
            IdVendedor = r.IdVendedor,
            PuntosGanados = r.PuntosGanados,
            PuntosCobradosMesesAnteriores = r.PuntosCobradosMesesAnteriores,
            TotalPuntos = r.TotalPuntos,
            TotalPuntosDigitalizados = r.TotalPuntosDigitalizados,
            IdLugaresConcatenados = r.IdLugaresConcatenados,
            LugaresConVigenciaZonificacion = lugaresConVigenciaZonificacion,
            NumeroVendedores = r.NumeroVendedores,
            IdPerfil = idPerfil
        };

    /// <summary>
    /// Añade filas con ceros para cada id del conjunto que filtra la consulta Internacional y aún no está en <paramref name="detalle"/>.
    /// </summary>
    private static List<DetalleIncentivosInternacionalInfo> CompletarDetalleInternacionalConUsuariosZonificacionSinVentas(
        List<DetalleIncentivosInternacionalInfo> detalle,
        IReadOnlyList<Guid> idsUsuariosZonificacion)
    {
        var existentes = detalle.Select(static r => r.IdVendedor).ToHashSet();
        foreach (var id in idsUsuariosZonificacion)
        {
            if (existentes.Contains(id))
                continue;
            detalle.Add(new DetalleIncentivosInternacionalInfo
            {
                IdVendedor = id,
                PuntosGanados = 0,
                PuntosCobradosMesesAnteriores = 0,
                TotalPuntos = 0,
                TotalPuntosDigitalizados = 0,
                IdLugaresConcatenados = null
            });
            existentes.Add(id);
        }

        return detalle.OrderBy(static r => r.IdVendedor).ToList();
    }

    /// <summary>
    /// Combina por vendedor los puntos ganados y los de cobros de meses anteriores en filas de detalle Internacional.
    /// </summary>
    /// <param name="puntosGanadosPorVendedor">Puntos del período por vendedor.</param>
    /// <param name="puntosCobradosAntPorVendedor">Puntos por cobros aplazados por vendedor.</param>
    /// <returns>Lista ordenada por <c>IdVendedor</c> con totales y lugares concatenados.</returns>
    private static List<DetalleIncentivosInternacionalInfo> ConstruirResultadoDetalleInternacional(
        Dictionary<Guid, (int Puntos, int PuntosDigitalizados, List<Guid> IdLugares)> puntosGanadosPorVendedor,
        Dictionary<Guid, (int Puntos, int PuntosDigitalizados, List<Guid> IdLugares)> puntosCobradosAntPorVendedor)
    {
        var todosIdVendedor = puntosGanadosPorVendedor.Keys.Union(puntosCobradosAntPorVendedor.Keys).Distinct();

        return todosIdVendedor
            .Select(idVendedor =>
            {
                var ganados = puntosGanadosPorVendedor.TryGetValue(idVendedor, out var g)
                    ? g
                    : (Puntos: 0, PuntosDigitalizados: 0, IdLugares: new List<Guid>());
                var cobradosAnt = puntosCobradosAntPorVendedor.TryGetValue(idVendedor, out var c)
                    ? c
                    : (Puntos: 0, PuntosDigitalizados: 0, IdLugares: new List<Guid>());
                var idLugaresUnicos = (ganados.IdLugares ?? Enumerable.Empty<Guid>())
                    .Concat(cobradosAnt.IdLugares ?? Enumerable.Empty<Guid>())
                    .Distinct();
                return new DetalleIncentivosInternacionalInfo
                {
                    IdVendedor = idVendedor,
                    PuntosGanados = ganados.Puntos,
                    PuntosCobradosMesesAnteriores = cobradosAnt.Puntos,
                    TotalPuntos = ganados.Puntos + cobradosAnt.Puntos,
                    TotalPuntosDigitalizados = ganados.PuntosDigitalizados + cobradosAnt.PuntosDigitalizados,
                    IdLugaresConcatenados = UnirIdLugaresDesdeGuids(idLugaresUnicos)
                };
            })
            .OrderBy(r => r.IdVendedor)
            .ToList();
    }

    /// <summary>
    /// Multiplica cantidades por puntos del plan (venta y upgrade) y agrupa por vendedor sumando puntos, digitalizados y lugares distintos.
    /// </summary>
    /// <param name="porVendedorPlan">Filas con conteos por vendedor, plan y lista de lugares.</param>
    /// <param name="puntosPorIdPlan">Puntos unitarios por venta nueva por <c>IdPlan</c>.</param>
    /// <param name="puntosUpgradePorIdPlan">Puntos unitarios por upgrade por <c>IdPlan</c>.</param>
    /// <returns>Diccionario por vendedor con tuplas de puntos y lista de lugares únicos.</returns>
    private static Dictionary<Guid, (int Puntos, int PuntosDigitalizados, List<Guid> IdLugares)> AgregarPuntosDetalleInternacional(
        List<(Guid IdVendedor, int IdPlan, int CantVentas, int CantVentasDig, int CantUpg, int CantUpgDig, List<Guid> IdLugares)> porVendedorPlan,
        IReadOnlyDictionary<int, int> puntosPorIdPlan,
        IReadOnlyDictionary<int, int> puntosUpgradePorIdPlan)
    {
        var conPuntos = porVendedorPlan
            .Select(r =>
            {
                var pV = puntosPorIdPlan.TryGetValue(r.IdPlan, out var pv) ? pv : 0;
                var pU = puntosUpgradePorIdPlan.TryGetValue(r.IdPlan, out var pu) ? pu : 0;
                return new
                {
                    r.IdVendedor,
                    Puntos = r.CantVentas * pV + r.CantUpg * pU,
                    PuntosDigitalizados = r.CantVentasDig * pV + r.CantUpgDig * pU,
                    r.IdLugares
                };
            })
            .ToList();

        return conPuntos
            .GroupBy(x => x.IdVendedor)
            .ToDictionary(
                g => g.Key,
                g => (
                    g.Sum(x => x.Puntos),
                    g.Sum(x => x.PuntosDigitalizados),
                    g.SelectMany(x => x.IdLugares).Distinct().ToList()));
    }

    /// <summary>
    /// Construye el mapa de puntos por plan desde parámetros donde la clave es el IdPlan numérico y el valor los puntos.
    /// </summary>
    /// <param name="parametros">Lista de parámetros con <c>Parametro</c> e <c>Valor</c> numéricos.</param>
    /// <returns>Diccionario IdPlan → puntos; vacío si no hay parámetros válidos.</returns>
    private static IReadOnlyDictionary<int, int> ConstruirPuntosPorIdPlan(IReadOnlyList<ParametroIncentivoFiltro>? parametros)
    {
        if (parametros == null)
            return new Dictionary<int, int>();

        return parametros
            .Where(p => !InternacionalMetadatoParametros.EsMetadatoInternacional(p.TipoParametro))
            .Where(p => !EsTipoParametroUpgrade(p.TipoParametro))
            .Where(p => !string.IsNullOrWhiteSpace(p.Parametro) && !string.IsNullOrWhiteSpace(p.Valor))
            .Select(p =>
            {
                var okPlan = int.TryParse(p.Parametro!.Trim(), out var idPlan);
                var okValor = int.TryParse(p.Valor!.Trim(), out var puntos);
                return (ok: okPlan && okValor, idPlan, puntos);
            })
            .Where(t => t.ok)
            .GroupBy(t => t.idPlan)
            .ToDictionary(g => g.Key, g => g.Last().puntos);
    }

    /// <summary>
    /// Mapa IdPlan → puntos por upgrade (filas de parámetros con <see cref="TipoParametroIncentivoUpgrade"/>).
    /// </summary>
    private static IReadOnlyDictionary<int, int> ConstruirPuntosUpgradePorIdPlan(IReadOnlyList<ParametroIncentivoFiltro>? parametros)
    {
        if (parametros == null)
            return new Dictionary<int, int>();

        return parametros
            .Where(p => !InternacionalMetadatoParametros.EsMetadatoInternacional(p.TipoParametro))
            .Where(p => EsTipoParametroUpgrade(p.TipoParametro))
            .Where(p => !string.IsNullOrWhiteSpace(p.Parametro) && !string.IsNullOrWhiteSpace(p.Valor))
            .Select(p =>
            {
                var okPlan = int.TryParse(p.Parametro!.Trim(), out var idPlan);
                var okValor = int.TryParse(p.Valor!.Trim(), out var puntos);
                return (ok: okPlan && okValor, idPlan, puntos);
            })
            .Where(t => t.ok)
            .GroupBy(t => t.idPlan)
            .ToDictionary(g => g.Key, g => g.Last().puntos);
    }

    private static bool EsTipoParametroUpgrade(string? tipoParametro) =>
        string.Equals(tipoParametro?.Trim(), TipoParametroIncentivoUpgrade, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Convierte una secuencia de GUID de lugar en una cadena única separada por comas (formato texto para el DTO).
    /// </summary>
    /// <param name="ids">Identificadores de lugar; se ignoran <see cref="Guid.Empty"/>.</param>
    /// <returns>Cadena unida o <c>null</c> si no queda ningún identificador.</returns>
    private static string? UnirIdLugaresDesdeGuids(IEnumerable<Guid> ids)
    {
        var list = ids.Where(x => x != Guid.Empty).Select(x => x.ToString()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return list.Count == 0 ? null : string.Join(",", list);
    }

    /// <summary>
    /// Proyección en memoria del join ventas–primera cuota para reglas Internacional y filtrado por gerente.
    /// </summary>
    /// <param name="IdVentas">Identificador de la venta.</param>
    /// <param name="IdVendedor">Vendedor de la venta.</param>
    /// <param name="IdPlan">Plan de la venta.</param>
    /// <param name="IdLugar">Lugar de la venta.</param>
    /// <param name="FechaVenta">Fecha de la venta.</param>
    /// <param name="CmpFechaPagada">Fecha de primera cuota pagada, si aplica.</param>
    /// <param name="EsUpgrade">Indica venta hija (<c>IdVentasPadre</c> no nulo en <c>Ventas.Ventas</c>).</param>
    private sealed record FilaVentaInternacionalJoin(
        Guid IdVentas,
        Guid IdVendedor,
        int IdPlan,
        int IdGrupoProducto,
        int IdProducto,
        Guid IdLugar,
        DateTime FechaVenta,
        DateTime? CmpFechaPagada,
        bool EsUpgrade);

    /// <summary>
    /// Agrupa filas del join en ventas ganadas en el rango <c>[fechaInicio, fechaFin)</c> por vendedor y plan, con conteo digitalizado.
    /// </summary>
    /// <param name="filas">Filas ya filtradas (p. ej. por equipo de gerente).</param>
    /// <param name="fechaInicio">Inicio del período del informe.</param>
    /// <param name="fechaFin">Fin exclusivo del período.</param>
    /// <param name="hashSetDigitalizadas">Ventas marcadas como digitalizadas.</param>
    /// <returns>Lista de tuplas con cantidades y lugares distintos por vendedor-plan.</returns>
    private static List<(Guid IdVendedor, int IdPlan, int CantVentas, int CantVentasDig, int CantUpg, int CantUpgDig, List<Guid> IdLugares)>
        ConstruirVentasGanadasInternacionalDesdeFilas(
            IEnumerable<FilaVentaInternacionalJoin> filas,
            DateTime fechaInicio,
            DateTime fechaFin,
            HashSet<Guid> hashSetDigitalizadas)
    {
        return filas
            .Where(r => r.FechaVenta >= fechaInicio && r.FechaVenta < fechaFin)
            .GroupBy(r => r.IdVentas)
            .Select(g => g.First())
            .GroupBy(r => new { r.IdVendedor, r.IdPlan })
            .Select(g => (
                g.Key.IdVendedor,
                g.Key.IdPlan,
                CantVentas: g.Count(x => !x.EsUpgrade),
                CantVentasDig: g.Count(x => !x.EsUpgrade && hashSetDigitalizadas.Contains(x.IdVentas)),
                CantUpg: g.Count(x => x.EsUpgrade),
                CantUpgDig: g.Count(x => x.EsUpgrade && hashSetDigitalizadas.Contains(x.IdVentas)),
                IdLugares: g.Select(x => x.IdLugar).Distinct().ToList()))
            .ToList();
    }

    /// <summary>
    /// Ventas con fecha anterior al período pero primera cuota pagada dentro del rango; agrupadas por vendedor y plan.
    /// </summary>
    /// <param name="filas">Filas del join internacional.</param>
    /// <param name="fechaInicio">Inicio del período del informe.</param>
    /// <param name="fechaFin">Fin exclusivo del período.</param>
    /// <param name="hashSetDigitalizadas">Ventas digitalizadas.</param>
    /// <returns>Conteos y lugares por vendedor-plan para la métrica de cobros aplazados.</returns>
    private static List<(Guid IdVendedor, int IdPlan, int CantVentas, int CantVentasDig, int CantUpg, int CantUpgDig, List<Guid> IdLugares)>
        ConstruirVentasCobradasAntInternacionalDesdeFilas(
            IEnumerable<FilaVentaInternacionalJoin> filas,
            DateTime fechaInicio,
            DateTime fechaFin,
            HashSet<Guid> hashSetDigitalizadas)
    {
        return filas
            .Where(r => r.FechaVenta < fechaInicio && r.CmpFechaPagada != null && r.CmpFechaPagada >= fechaInicio && r.CmpFechaPagada < fechaFin)
            .GroupBy(r => r.IdVentas)
            .Select(g => g.First())
            .GroupBy(r => new { r.IdVendedor, r.IdPlan })
            .Select(g => (
                g.Key.IdVendedor,
                g.Key.IdPlan,
                CantVentas: g.Count(x => !x.EsUpgrade),
                CantVentasDig: g.Count(x => !x.EsUpgrade && hashSetDigitalizadas.Contains(x.IdVentas)),
                CantUpg: g.Count(x => x.EsUpgrade),
                CantUpgDig: g.Count(x => x.EsUpgrade && hashSetDigitalizadas.Contains(x.IdVentas)),
                IdLugares: g.Select(x => x.IdLugar).Distinct().ToList()))
            .ToList();
    }

    /// <summary>
    /// Como <see cref="ConstruirVentasGanadasInternacionalDesdeFilas"/> restringido al mes calendario de <c>FechaVenta</c>.
    /// </summary>
    private static List<(Guid IdVendedor, int IdPlan, int CantVentas, int CantVentasDig, int CantUpg, int CantUpgDig, List<Guid> IdLugares)>
        ConstruirVentasGanadasInternacionalDesdeFilasEnMesCalendario(
            IEnumerable<FilaVentaInternacionalJoin> filas,
            DateTime fechaInicio,
            DateTime fechaFin,
            int anio,
            int mes,
            HashSet<Guid> hashSetDigitalizadas)
    {
        return filas
            .Where(r => r.FechaVenta >= fechaInicio && r.FechaVenta < fechaFin)
            .Where(r => r.FechaVenta.Year == anio && r.FechaVenta.Month == mes)
            .GroupBy(r => r.IdVentas)
            .Select(g => g.First())
            .GroupBy(r => new { r.IdVendedor, r.IdPlan })
            .Select(g => (
                g.Key.IdVendedor,
                g.Key.IdPlan,
                CantVentas: g.Count(x => !x.EsUpgrade),
                CantVentasDig: g.Count(x => !x.EsUpgrade && hashSetDigitalizadas.Contains(x.IdVentas)),
                CantUpg: g.Count(x => x.EsUpgrade),
                CantUpgDig: g.Count(x => x.EsUpgrade && hashSetDigitalizadas.Contains(x.IdVentas)),
                IdLugares: g.Select(x => x.IdLugar).Distinct().ToList()))
            .ToList();
    }

    /// <summary>
    /// Como <see cref="ConstruirVentasCobradasAntInternacionalDesdeFilas"/> restringido al mes calendario de <c>CmpFechaPagada</c>.
    /// </summary>
    private static List<(Guid IdVendedor, int IdPlan, int CantVentas, int CantVentasDig, int CantUpg, int CantUpgDig, List<Guid> IdLugares)>
        ConstruirVentasCobradasAntInternacionalDesdeFilasEnMesCalendario(
            IEnumerable<FilaVentaInternacionalJoin> filas,
            DateTime fechaInicio,
            DateTime fechaFin,
            int anio,
            int mes,
            HashSet<Guid> hashSetDigitalizadas)
    {
        return filas
            .Where(r => r.FechaVenta < fechaInicio && r.CmpFechaPagada != null && r.CmpFechaPagada >= fechaInicio && r.CmpFechaPagada < fechaFin)
            .Where(r => r.CmpFechaPagada!.Value.Year == anio && r.CmpFechaPagada.Value.Month == mes)
            .GroupBy(r => r.IdVentas)
            .Select(g => g.First())
            .GroupBy(r => new { r.IdVendedor, r.IdPlan })
            .Select(g => (
                g.Key.IdVendedor,
                g.Key.IdPlan,
                CantVentas: g.Count(x => !x.EsUpgrade),
                CantVentasDig: g.Count(x => !x.EsUpgrade && hashSetDigitalizadas.Contains(x.IdVentas)),
                CantUpg: g.Count(x => x.EsUpgrade),
                CantUpgDig: g.Count(x => x.EsUpgrade && hashSetDigitalizadas.Contains(x.IdVentas)),
                IdLugares: g.Select(x => x.IdLugar).Distinct().ToList()))
            .ToList();
    }

    /// <summary>
    /// Igual que <see cref="ConstruirVentasGanadasInternacionalDesdeFilas"/> pero sin agregar lista de lugares (detalle por plan).
    /// </summary>
    /// <param name="filas">Filas del join.</param>
    /// <param name="fechaInicio">Inicio del período.</param>
    /// <param name="fechaFin">Fin exclusivo del período.</param>
    /// <param name="hashSetDigitalizadas">Ventas digitalizadas.</param>
    /// <returns>Tuplas vendedor-plan con conteos venta vs upgrade y digitalizadas.</returns>
    private static List<(Guid IdVendedor, int IdPlan, int IdGrupoProducto, int IdProducto, int CantVentas, int CantVentasDig, int CantUpg, int CantUpgDig)>
        ConstruirVentasGanadasPorPlanDesdeFilas(
            IEnumerable<FilaVentaInternacionalJoin> filas,
            DateTime fechaInicio,
            DateTime fechaFin,
            HashSet<Guid> hashSetDigitalizadas)
    {
        return filas
            .Where(r => r.FechaVenta >= fechaInicio && r.FechaVenta < fechaFin)
            .GroupBy(r => r.IdVentas)
            .Select(g => g.First())
            .GroupBy(r => new { r.IdVendedor, r.IdPlan })
            .Select(g => (
                g.Key.IdVendedor,
                g.Key.IdPlan,
                IdGrupoProducto: g.First().IdGrupoProducto,
                IdProducto: g.First().IdProducto,
                CantVentas: g.Count(x => !x.EsUpgrade),
                CantVentasDig: g.Count(x => !x.EsUpgrade && hashSetDigitalizadas.Contains(x.IdVentas)),
                CantUpg: g.Count(x => x.EsUpgrade),
                CantUpgDig: g.Count(x => x.EsUpgrade && hashSetDigitalizadas.Contains(x.IdVentas))))
            .ToList();
    }

    /// <summary>
    /// Igual que <see cref="ConstruirVentasCobradasAntInternacionalDesdeFilas"/> sin lista de lugares (detalle por plan).
    /// </summary>
    /// <param name="filas">Filas del join.</param>
    /// <param name="fechaInicio">Inicio del período.</param>
    /// <param name="fechaFin">Fin exclusivo del período.</param>
    /// <param name="hashSetDigitalizadas">Ventas digitalizadas.</param>
    /// <returns>Tuplas vendedor-plan con cantidades cobradas en período por venta antigua.</returns>
    private static List<(Guid IdVendedor, int IdPlan, int IdGrupoProducto, int IdProducto, int CantVentas, int CantVentasDig, int CantUpg, int CantUpgDig)>
        ConstruirVentasCobradasAntPorPlanDesdeFilas(
            IEnumerable<FilaVentaInternacionalJoin> filas,
            DateTime fechaInicio,
            DateTime fechaFin,
            HashSet<Guid> hashSetDigitalizadas)
    {
        return filas
            .Where(r => r.FechaVenta < fechaInicio && r.CmpFechaPagada != null && r.CmpFechaPagada >= fechaInicio && r.CmpFechaPagada < fechaFin)
            .GroupBy(r => r.IdVentas)
            .Select(g => g.First())
            .GroupBy(r => new { r.IdVendedor, r.IdPlan })
            .Select(g => (
                g.Key.IdVendedor,
                g.Key.IdPlan,
                IdGrupoProducto: g.First().IdGrupoProducto,
                IdProducto: g.First().IdProducto,
                CantVentas: g.Count(x => !x.EsUpgrade),
                CantVentasDig: g.Count(x => !x.EsUpgrade && hashSetDigitalizadas.Contains(x.IdVentas)),
                CantUpg: g.Count(x => x.EsUpgrade),
                CantUpgDig: g.Count(x => x.EsUpgrade && hashSetDigitalizadas.Contains(x.IdVentas))))
            .ToList();
    }
}
