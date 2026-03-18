using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.IncentivoFunction.Domain.Entidades;
using SaludSa.IncentivoFunction.Domain.Puertos;
using SaludSa.IncentivoFunction.Infrastructure.DbContext;
using SaludSa.IncentivoFunction.Infrastructure.Entidades;

namespace SaludSa.IncentivoFunction.Infrastructure.Adaptadores;

/// <summary>
/// Adaptador que consulta ventas con EF: agrupación granular (año, mes, vendedor, plan, grupo, producto) en memoria,
/// aplica factor por IdPlan desde parametros (Parametro = IdPlan, Valor = multiplicador) y agrupa final por año, mes, vendedor.
/// </summary>
public class VentasConsultaAdaptador : IVentasConsultaPort
{
    private const string CodigoPerfilGerente = "GERENTE";

    private readonly IServicioKeyVault _servicioKeyVault;
    private readonly string _nombreSecreto;
    private readonly ILoggerPort _loggerPort;

    public VentasConsultaAdaptador(
        IServicioKeyVault servicioKeyVault,
        string nombreSecreto,
        ILoggerPort loggerPort)
    {
        _servicioKeyVault = servicioKeyVault ?? throw new ArgumentNullException(nameof(servicioKeyVault));
        _nombreSecreto = nombreSecreto ?? throw new ArgumentNullException(nameof(nombreSecreto));
        _loggerPort = loggerPort ?? throw new ArgumentNullException(nameof(loggerPort));
    }

    public async Task<IEnumerable<VentaResumenInfo>> ConsultarResumenAsync(
        FiltroVentasResumen filtro,
        CancellationToken   cancellationToken = default)
    {
        var cadenaConexion = await _servicioKeyVault.ObtenerSecretoAsync(_nombreSecreto);
        var dbOptions = new DbContextOptionsBuilder<VentasConsultaDbContext>()
            .UseSqlServer(cadenaConexion)
            .Options;

        await using var context = new VentasConsultaDbContext(dbOptions);

        // Filtro por vendedor: WHERE IdVendedor IN (IdsVendedores) si la lista tiene elementos
        var idsVendedoresSet = filtro.IdsVendedores != null && filtro.IdsVendedores.Count > 0
            ? filtro.IdsVendedores.ToHashSet()
            : null;

        // Consulta EF: solo columnas necesarias; agrupación granular y STRING_AGG equivalente en memoria
        var query = context.Ventas.AsNoTracking()
            .Where(v => v.IdCompania == filtro.IdCompania
                && v.Activo
                && v.FechaVenta.HasValue
                && v.FechaVenta.Value >= filtro.FechaInicio
                && v.FechaVenta.Value < filtro.FechaFin
                && (idsVendedoresSet == null || idsVendedoresSet.Contains(v.IdVendedor))
                && (filtro.IdsLugares == null || filtro.IdsLugares.Count == 0 || filtro.IdsLugares.Contains(v.IdLugar)))
            .Select(v => new
            {
                Anio = v.FechaVenta!.Value.Year,
                Mes = v.FechaVenta!.Value.Month,
                v.IdVendedor,
                v.IdPlan,
                v.IdGrupoProducto,
                v.IdProducto,
                v.IdLugar
            });

        var datos = await query.ToListAsync(cancellationToken);

        // Primera agrupación en memoria: por Anio, Mes, IdVendedor, IdPlan, IdGrupoProducto, IdProducto
        var granular = datos
            .GroupBy(x => new { x.Anio, x.Mes, x.IdVendedor, x.IdPlan, x.IdGrupoProducto, x.IdProducto })
            .Select(g => new VentaResumenGranularRow
            {
                Anio = g.Key.Anio,
                Mes = g.Key.Mes,
                IdVendedor = g.Key.IdVendedor,
                IdPlan = g.Key.IdPlan,
                IdGrupoProducto = g.Key.IdGrupoProducto,
                IdProducto = g.Key.IdProducto,
                Ventas = g.Count(),
                IdLugaresAgg = string.Join(",", g.Select(r => r.IdLugar).Distinct())
            })
            .ToList();

        // Factor por IdPlan: parametros con Parametro = IdPlan (string), Valor = multiplicador
        var factorPorIdPlan = ConstruirFactorPorIdPlan(filtro.Parametros);

        // Segunda agrupación: por Anio, Mes, IdVendedor → TotalVentas = SUM(Ventas * factor), IdLugaresConcatenados
        var resultado = AgruparPorVendedorMesAnio(granular, factorPorIdPlan);

        return resultado;
    }

    /// <inheritdoc />
    public async Task<IEnumerable<VentaResumenHunterInfo>> ConsultarResumenHunterAsync(
        FiltroVentasResumen filtro,
        CancellationToken   cancellationToken = default)
    {
        var cadenaConexion = await _servicioKeyVault.ObtenerSecretoAsync(_nombreSecreto);
        var dbOptions = new DbContextOptionsBuilder<VentasConsultaDbContext>()
            .UseSqlServer(cadenaConexion)
            .Options;

        await using var context = new VentasConsultaDbContext(dbOptions);

        var idsVendedoresSet = filtro.IdsVendedores != null && filtro.IdsVendedores.Count > 0
            ? filtro.IdsVendedores.ToHashSet()
            : null;

        var query = context.Ventas.AsNoTracking()
            .Where(v => v.IdCompania == filtro.IdCompania
                && v.Activo
                && v.FechaVenta.HasValue
                && v.FechaVenta.Value >= filtro.FechaInicio
                && v.FechaVenta.Value < filtro.FechaFin
                && (idsVendedoresSet == null || idsVendedoresSet.Contains(v.IdVendedor))
                && (filtro.IdsLugares == null || filtro.IdsLugares.Count == 0 || filtro.IdsLugares.Contains(v.IdLugar)))
            .Select(v => new { v.IdVendedor, v.IdPlan });

        var datos = await query.ToListAsync(cancellationToken);

        var (idPlanTitularSolo, idPlanTitularFamilia) = ObtenerIdPlanesHunter(filtro.Parametros);

        var porVendedorPlan = datos
            .GroupBy(x => new { x.IdVendedor, x.IdPlan })
            .Select(g => new { g.Key.IdVendedor, g.Key.IdPlan, Cantidad = g.Count() })
            .ToList();

        var resultado = porVendedorPlan
            .GroupBy(x => x.IdVendedor)
            .Select(g =>
            {
                var ventasTitularSolo = g.Where(x => x.IdPlan == idPlanTitularSolo).Sum(x => x.Cantidad);
                var ventasTitularFamilia = g.Where(x => x.IdPlan == idPlanTitularFamilia).Sum(x => x.Cantidad);
                var totalVentas = g.Sum(x => x.Cantidad);
                return new VentaResumenHunterInfo
                {
                    IdVendedor = g.Key,
                    VentasTitularSolo = ventasTitularSolo,
                    VentasTitularFamilia = ventasTitularFamilia,
                    TotalVentas = totalVentas
                };
            })
            .OrderBy(r => r.IdVendedor)
            .ToList();

        return resultado;
    }

    /// <inheritdoc />
    public async Task<IEnumerable<DetalleIncentivosHunterInfo>> ConsultarDetalleHunterAsync(
        FiltroVentasResumen filtro,
        CancellationToken cancellationToken = default)
    {
        var cadenaConexion = await _servicioKeyVault.ObtenerSecretoAsync(_nombreSecreto);
        var dbOptions = new DbContextOptionsBuilder<VentasConsultaDbContext>()
            .UseSqlServer(cadenaConexion)
            .Options;

        await using var context = new VentasConsultaDbContext(dbOptions);

        var idsVendedoresSet = filtro.IdsVendedores != null && filtro.IdsVendedores.Count > 0
            ? filtro.IdsVendedores.ToHashSet()
            : null;

        var query = context.Ventas.AsNoTracking()
            .Where(v => v.IdCompania == filtro.IdCompania
                && v.Activo
                && v.FechaVenta.HasValue
                && v.FechaVenta.Value >= filtro.FechaInicio
                && v.FechaVenta.Value < filtro.FechaFin
                && (idsVendedoresSet == null || idsVendedoresSet.Contains(v.IdVendedor))
                && (filtro.IdsLugares == null || filtro.IdsLugares.Count == 0 || filtro.IdsLugares.Contains(v.IdLugar)))
            .Select(v => new { v.IdVendedor, v.IdPlan });

        var datos = await query.ToListAsync(cancellationToken);

        var (idPlanTitularSolo, idPlanTitularFamilia) = ObtenerIdPlanesHunter(filtro.Parametros);

        var porVendedorPlan = datos
            .GroupBy(x => new { x.IdVendedor, x.IdPlan })
            .Select(g => new { g.Key.IdVendedor, g.Key.IdPlan, Cantidad = g.Count() })
            .ToList();

        var ventasPorVendedor = porVendedorPlan
            .GroupBy(x => x.IdVendedor)
            .ToDictionary(
                g => g.Key,
                g => (
                    VentasTitularSolo: g.Where(x => x.IdPlan == idPlanTitularSolo).Sum(x => x.Cantidad),
                    VentasTitularFamilia: g.Where(x => x.IdPlan == idPlanTitularFamilia).Sum(x => x.Cantidad),
                    TotalVentas: g.Sum(x => x.Cantidad)));

        var esGerente = string.Equals(filtro.CodigoPerfil, CodigoPerfilGerente, StringComparison.OrdinalIgnoreCase);
        var tieneGerentesVendedores = filtro.GerentesVendedores != null && filtro.GerentesVendedores.Count > 0;

        if (esGerente && tieneGerentesVendedores)
            return ConstruirDetallePorGerente(filtro.GerentesVendedores!, ventasPorVendedor);

        return ConstruirDetallePorVendedor(ventasPorVendedor);
    }

    /// <summary>
    /// Construye la lista de detalle Hunter por gerente: suma ventas de sus vendedores y asigna número de vendedores.
    /// </summary>
    private static List<DetalleIncentivosHunterInfo> ConstruirDetallePorGerente(
        IEnumerable<GerenteVendedoresFiltro> gerentesVendedores,
        Dictionary<Guid, (int VentasTitularSolo, int VentasTitularFamilia, int TotalVentas)> ventasPorVendedor)
    {
        return gerentesVendedores
            .Select(g =>
            {
                var ventasDelGerente = g.Vendedores
                    .Where(ventasPorVendedor.ContainsKey)
                    .Select(idV => ventasPorVendedor[idV]);
                return new DetalleIncentivosHunterInfo
                {
                    IdGerente = g.IdGerente,
                    VentasTitularSolo = ventasDelGerente.Sum(v => v.VentasTitularSolo),
                    VentasTitularFamilia = ventasDelGerente.Sum(v => v.VentasTitularFamilia),
                    TotalVentas = ventasDelGerente.Sum(v => v.TotalVentas),
                    NumeroVendedores = g.Vendedores.Count
                };
            })
            .OrderBy(r => r.IdGerente)
            .ToList();
    }

    /// <summary>
    /// Construye la lista de detalle Hunter por vendedor (ConPresupuesto null hasta F5.1.1).
    /// </summary>
    private static List<DetalleIncentivosHunterInfo> ConstruirDetallePorVendedor(
        Dictionary<Guid, (int VentasTitularSolo, int VentasTitularFamilia, int TotalVentas)> ventasPorVendedor)
    {
        return ventasPorVendedor
            .Select(kv => new DetalleIncentivosHunterInfo
            {
                IdVendedor = kv.Key,
                VentasTitularSolo = kv.Value.VentasTitularSolo,
                VentasTitularFamilia = kv.Value.VentasTitularFamilia,
                TotalVentas = kv.Value.TotalVentas,
                ConPresupuesto = null
            })
            .OrderBy(r => r.IdVendedor)
            .ToList();
    }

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

        var idsVendedoresSet = filtro.IdsVendedores != null && filtro.IdsVendedores.Count > 0
            ? filtro.IdsVendedores.ToHashSet()
            : null;

        // Solo ventas cobradas: join con TEMP_HIS_CUB_PRIMER_CUOTA (IdContratoAffinity = ID_CLIENTE_PLAN_PRODUCTO).
        // Traer filas que aporten a puntos ganados (FechaVenta en período) o a puntos cobrados meses anteriores (CmpFechaPagada en período).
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

        // Puntos ganados: ventas con FechaVenta en [fechaInicio, fechaFin); una vez por IdVentas. Incluye CantidadDigitalizadas.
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

        // Puntos cobrados meses anteriores: ventas con FechaVenta anterior a fechaInicio y CmpFechaPagada en [fechaInicio, fechaFin); una vez por IdVentas.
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

        var esGerenteInternacional = string.Equals(filtro.CodigoPerfil, CodigoPerfilGerente, StringComparison.OrdinalIgnoreCase);
        if (esGerenteInternacional && filtro.GerentesVendedores != null && filtro.GerentesVendedores.Any())
            return ConstruirResultadoDetalleInternacionalPorGerente(filtro.GerentesVendedores, puntosGanadosPorVendedor, puntosCobradosAntPorVendedor);

        return ConstruirResultadoDetalleInternacional(puntosGanadosPorVendedor, puntosCobradosAntPorVendedor);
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

        var idsVendedoresSet = filtro.IdsVendedores != null && filtro.IdsVendedores.Count > 0
            ? filtro.IdsVendedores.ToHashSet()
            : null;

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

        var esGerente = string.Equals(filtro.CodigoPerfil, CodigoPerfilGerente, StringComparison.OrdinalIgnoreCase);
        if (esGerente && filtro.GerentesVendedores != null && filtro.GerentesVendedores.Any())
            return ConstruirDetallePorPlanPorGerente(filtro.GerentesVendedores, porVendedorPlan);

        return porVendedorPlan.OrderBy(r => r.IdVendedor).ThenBy(r => r.IdPlan).ToList();
    }

    /// <summary>
    /// Construye la lista de detalle por (IdVendedor, IdPlan) desde ventas ganadas y cobradas meses anteriores.
    /// </summary>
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
    /// Agrega detalle por plan por gerente: promedio por asesores de la agencia + puntos del gerente por plan (internacional.md 113-117).
    /// </summary>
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
            var nAsesores = asesores.Count > 0 ? asesores.Count : 1;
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

                var ventasMesActual = sumaVentasMesActualAsesores / nAsesores + ventasMesActualGerente;
                var ventasMesesAnt = sumaVentasMesesAntAsesores / nAsesores + ventasMesesAntGerente;
                var digitalizadas = sumaDigitalizadasAsesores / nAsesores + digitalizadasGerente;
                var puntosPlan = sumaPuntosAsesores / nAsesores + puntosGerente;
                var puntosDigPlan = sumaPuntosDigAsesores / nAsesores + puntosDigGerente;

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
    /// Construye el detalle Internacional por gerente de agencia: promedio de puntos de asesores de la agencia (suma/n) más puntos del gerente (internacional.md 113-117).
    /// </summary>
    private static List<DetalleIncentivosInternacionalInfo> ConstruirResultadoDetalleInternacionalPorGerente(
        IEnumerable<GerenteVendedoresFiltro> gerentesVendedores,
        Dictionary<Guid, (int Puntos, int PuntosDigitalizados, List<Guid> IdLugares)> puntosGanadosPorVendedor,
        Dictionary<Guid, (int Puntos, int PuntosDigitalizados, List<Guid> IdLugares)> puntosCobradosAntPorVendedor)
    {
        return gerentesVendedores
            .Select(g =>
            {
                var asesores = g.Vendedores;
                var nAsesores = asesores.Count > 0 ? asesores.Count : 1;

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

                var promedioGanadosAsesores = sumaGanadosAsesores / nAsesores;
                var promedioCobradosAntAsesores = sumaCobradosAntAsesores / nAsesores;
                var promedioGanadosDigitalizadosAsesores = sumaGanadosDigitalizadosAsesores / nAsesores;
                var promedioCobradosAntDigitalizadosAsesores = sumaCobradosAntDigitalizadosAsesores / nAsesores;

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
                    IdLugaresConcatenados = UnirIdLugaresDesdeGuids(idLugaresUnicos)
                };
            })
            .OrderBy(r => r.IdVendedor)
            .ToList();
    }

    /// <summary>
    /// Obtiene el conjunto de IdVentas que tienen al menos un documento con CodigoDigitalizacion no null ni vacío.
    /// </summary>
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
    /// Construye la lista de detalle Internacional por vendedor: combina puntos ganados y cobrados meses anteriores.
    /// </summary>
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
    /// Agrega puntos y puntos digitalizados por vendedor; aplica puntos por plan y agrupa por IdVendedor.
    /// </summary>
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
    /// Construye diccionario IdPlan -> Puntos desde parametros.
    /// La BD devuelve Parametro = plan_id (IdPlan como string) y Valor = puntos; se hace match por Parametro = IdPlan y se suma Valor.
    /// </summary>
    private static IReadOnlyDictionary<int, int> ConstruirPuntosPorIdPlan(IReadOnlyList<ParametroIncentivoFiltro>? parametros)
    {
        var dict = new Dictionary<int, int>();
        if (parametros == null)
            return dict;

        foreach (var p in parametros)
        {
            if (string.IsNullOrWhiteSpace(p.Parametro) || string.IsNullOrWhiteSpace(p.Valor))
                continue;
            if (!int.TryParse(p.Valor.Trim(), out var puntos))
                continue;
            if (!int.TryParse(p.Parametro.Trim(), out var idPlan))
                continue;

            dict[idPlan] = puntos;
        }

        return dict;
    }

    /// <summary>
    /// Concatena y unifica IdLugares (GUID) en string separado por coma.
    /// </summary>
    private static string? UnirIdLugaresDesdeGuids(IEnumerable<Guid> ids)
    {
        var list = ids.Where(x => x != Guid.Empty).Select(x => x.ToString()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return list.Count == 0 ? null : string.Join(",", list);
    }

    /// <summary>
    /// Obtiene IdPlan Titular Solo y Titular+Familia desde parametros (Parametro = IdPlanTitularSolo / IdPlanTitularFamilia).
    /// Si no se definen, se usa 0 (no se contará ninguna venta en esos tipos).
    /// </summary>
    private static (int IdPlanTitularSolo, int IdPlanTitularFamilia) ObtenerIdPlanesHunter(
        IReadOnlyList<ParametroIncentivoFiltro>? parametros)
    {
        const string claveTitularSolo = "IdPlanTitularSolo";
        const string claveTitularFamilia = "IdPlanTitularFamilia";

        var idPlanTitularSolo = 0;
        var idPlanTitularFamilia = 0;

        if (parametros == null)
            return (idPlanTitularSolo, idPlanTitularFamilia);

        foreach (var p in parametros)
        {
            if (string.IsNullOrWhiteSpace(p.Parametro) || string.IsNullOrWhiteSpace(p.Valor))
                continue;
            if (!int.TryParse(p.Valor.Trim(), out var valor))
                continue;
            if (string.Equals(p.Parametro.Trim(), claveTitularSolo, StringComparison.OrdinalIgnoreCase))
                idPlanTitularSolo = valor;
            else if (string.Equals(p.Parametro.Trim(), claveTitularFamilia, StringComparison.OrdinalIgnoreCase))
                idPlanTitularFamilia = valor;
        }

        return (idPlanTitularSolo, idPlanTitularFamilia);
    }

    /// <summary>
    /// Construye diccionario IdPlan (string) -> factor. Parametro = IdPlan, Valor = multiplicador.
    /// </summary>
    private static IReadOnlyDictionary<string, int> ConstruirFactorPorIdPlan(IReadOnlyList<ParametroIncentivoFiltro> parametros)
    {
        var dict = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        if (parametros == null) return dict;
        foreach (var p in parametros)
        {
            if (string.IsNullOrWhiteSpace(p.Parametro) || string.IsNullOrWhiteSpace(p.Valor)) continue;
            if (int.TryParse(p.Valor.Trim(), out var factor) && factor > 0)
                dict[p.Parametro.Trim()] = factor;
        }
        return dict;
    }

    private static List<VentaResumenInfo> AgruparPorVendedorMesAnio(
        List<VentaResumenGranularRow> granular,
        IReadOnlyDictionary<string, int> factorPorIdPlan)
    {
        var grupos = granular
            .Select(r =>
            {
                var factor = factorPorIdPlan.TryGetValue(r.IdPlan.ToString(), out var n) ? n : 1;
                return new
                {
                    r.Anio,
                    r.Mes,
                    r.IdVendedor,
                    VentasPonderadas = r.Ventas * factor,
                    r.IdLugaresAgg
                };
            })
            .GroupBy(x => new { x.Anio, x.Mes, x.IdVendedor })
            .Select(g => new VentaResumenInfo
            {
                Anio = g.Key.Anio,
                Mes = g.Key.Mes,
                IdVendedor = g.Key.IdVendedor,
                TotalVentas = g.Sum(x => x.VentasPonderadas),
                IdLugaresConcatenados = UnirIdLugares(g.Select(x => x.IdLugaresAgg).Where(s => !string.IsNullOrEmpty(s)))
            })
            .OrderBy(r => r.Anio)
            .ThenBy(r => r.Mes)
            .ToList();

        return grupos;
    }

    /// <summary>
    /// Concatena y unifica IdLugares de varios segmentos (separados por coma).
    /// </summary>
    private static string? UnirIdLugares(IEnumerable<string?> segmentos)
    {
        var list = new List<string>();
        foreach (var s in segmentos)
        {
            if (string.IsNullOrWhiteSpace(s)) continue;
            foreach (var id in s!.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (!string.IsNullOrEmpty(id)) list.Add(id);
            }
        }
        if (list.Count == 0) return null;
        return string.Join(",", list.Distinct(StringComparer.OrdinalIgnoreCase));
    }
}
