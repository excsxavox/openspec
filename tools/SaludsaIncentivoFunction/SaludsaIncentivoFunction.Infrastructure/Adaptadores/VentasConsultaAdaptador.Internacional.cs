using Microsoft.EntityFrameworkCore;
using SaludSa.IncentivoFunction.Domain.Entidades;
using SaludSa.IncentivoFunction.Infrastructure.DbContext;
using SaludSa.IncentivoFunction.Infrastructure.Entidades;

namespace SaludSa.IncentivoFunction.Infrastructure.Adaptadores;

public partial class VentasConsultaAdaptador
{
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

        var joinQuery = queryBase
            .Join(
                context.TempHisCubPrimerCuota,
                v => (int)v.IdContratoAffinity!.Value,
                c => c.IdClientePlanProducto,
                (v, c) => new { v.IdVentas, v.IdVendedor, v.IdPlan, v.IdLugar, v.FechaVenta, c.CmpFechaPagada })
            .Where(x =>
                (x.FechaVenta >= fechaInicio && x.FechaVenta < fechaFin) ||
                (x.FechaVenta < fechaInicio && x.CmpFechaPagada != null && x.CmpFechaPagada >= fechaInicio && x.CmpFechaPagada < fechaFin));

        var datos = await joinQuery.ToListAsync(cancellationToken);

        var hashSetDigitalizadas = await ObtenerIdVentasDigitalizadasSetAsync(
            context,
            datos.Select(x => x.IdVentas).Distinct().ToList(),
            cancellationToken);

        var puntosPorIdPlan = ConstruirPuntosPorIdPlan(filtro.Parametros);

        var idsGerentesInforme = idsGerentesInformePrecheck;
        var esGerente = esGerenteInforme;

        if (esGerente)
        {
            var filas = datos
                .Select(r => new FilaVentaInternacionalJoin(
                    r.IdVentas,
                    r.IdVendedor,
                    r.IdPlan,
                    r.IdLugar,
                    r.FechaVenta!.Value,
                    r.CmpFechaPagada))
                .ToList();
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
                var puntosGanadosPorVendedorG = AgregarPuntosDetalleInternacional(ventasGanadasG, puntosPorIdPlan);
                var puntosCobradosAntPorVendedorG = AgregarPuntosDetalleInternacional(ventasCobradasAntG, puntosPorIdPlan);
                var filtroGerente = VentasConsultaAdaptadorZonificacion.ConstruirFiltroGerenteDesdeZonificacion(
                    zonas, filtro, idGerente);
                resultadoGerentes.AddRange(ConstruirResultadoDetalleInternacionalPorGerente(
                    new[] { filtroGerente },
                    puntosGanadosPorVendedorG,
                    puntosCobradosAntPorVendedorG));
            }

            var listaG = resultadoGerentes.OrderBy(r => r.IdVendedor).ToList();
            return RellenarIdPerfilDetalleInternacionalDesdeZonificacion(
                listaG, zonas, filtro.IdCompania, fechaInicio, fechaFin);
        }

        var ventasGanadas = datos
            .Where(r => r.FechaVenta >= fechaInicio && r.FechaVenta < fechaFin)
            .GroupBy(r => r.IdVentas)
            .Select(g => g.First())
            .GroupBy(r => new { r.IdVendedor, r.IdPlan })
            .Select(g => (
                g.Key.IdVendedor,
                g.Key.IdPlan,
                Cantidad: g.Count(),
                CantidadDigitalizadas: g.Count(x => hashSetDigitalizadas.Contains(x.IdVentas)),
                IdLugares: g.Select(x => x.IdLugar).Distinct().ToList()))
            .ToList();

        var ventasCobradasAnt = datos
            .Where(r => r.FechaVenta < fechaInicio && r.CmpFechaPagada != null && r.CmpFechaPagada >= fechaInicio && r.CmpFechaPagada < fechaFin)
            .GroupBy(r => r.IdVentas)
            .Select(g => g.First())
            .GroupBy(r => new { r.IdVendedor, r.IdPlan })
            .Select(g => (
                g.Key.IdVendedor,
                g.Key.IdPlan,
                Cantidad: g.Count(),
                CantidadDigitalizadas: g.Count(x => hashSetDigitalizadas.Contains(x.IdVentas)),
                IdLugares: g.Select(x => x.IdLugar).Distinct().ToList()))
            .ToList();

        var puntosGanadosPorVendedor = AgregarPuntosDetalleInternacional(ventasGanadas, puntosPorIdPlan);
        var puntosCobradosAntPorVendedor = AgregarPuntosDetalleInternacional(ventasCobradasAnt, puntosPorIdPlan);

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
                && (idsVendedoresSet == null || idsVendedoresSet.Contains(v.IdVendedor))
                && (filtro.IdsLugares == null || filtro.IdsLugares.Count == 0 || filtro.IdsLugares.Contains(v.IdLugar)));

        var joinQuery = queryBase
            .Join(
                context.TempHisCubPrimerCuota,
                v => (int)v.IdContratoAffinity!.Value,
                c => c.IdClientePlanProducto,
                (v, c) => new { v.IdVentas, v.IdVendedor, v.IdPlan, v.IdLugar, v.FechaVenta, c.CmpFechaPagada })
            .Where(x =>
                (x.FechaVenta >= fechaInicio && x.FechaVenta < fechaFin) ||
                (x.FechaVenta < fechaInicio && x.CmpFechaPagada != null && x.CmpFechaPagada >= fechaInicio && x.CmpFechaPagada < fechaFin));

        var datos = await joinQuery.ToListAsync(cancellationToken);
        var hashSetDigitalizadas = await ObtenerIdVentasDigitalizadasSetAsync(
            context,
            datos.Select(x => x.IdVentas).Distinct().ToList(),
            cancellationToken);
        var puntosPorIdPlan = ConstruirPuntosPorIdPlan(filtro.Parametros);

        if (esGerenteInformePorPlan)
        {
            var filas = datos
                .Select(r => new FilaVentaInternacionalJoin(
                    r.IdVentas,
                    r.IdVendedor,
                    r.IdPlan,
                    r.IdLugar,
                    r.FechaVenta!.Value,
                    r.CmpFechaPagada))
                .ToList();
            var resultadoGerentes = new List<DetalleIncentivosInternacionalPorPlanInfo>();
            foreach (var idGerente in idsGerentesInformePorPlan)
            {
                if (idGerente == Guid.Empty)
                    continue;
                var datosG = filas.Where(r =>
                    VentasConsultaAdaptadorZonificacion.IncluyeVentaParaGerenteInternacional(
                        zonas, filtro.IdCompania, idGerente, r.IdVendedor, r.IdLugar, r.FechaVenta)).ToList();
                var ventasGanadasG = ConstruirVentasGanadasPorPlanDesdeFilas(datosG, fechaInicio, fechaFin, hashSetDigitalizadas);
                var ventasCobradasAntG = ConstruirVentasCobradasAntPorPlanDesdeFilas(
                    datosG, fechaInicio, fechaFin, hashSetDigitalizadas);
                var porVendedorPlanG = ConstruirDetallePorPlanDesdeVentas(ventasGanadasG, ventasCobradasAntG, puntosPorIdPlan);
                var filtroGerente = VentasConsultaAdaptadorZonificacion.ConstruirFiltroGerenteDesdeZonificacion(
                    zonas, filtro, idGerente);
                resultadoGerentes.AddRange(ConstruirDetallePorPlanPorGerente(new[] { filtroGerente }, porVendedorPlanG));
            }

            return resultadoGerentes.OrderBy(r => r.IdVendedor).ThenBy(r => r.IdPlan).ToList();
        }

        var ventasGanadas = datos
            .Where(r => r.FechaVenta >= fechaInicio && r.FechaVenta < fechaFin)
            .GroupBy(r => r.IdVentas)
            .Select(g => g.First())
            .GroupBy(r => new { r.IdVendedor, r.IdPlan })
            .Select(g => (
                g.Key.IdVendedor,
                g.Key.IdPlan,
                Cantidad: g.Count(),
                CantidadDigitalizadas: g.Count(x => hashSetDigitalizadas.Contains(x.IdVentas))))
            .ToList();

        var ventasCobradasAnt = datos
            .Where(r => r.FechaVenta < fechaInicio && r.CmpFechaPagada != null && r.CmpFechaPagada >= fechaInicio && r.CmpFechaPagada < fechaFin)
            .GroupBy(r => r.IdVentas)
            .Select(g => g.First())
            .GroupBy(r => new { r.IdVendedor, r.IdPlan })
            .Select(g => (
                g.Key.IdVendedor,
                g.Key.IdPlan,
                Cantidad: g.Count(),
                CantidadDigitalizadas: g.Count(x => hashSetDigitalizadas.Contains(x.IdVentas))))
            .ToList();

        var porVendedorPlan = ConstruirDetallePorPlanDesdeVentas(ventasGanadas, ventasCobradasAnt, puntosPorIdPlan);

        return porVendedorPlan.OrderBy(r => r.IdVendedor).ThenBy(r => r.IdPlan).ToList();
    }

    /// <summary>
    /// Une ventas ganadas en el período y cobradas en meses anteriores por vendedor y plan, aplicando puntos por plan.
    /// </summary>
    /// <param name="ventasGanadas">Conteos del mes actual por vendedor y plan (total y digitalizadas).</param>
    /// <param name="ventasCobradasAnt">Conteos cobrados en el período pero con venta anterior por vendedor y plan.</param>
    /// <param name="puntosPorIdPlan">Puntos por identificador de plan.</param>
    /// <returns>Lista de <see cref="DetalleIncentivosInternacionalPorPlanInfo"/> por cada par vendedor-plan presente en cualquiera de las dos listas.</returns>
    private static List<DetalleIncentivosInternacionalPorPlanInfo> ConstruirDetallePorPlanDesdeVentas(
        List<(Guid IdVendedor, int IdPlan, int Cantidad, int CantidadDigitalizadas)> ventasGanadas,
        List<(Guid IdVendedor, int IdPlan, int Cantidad, int CantidadDigitalizadas)> ventasCobradasAnt,
        IReadOnlyDictionary<int, int> puntosPorIdPlan)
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
            var cantGanadas = ganadas.IdVendedor != default ? ganadas.Cantidad : 0;
            var cantGanadasDig = ganadas.IdVendedor != default ? ganadas.CantidadDigitalizadas : 0;
            var cantCobradasAnt = cobradasAnt.IdVendedor != default ? cobradasAnt.Cantidad : 0;
            var cantCobradasAntDig = cobradasAnt.IdVendedor != default ? cobradasAnt.CantidadDigitalizadas : 0;
            var puntos = puntosPorIdPlan.TryGetValue(key.IdPlan, out var p) ? p : 0;
            var puntosVentas = (cantGanadas + cantCobradasAnt) * puntos;
            var puntosDigitalizadosPlan = (cantGanadasDig + cantCobradasAntDig) * puntos;
            return new DetalleIncentivosInternacionalPorPlanInfo
            {
                IdVendedor = key.IdVendedor,
                IdPlan = key.IdPlan,
                VentasMesActualCobradas = cantGanadas,
                VentasMesesAnterioresCobradas = cantCobradasAnt,
                VentasCobradasDigitalizadas = cantGanadasDig + cantCobradasAntDig,
                PuntosGanadosVentas = puntosVentas,
                PuntosGanadosUpgrades = 0,
                PuntosGanadosPlan = puntosVentas,
                TotalPuntosDigitalizadosPlan = puntosDigitalizadosPlan
            };
        }).ToList();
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
                var sumaPuntosAsesores = asesores.Where(porVendedorPlanDict.ContainsKey).Sum(idV =>
                    porVendedorPlanDict[idV].TryGetValue(idPlan, out var r) ? r.PuntosGanadosPlan : 0);
                var sumaPuntosDigAsesores = asesores.Where(porVendedorPlanDict.ContainsKey).Sum(idV =>
                    porVendedorPlanDict[idV].TryGetValue(idPlan, out var r) ? r.TotalPuntosDigitalizadosPlan : 0);

                var ventasMesActualGerente = dictGerente != null && dictGerente.TryGetValue(idPlan, out var rg) ? rg.VentasMesActualCobradas : 0;
                var ventasMesesAntGerente = dictGerente != null && dictGerente.TryGetValue(idPlan, out var rg2) ? rg2.VentasMesesAnterioresCobradas : 0;
                var digitalizadasGerente = dictGerente != null && dictGerente.TryGetValue(idPlan, out var rg3) ? rg3.VentasCobradasDigitalizadas : 0;
                var puntosGerente = dictGerente != null && dictGerente.TryGetValue(idPlan, out var rg4) ? rg4.PuntosGanadosPlan : 0;
                var puntosDigGerente = dictGerente != null && dictGerente.TryGetValue(idPlan, out var rg5) ? rg5.TotalPuntosDigitalizadosPlan : 0;

                var ventasMesActual = (nAsesores > 0 ? sumaVentasMesActualAsesores / nAsesores : 0) + ventasMesActualGerente;
                var ventasMesesAnt = (nAsesores > 0 ? sumaVentasMesesAntAsesores / nAsesores : 0) + ventasMesesAntGerente;
                var digitalizadas = (nAsesores > 0 ? sumaDigitalizadasAsesores / nAsesores : 0) + digitalizadasGerente;
                var puntosPlan = (nAsesores > 0 ? sumaPuntosAsesores / nAsesores : 0) + puntosGerente;
                var puntosDigPlan = (nAsesores > 0 ? sumaPuntosDigAsesores / nAsesores : 0) + puntosDigGerente;

                return new DetalleIncentivosInternacionalPorPlanInfo
                {
                    IdVendedor = g.IdGerente,
                    IdPlan = idPlan,
                    VentasMesActualCobradas = ventasMesActual,
                    VentasMesesAnterioresCobradas = ventasMesesAnt,
                    VentasCobradasDigitalizadas = digitalizadas,
                    PuntosGanadosVentas = puntosPlan,
                    PuntosGanadosUpgrades = 0,
                    PuntosGanadosPlan = puntosPlan,
                    TotalPuntosDigitalizadosPlan = puntosDigPlan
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
    /// Multiplica cantidades por puntos del plan y agrupa por vendedor sumando puntos normales, digitalizados y lugares distintos.
    /// </summary>
    /// <param name="porVendedorPlan">Filas con conteos por vendedor, plan y lista de lugares.</param>
    /// <param name="puntosPorIdPlan">Puntos unitarios por <c>IdPlan</c>.</param>
    /// <returns>Diccionario por vendedor con tuplas de puntos y lista de lugares únicos.</returns>
    private static Dictionary<Guid, (int Puntos, int PuntosDigitalizados, List<Guid> IdLugares)> AgregarPuntosDetalleInternacional(
        List<(Guid IdVendedor, int IdPlan, int Cantidad, int CantidadDigitalizadas, List<Guid> IdLugares)> porVendedorPlan,
        IReadOnlyDictionary<int, int> puntosPorIdPlan)
    {
        var conPuntos = porVendedorPlan
            .Select(r =>
            {
                var puntos = puntosPorIdPlan.TryGetValue(r.IdPlan, out var p) ? p : 0;
                return new
                {
                    r.IdVendedor,
                    Puntos = r.Cantidad * puntos,
                    PuntosDigitalizados = r.CantidadDigitalizadas * puntos,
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
    private sealed record FilaVentaInternacionalJoin(
        Guid IdVentas,
        Guid IdVendedor,
        int IdPlan,
        Guid IdLugar,
        DateTime FechaVenta,
        DateTime? CmpFechaPagada);

    /// <summary>
    /// Agrupa filas del join en ventas ganadas en el rango <c>[fechaInicio, fechaFin)</c> por vendedor y plan, con conteo digitalizado.
    /// </summary>
    /// <param name="filas">Filas ya filtradas (p. ej. por equipo de gerente).</param>
    /// <param name="fechaInicio">Inicio del período del informe.</param>
    /// <param name="fechaFin">Fin exclusivo del período.</param>
    /// <param name="hashSetDigitalizadas">Ventas marcadas como digitalizadas.</param>
    /// <returns>Lista de tuplas con cantidades y lugares distintos por vendedor-plan.</returns>
    private static List<(Guid IdVendedor, int IdPlan, int Cantidad, int CantidadDigitalizadas, List<Guid> IdLugares)>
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
                Cantidad: g.Count(),
                CantidadDigitalizadas: g.Count(x => hashSetDigitalizadas.Contains(x.IdVentas)),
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
    private static List<(Guid IdVendedor, int IdPlan, int Cantidad, int CantidadDigitalizadas, List<Guid> IdLugares)>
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
                Cantidad: g.Count(),
                CantidadDigitalizadas: g.Count(x => hashSetDigitalizadas.Contains(x.IdVentas)),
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
    /// <returns>Tuplas vendedor-plan con cantidad total y digitalizada.</returns>
    private static List<(Guid IdVendedor, int IdPlan, int Cantidad, int CantidadDigitalizadas)>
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
                Cantidad: g.Count(),
                CantidadDigitalizadas: g.Count(x => hashSetDigitalizadas.Contains(x.IdVentas))))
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
    private static List<(Guid IdVendedor, int IdPlan, int Cantidad, int CantidadDigitalizadas)>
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
                Cantidad: g.Count(),
                CantidadDigitalizadas: g.Count(x => hashSetDigitalizadas.Contains(x.IdVentas))))
            .ToList();
    }
}
