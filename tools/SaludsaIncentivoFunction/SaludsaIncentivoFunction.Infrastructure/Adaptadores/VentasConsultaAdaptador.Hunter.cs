using Microsoft.EntityFrameworkCore;
using SaludSa.IncentivoFunction.Domain.Entidades;
using SaludSa.IncentivoFunction.Infrastructure;
using SaludSa.IncentivoFunction.Infrastructure.DbContext;
using SaludSa.IncentivoFunction.Infrastructure.Entidades;

namespace SaludSa.IncentivoFunction.Infrastructure.Adaptadores;

public partial class VentasConsultaAdaptador
{
    /// <inheritdoc />
    public async Task<IEnumerable<VentaResumenHunterInfo>> ConsultarResumenHunterAsync(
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
        var idsVendedoresSet = VentasConsultaAdaptadorZonificacion.AmpliarIdsParaConsultaHunter(
            VentasConsultaAdaptadorZonificacion.ResolverIdsVendedoresConsulta(filtro, zonas),
            filtro,
            zonas);

        var query = context.Ventas.AsNoTracking()
            .Where(v => v.IdCompania == filtro.IdCompania
                && v.Activo
                && v.FechaVenta.HasValue
                && v.FechaVenta.Value >= filtro.FechaInicio
                && v.FechaVenta.Value < filtro.FechaFin
                && (idsVendedoresSet == null || idsVendedoresSet.Contains(v.IdVendedor))
                && (filtro.IdsLugares == null || filtro.IdsLugares.Count == 0 || filtro.IdsLugares.Contains(v.IdLugar)))
            .Select(v => new { v.IdVentas, v.IdVendedor, v.IdPlan, FechaVenta = v.FechaVenta!.Value, v.IdLugar });

        var datos = await query.ToListAsync(cancellationToken);

        var (idPlanTitularSolo, idPlanTitularFamilia) = ObtenerIdPlanesHunter(filtro.Parametros);

        var idsGerentesInformeResumen = VentasConsultaAdaptadorZonificacion.ResolverIdsGerentesParaInformeInternacional(
            filtro, zonas);
        var datosParaAgrupar = datos;
        if (VentasConsultaAdaptadorZonificacion.EsPerfilGerenteInforme(filtro.CodigoPerfil)
            && idsGerentesInformeResumen.Count > 0)
        {
            datosParaAgrupar = datos
                .Where(d => idsGerentesInformeResumen.Any(g =>
                    g != Guid.Empty
                    && (ZonificacionVentaPerfilHelper.VentaCuentaComoEquipoDeGerenteHunter(
                            zonas, filtro.IdCompania, g, d.IdVendedor, d.IdLugar, d.FechaVenta)
                        || ZonificacionVentaPerfilHelper.VentaCuentaComoPropioGerenteEnRolGerente(
                            zonas, filtro.IdCompania, g, d.IdVendedor, d.IdLugar, d.FechaVenta))))
                .ToList();
        }

        var porVendedorPlan = datosParaAgrupar
            .GroupBy(x => new { x.IdVendedor, x.IdPlan })
            .Select(g => new
            {
                g.Key.IdVendedor,
                g.Key.IdPlan,
                Cantidad = g.Select(x => x.IdVentas).Distinct().Count()
            })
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

        var zonas = await VentasConsultaAdaptadorZonificacion.CargarZonificacionActivaAsync(
            context,
            VentasConsultaAdaptadorZonificacion.CrearParametrosCargaZonificacionDesdeFiltro(filtro),
            cancellationToken);
        var idsVendedoresSet = VentasConsultaAdaptadorZonificacion.AmpliarIdsParaConsultaHunter(
            VentasConsultaAdaptadorZonificacion.ResolverIdsVendedoresConsulta(filtro, zonas),
            filtro,
            zonas);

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
                v.IdVentas,
                v.IdVendedor,
                v.IdPlan,
                FechaVenta = v.FechaVenta!.Value,
                v.IdLugar
            });

        var datos = await query.ToListAsync(cancellationToken);

        var (idPlanTitularSolo, idPlanTitularFamilia) = ObtenerIdPlanesHunter(filtro.Parametros);

        var idsGerentesInformeDetalle = VentasConsultaAdaptadorZonificacion.ResolverIdsGerentesParaInformeInternacional(
            filtro, zonas);
        if (VentasConsultaAdaptadorZonificacion.EsPerfilGerenteInforme(filtro.CodigoPerfil)
            && idsGerentesInformeDetalle.Count > 0)
        {
            var filasHunter = datos.Select(d => (d.IdVentas, d.IdVendedor, d.IdPlan, d.FechaVenta, d.IdLugar)).ToList();
            return ConstruirDetalleHunterGerentesPorZonificacion(
                filasHunter, filtro, zonas, idsGerentesInformeDetalle, idPlanTitularSolo, idPlanTitularFamilia);
        }

        var porVendedorPlan = datos
            .GroupBy(x => new { x.IdVendedor, x.IdPlan })
            .Select(g => new
            {
                g.Key.IdVendedor,
                g.Key.IdPlan,
                Cantidad = g.Select(x => x.IdVentas).Distinct().Count()
            })
            .ToList();

        var ventasPorVendedor = porVendedorPlan
            .GroupBy(x => x.IdVendedor)
            .ToDictionary(
                g => g.Key,
                g => (
                    VentasTitularSolo: g.Where(x => x.IdPlan == idPlanTitularSolo).Sum(x => x.Cantidad),
                    VentasTitularFamilia: g.Where(x => x.IdPlan == idPlanTitularFamilia).Sum(x => x.Cantidad),
                    TotalVentas: g.Sum(x => x.Cantidad)));

        return ConstruirDetallePorVendedor(ventasPorVendedor, zonas, filtro);
    }

    /// <summary>
    /// Construye el detalle Hunter agregando por cada gerente las ventas de sus vendedores según el diccionario de totales por vendedor.
    /// </summary>
    /// <param name="gerentesVendedores">Gerentes con la lista de identificadores de vendedores del equipo.</param>
    /// <param name="ventasPorVendedor">Totales por vendedor: titular solo, titular familia y total según planes Hunter.</param>
    /// <returns>Filas de detalle ordenadas por <c>IdGerente</c>.</returns>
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
    /// Construye el detalle Hunter para cada gerente del filtro, filtrando ventas que cuentan como equipo o propias del gerente según zonificación.
    /// </summary>
    /// <param name="datos">Filas de ventas con vendedor, plan, fecha y lugar.</param>
    /// <param name="filtro">Filtro con compañía y fechas.</param>
    /// <param name="zonas">Zonificación activa para aplicar reglas Hunter/gerente.</param>
    /// <param name="idsGerentesInforme">Gerentes explícitos del filtro o inferidos por lugares si solo viene lugar.</param>
    /// <param name="idPlanTitularSolo">Identificador numérico del plan titular solo.</param>
    /// <param name="idPlanTitularFamilia">Identificador numérico del plan titular familia.</param>
    /// <returns>Lista combinada de detalles por gerente, ordenada por <c>IdGerente</c>.</returns>
    private static List<DetalleIncentivosHunterInfo> ConstruirDetalleHunterGerentesPorZonificacion(
        IReadOnlyList<(Guid IdVentas, Guid IdVendedor, int IdPlan, DateTime FechaVenta, Guid IdLugar)> datos,
        FiltroVentasResumen filtro,
        IReadOnlyList<ZonificacionVentaLectura> zonas,
        IReadOnlyList<Guid> idsGerentesInforme,
        int idPlanTitularSolo,
        int idPlanTitularFamilia)
    {
        var resultado = new List<DetalleIncentivosHunterInfo>();
        foreach (var idGerente in idsGerentesInforme)
        {
            if (idGerente == Guid.Empty)
                continue;
            var datosG = datos.Where(r =>
                ZonificacionVentaPerfilHelper.VentaCuentaComoEquipoDeGerenteHunter(
                    zonas, filtro.IdCompania, idGerente, r.IdVendedor, r.IdLugar, r.FechaVenta)
                || ZonificacionVentaPerfilHelper.VentaCuentaComoPropioGerenteEnRolGerente(
                    zonas, filtro.IdCompania, idGerente, r.IdVendedor, r.IdLugar, r.FechaVenta)).ToList();
            var porVendedorPlan = datosG
                .GroupBy(x => new { x.IdVendedor, x.IdPlan })
                .Select(g => new
                {
                    g.Key.IdVendedor,
                    g.Key.IdPlan,
                    Cantidad = g.Select(x => x.IdVentas).Distinct().Count()
                })
                .ToList();
            var ventasPorVendedor = porVendedorPlan
                .GroupBy(x => x.IdVendedor)
                .ToDictionary(
                    g => g.Key,
                    g => (
                        VentasTitularSolo: g.Where(x => x.IdPlan == idPlanTitularSolo).Sum(x => x.Cantidad),
                        VentasTitularFamilia: g.Where(x => x.IdPlan == idPlanTitularFamilia).Sum(x => x.Cantidad),
                        TotalVentas: g.Sum(x => x.Cantidad)));
            var filtroGerente = VentasConsultaAdaptadorZonificacion.ConstruirFiltroGerenteHunterDesdeZonificacion(
                zonas, filtro, idGerente);
            resultado.AddRange(ConstruirDetallePorGerente(new[] { filtroGerente }, ventasPorVendedor));
        }

        return resultado.OrderBy(r => r.IdGerente).ToList();
    }

    /// <summary>
    /// Mapea el diccionario de totales por vendedor a filas de detalle Hunter, resolviendo <c>ConPresupuesto</c> con la zonificación.
    /// </summary>
    /// <param name="ventasPorVendedor">Totales por vendedor (titular solo, familia, total).</param>
    /// <param name="zonas">Zonificación activa.</param>
    /// <param name="filtro">Filtro con compañía y rango de fechas para presupuesto.</param>
    /// <returns>Detalle por vendedor ordenado por <c>IdVendedor</c>.</returns>
    private static List<DetalleIncentivosHunterInfo> ConstruirDetallePorVendedor(
        Dictionary<Guid, (int VentasTitularSolo, int VentasTitularFamilia, int TotalVentas)> ventasPorVendedor,
        IReadOnlyList<ZonificacionVentaLectura> zonas,
        FiltroVentasResumen filtro)
    {
        return ventasPorVendedor
            .Select(kv => new DetalleIncentivosHunterInfo
            {
                IdVendedor = kv.Key,
                VentasTitularSolo = kv.Value.VentasTitularSolo,
                VentasTitularFamilia = kv.Value.VentasTitularFamilia,
                TotalVentas = kv.Value.TotalVentas,
                ConPresupuesto = ZonificacionVentaPerfilHelper.ResolverConPresupuestoHunterVendedor(
                    zonas, filtro.IdCompania, kv.Key, filtro.FechaInicio, filtro.FechaFin)
            })
            .OrderBy(r => r.IdVendedor)
            .ToList();
    }

    /// <summary>
    /// Lee de los parámetros del incentivo los identificadores de plan para titular solo y titular familia (Hunter).
    /// </summary>
    /// <param name="parametros">Parámetros cuyas claves esperadas son <c>IdPlanTitularSolo</c> e <c>IdPlanTitularFamilia</c>.</param>
    /// <returns>Tupla con ambos ids; cero si no se encuentran o no son enteros válidos.</returns>
    private static (int IdPlanTitularSolo, int IdPlanTitularFamilia) ObtenerIdPlanesHunter(
        IReadOnlyList<ParametroIncentivoFiltro>? parametros)
    {
        const string claveTitularSolo = "IdPlanTitularSolo";
        const string claveTitularFamilia = "IdPlanTitularFamilia";

        if (parametros == null)
            return (0, 0);

        var entradasValidas = parametros
            .Where(p => !string.IsNullOrWhiteSpace(p.Parametro) && !string.IsNullOrWhiteSpace(p.Valor))
            .Select(p =>
            {
                if (!int.TryParse(p.Valor!.Trim(), out var valor))
                    return (ok: false, param: string.Empty, valor: 0);
                return (ok: true, param: p.Parametro!.Trim(), valor);
            })
            .Where(t => t.ok)
            .ToList();

        var idPlanTitularSolo = entradasValidas
            .Where(t => string.Equals(t.param, claveTitularSolo, StringComparison.OrdinalIgnoreCase))
            .Select(t => t.valor)
            .LastOrDefault();

        var idPlanTitularFamilia = entradasValidas
            .Where(t => string.Equals(t.param, claveTitularFamilia, StringComparison.OrdinalIgnoreCase))
            .Select(t => t.valor)
            .LastOrDefault();

        return (idPlanTitularSolo, idPlanTitularFamilia);
    }
}
