using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using SaludSa.Ventas.Infraestructura.DbContext;
using Zv = SaludSa.Ventas.Core.ZonificacionVenta.Entidades;

namespace SaludSa.Ventas.Infraestructura.Incentivos;

/// <summary>
/// Agrega ventas y zonificación para el resumen mensual por ventas (EF).
/// </summary>
public class ObtenerAgregacionResumenIncentivosVentasMensualAdaptador : IObtenerAgregacionResumenIncentivosVentasMensualPort
{
    private const string ClaveLogMensaje = "Mensaje";

    private readonly VentasDbContext _context;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Constructor.
    /// </summary>
    public ObtenerAgregacionResumenIncentivosVentasMensualAdaptador(
        VentasDbContext context,
        ILoggerPort logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<List<ResumenIncentivosVentasMensualFilaAgregadaDto>> ObtenerFilasAgregadasAsync(
        ConsultarResumenIncentivosVentasMensualContextoAgregacionDto contexto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contexto);

        try
        {
            var perfilesLista = contexto.Perfiles is { Count: > 0 }
                ? contexto.Perfiles.ToList()
                : new List<PerfilIncentivoExportacionEntrada>();

            var raiz = contexto.CodigoPerfil;
            var flujoGerente = IncentivosVentasPerfilesZonificacionHelper.RaizIncluyeFlujoGerente(raiz);
            var flujoVendedor = IncentivosVentasPerfilesZonificacionHelper.RaizIncluyeFlujoVendedor(raiz);

            if (flujoGerente && flujoVendedor)
            {
                var idsGerente = IncentivosVentasPerfilesZonificacionHelper.ObtenerIdsPerfilDesdePerfiles(
                    IncentivosVentasPerfilesZonificacionHelper.FiltrarPerfilesPorTokenRol(
                        perfilesLista,
                        IncentivosVentasZonificacionHelper.CodigoPerfilGerente));
                var idsVendedor = IncentivosVentasPerfilesZonificacionHelper.ObtenerIdsPerfilDesdePerfiles(
                    IncentivosVentasPerfilesZonificacionHelper.FiltrarPerfilesPorTokenRol(
                        perfilesLista,
                        IncentivosVentasZonificacionHelper.CodigoPerfilVendedor));

                var pasadaGerente = ClonarContextoParaPasada(
                    contexto,
                    IncentivosVentasZonificacionHelper.CodigoPerfilGerente,
                    idsGerente);
                var pasadaVendedor = ClonarContextoParaPasada(
                    contexto,
                    IncentivosVentasZonificacionHelper.CodigoPerfilVendedor,
                    idsVendedor);

                var filasGerente = await EjecutarAgregacionInternaAsync(pasadaGerente, cancellationToken).ConfigureAwait(false);
                var filasVendedor = await EjecutarAgregacionInternaAsync(pasadaVendedor, cancellationToken).ConfigureAwait(false);
                return UnirFilasAgregadasPorUsuario(filasGerente, filasVendedor);
            }

            var idsUnaPasada = IncentivosVentasPerfilesZonificacionHelper.ObtenerIdsPerfilZonificacionDesdePerfilesYPorRaiz(
                perfilesLista.Count == 0 ? null : perfilesLista,
                raiz);
            var ctxUna = ClonarContextoParaPasada(contexto, raiz, idsUnaPasada);
            return await EjecutarAgregacionInternaAsync(ctxUna, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not DominioException)
        {
            _logger.Error(
                "Error al agregar resumen mensual de incentivos por ventas",
                ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            throw new ErrorOperacionException("No se pudo obtener la agregación del resumen por ventas.", ex);
        }
    }

    private static ConsultarResumenIncentivosVentasMensualContextoAgregacionDto ClonarContextoParaPasada(
        ConsultarResumenIncentivosVentasMensualContextoAgregacionDto origen,
        string codigoPerfilEjecucion,
        IReadOnlySet<Guid>? idsPerfilZonificacionPermitidos) =>
        new()
        {
            IdCompania = origen.IdCompania,
            FechaInicioReporte = origen.FechaInicioReporte,
            FechaFinReporteExclusiva = origen.FechaFinReporteExclusiva,
            CodigoPerfil = codigoPerfilEjecucion,
            IdsVendedores = origen.IdsVendedores,
            IdsGerentes = origen.IdsGerentes,
            IdsLugaresExpandidos = origen.IdsLugaresExpandidos,
            IdPlanTitularSolo = origen.IdPlanTitularSolo,
            IdPlanTitularFamilia = origen.IdPlanTitularFamilia,
            Perfiles = origen.Perfiles,
            IdsPerfilZonificacionPermitidos = idsPerfilZonificacionPermitidos
        };

    private static List<ResumenIncentivosVentasMensualFilaAgregadaDto> UnirFilasAgregadasPorUsuario(
        List<ResumenIncentivosVentasMensualFilaAgregadaDto> filasGerente,
        List<ResumenIncentivosVentasMensualFilaAgregadaDto> filasVendedor)
    {
        return filasGerente
            .Concat(filasVendedor)
            .GroupBy(r => r.IdUsuario)
            .Select(MergeGrupoMismaUsuario)
            .OrderBy(r => r.IdUsuario)
            .ToList();
    }

    private static ResumenIncentivosVentasMensualFilaAgregadaDto MergeGrupoMismaUsuario(
        IGrouping<Guid, ResumenIncentivosVentasMensualFilaAgregadaDto> g)
    {
        var lista = g.ToList();
        if (lista.Count == 1)
            return lista[0];

        var primeroGerente = lista.FirstOrDefault(x => x.EsFilaInformeGerente);
        var conPresupuesto = ResolverConPresupuestoFusionado(lista);
        var idsLugares = lista
            .SelectMany(x => x.IdsLugaresEnVentas)
            .Where(x => x != Guid.Empty)
            .Distinct()
            .OrderBy(x => x)
            .ToList();

        return new ResumenIncentivosVentasMensualFilaAgregadaDto
        {
            IdUsuario = g.Key,
            VentasTitularSolo = lista.Sum(x => x.VentasTitularSolo),
            VentasTitularFamilia = lista.Sum(x => x.VentasTitularFamilia),
            TotalVentas = lista.Sum(x => x.TotalVentas),
            NumeroVendedores = lista.Max(x => x.NumeroVendedores),
            ConPresupuesto = conPresupuesto,
            IdPerfilNexsa = primeroGerente?.IdPerfilNexsa
                           ?? lista.Select(x => x.IdPerfilNexsa).FirstOrDefault(x => x.HasValue && x.Value != Guid.Empty),
            EsFilaInformeGerente = lista.Any(x => x.EsFilaInformeGerente),
            IdsLugaresEnVentas = idsLugares
        };
    }

    private static bool? ResolverConPresupuestoFusionado(List<ResumenIncentivosVentasMensualFilaAgregadaDto> lista)
    {
        if (lista.Any(x => x.ConPresupuesto == true))
            return true;

        if (lista.All(x => !x.ConPresupuesto.HasValue))
            return null;

        return lista.First(x => x.ConPresupuesto.HasValue).ConPresupuesto;
    }

    private async Task<List<ResumenIncentivosVentasMensualFilaAgregadaDto>> EjecutarAgregacionInternaAsync(
        ConsultarResumenIncentivosVentasMensualContextoAgregacionDto contexto,
        CancellationToken cancellationToken)
    {
        var filtro = new ResumenIncentivosVentasFiltroConsultaDto(
            contexto.IdCompania,
            contexto.FechaInicioReporte,
            contexto.FechaFinReporteExclusiva,
            contexto.CodigoPerfil,
            contexto.IdsLugaresExpandidos,
            contexto.IdsVendedores,
            contexto.IdsGerentes,
            contexto.IdsPerfilZonificacionPermitidos);

        var zonas = await CargarZonificacionActivaAsync(filtro, cancellationToken).ConfigureAwait(false);

        var idsVendedoresBase = IncentivosVentasResumenFiltrosHelper.ResolverIdsVendedoresConsulta(filtro, zonas);
        var idsVendedoresSet = IncentivosVentasResumenFiltrosHelper.AmpliarIdsParaConsultaIncentivosVentas(
            idsVendedoresBase,
            filtro,
            zonas);

        var lugaresSet = contexto.IdsLugaresExpandidos is { Count: > 0 }
            ? contexto.IdsLugaresExpandidos.Where(x => x != Guid.Empty).ToHashSet()
            : null;

        var datos = await _context.Ventas.AsNoTracking()
            .Where(v => v.IdCompania == contexto.IdCompania
                && v.Activo
                && v.FechaVenta.HasValue
                && v.FechaVenta.Value >= contexto.FechaInicioReporte
                && v.FechaVenta.Value < contexto.FechaFinReporteExclusiva
                && (idsVendedoresSet == null || idsVendedoresSet.Contains(v.IdVendedor))
                && (lugaresSet == null || lugaresSet.Count == 0 || lugaresSet.Contains(v.IdLugar)))
            .Select(v => new VentaMesProyeccion(v.IdVentas, v.IdVendedor, v.IdPlan, v.FechaVenta!.Value, v.IdLugar))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var idSolo = contexto.IdPlanTitularSolo;
        var idFam = contexto.IdPlanTitularFamilia;
        RegistrarDiagnosticoPlanesVentas(datos, idSolo, idFam);

        if (IncentivosVentasResumenFiltrosHelper.EsPerfilGerenteInforme(contexto.CodigoPerfil))
        {
            var idsGerentes = IncentivosVentasResumenFiltrosHelper.ResolverIdsGerentesParaResumenIncentivosVentas(filtro, zonas);

            if (idsGerentes.Count > 0)
            {
                return ConstruirFilasPorGerente(datos, contexto, zonas, idsGerentes, idSolo, idFam);
            }
        }

        return ConstruirFilasPorVendedor(datos, contexto, zonas, idSolo, idFam);
    }

    private async Task<List<Zv.ZonificacionVenta>> CargarZonificacionActivaAsync(
        ResumenIncentivosVentasFiltroConsultaDto filtro,
        CancellationToken cancellationToken)
    {
        var tieneLugares = filtro.IdsLugares is { Count: > 0 };
        var idsLugaresParam = tieneLugares ? filtro.IdsLugares : null;
        var idsUsuariosParam = tieneLugares
            ? null
            : IncentivosVentasResumenFiltrosHelper.ObtenerIdsUsuariosGerentesYVendedoresParaCargaZonificacion(filtro);

        var query = _context.ZonificacionesVenta.AsNoTracking()
            .Where(z => z.IdCompania == filtro.IdCompania)
            .Where(z =>
                (z.FechaInicioCambio == null || z.FechaInicioCambio < filtro.FechaFinReporteExclusiva)
                && (z.FechaFinCambio == null || z.FechaFinCambio > filtro.FechaInicioReporte));

        query = AplicarFiltroLugaresZonificacion(query, idsLugaresParam);
        query = AplicarFiltroUsuariosZonificacion(query, idsUsuariosParam);
        query = AplicarFiltroPerfilZonificacion(query, filtro);

        return await query.ToListAsync(cancellationToken).ConfigureAwait(false);
    }

    private static IQueryable<Zv.ZonificacionVenta> AplicarFiltroLugaresZonificacion(
        IQueryable<Zv.ZonificacionVenta> query,
        IReadOnlyList<Guid>? idsLugaresParam)
    {
        if (idsLugaresParam is not { Count: > 0 })
            return query;

        var idsLugar = idsLugaresParam.Where(x => x != Guid.Empty).Distinct().ToList();
        if (idsLugar.Count == 0)
            return query;

        return query.Where(z => idsLugar.Contains(z.IdLugar));
    }

    private static IQueryable<Zv.ZonificacionVenta> AplicarFiltroUsuariosZonificacion(
        IQueryable<Zv.ZonificacionVenta> query,
        IReadOnlyList<Guid>? idsUsuariosParam)
    {
        if (idsUsuariosParam is not { Count: > 0 })
            return query;

        var idsUsuario = idsUsuariosParam.Where(x => x != Guid.Empty).Distinct().ToList();
        if (idsUsuario.Count == 0)
            return query;

        return query.Where(z => idsUsuario.Contains(z.IdUsuario));
    }

    private static IQueryable<Zv.ZonificacionVenta> AplicarFiltroPerfilZonificacion(
        IQueryable<Zv.ZonificacionVenta> query,
        ResumenIncentivosVentasFiltroConsultaDto filtro)
    {
        if (filtro.IdsPerfilZonificacionPermitidos is { Count: > 0 })
        {
            var ids = filtro.IdsPerfilZonificacionPermitidos;
            var codGerenteZ = IncentivosVentasZonificacionHelper.CodigoPerfilGerente;
            var codComisionaZ = IncentivosVentasZonificacionHelper.CodigoPerfilComisiona;
            var codVendedorZ = IncentivosVentasZonificacionHelper.CodigoPerfilVendedor;
            return query.Where(z =>
                (z.IdPerfil != null && ids.Contains(z.IdPerfil.Value))
                || (z.IdPerfil == null
                    && z.CodigoPerfil != null
                    && (z.CodigoPerfil.Contains(codGerenteZ)
                        || z.CodigoPerfil.Contains(codComisionaZ)
                        || z.CodigoPerfil.Contains(codVendedorZ)))
                || (z.IdPerfil != null
                    && !ids.Contains(z.IdPerfil.Value)
                    && z.CodigoPerfil != null
                    && (z.CodigoPerfil.Contains(codGerenteZ)
                        || z.CodigoPerfil.Contains(codComisionaZ)
                        || z.CodigoPerfil.Contains(codVendedorZ))));
        }

        if (!IncentivosVentasZonificacionHelper.DebeFiltrarPorCodigoPerfilEnConsultaZonificacion(filtro.CodigoPerfil))
            return query;

        var codGerente = IncentivosVentasZonificacionHelper.CodigoPerfilGerente;
        var codComisiona = IncentivosVentasZonificacionHelper.CodigoPerfilComisiona;
        var codVendedor = IncentivosVentasZonificacionHelper.CodigoPerfilVendedor;
        return query.Where(z =>
            z.CodigoPerfil != null
            && (z.CodigoPerfil.Contains(codGerente)
                || z.CodigoPerfil.Contains(codComisiona)
                || z.CodigoPerfil.Contains(codVendedor)));
    }

    private List<ResumenIncentivosVentasMensualFilaAgregadaDto> ConstruirFilasPorVendedor(
        List<VentaMesProyeccion> datos,
        ConsultarResumenIncentivosVentasMensualContextoAgregacionDto contexto,
        IReadOnlyList<Zv.ZonificacionVenta> zonas,
        int idPlanTitularSolo,
        int idPlanTitularFamilia)
    {
        var porVendedorPlan = datos
            .GroupBy(x => new { x.IdVendedor, x.IdPlan })
            .Select(g => new
            {
                g.Key.IdVendedor,
                g.Key.IdPlan,
                Cantidad = g.Select(x => x.IdVentas).Distinct().Count()
            })
            .ToList();

        var resultado = new List<ResumenIncentivosVentasMensualFilaAgregadaDto>();
        foreach (var g in porVendedorPlan.GroupBy(x => x.IdVendedor).OrderBy(x => x.Key))
        {
            if (g.Key == Guid.Empty)
                continue;

            var ventasTitularSolo = g.Where(x => x.IdPlan == idPlanTitularSolo).Sum(x => x.Cantidad);
            var ventasTitularFamilia = g.Where(x => x.IdPlan == idPlanTitularFamilia).Sum(x => x.Cantidad);
            var totalVentas = g.Sum(x => x.Cantidad);
            var lugares = datos.Where(d => d.IdVendedor == g.Key).Select(d => d.IdLugar).Where(x => x != Guid.Empty).Distinct().OrderBy(x => x).ToList();
            var idPerfilNexsa = IncentivosVentasZonificacionHelper.ResolverIdPerfilDesdeZonificacionParaUsuario(
                zonas, contexto.IdCompania, g.Key, contexto.FechaInicioReporte, contexto.FechaFinReporteExclusiva);

            var desglosePlanes = string.Join(
                ", ",
                g.OrderBy(x => x.IdPlan).Select(x => $"{x.IdPlan}:{x.Cantidad}"));
            RegistrarDiagnosticoAgregacionFila(new ParametrosDiagnosticoAgregacionFila(
                EsGerente: false,
                IdUsuario: g.Key,
                IdPlanTitularSolo: idPlanTitularSolo,
                IdPlanTitularFamilia: idPlanTitularFamilia,
                VentasTitularSolo: ventasTitularSolo,
                VentasTitularFamilia: ventasTitularFamilia,
                TotalVentas: totalVentas,
                DesgloseIdPlanCantidad: desglosePlanes,
                IdPerfilNexsa: idPerfilNexsa));

            resultado.Add(new ResumenIncentivosVentasMensualFilaAgregadaDto
            {
                IdUsuario = g.Key,
                VentasTitularSolo = ventasTitularSolo,
                VentasTitularFamilia = ventasTitularFamilia,
                TotalVentas = totalVentas,
                NumeroVendedores = 0,
                ConPresupuesto = IncentivosVentasZonificacionHelper.ResolverConPresupuestoVendedorIncentivosVentas(
                    zonas, contexto.IdCompania, g.Key, contexto.FechaInicioReporte, contexto.FechaFinReporteExclusiva),
                IdPerfilNexsa = idPerfilNexsa,
                EsFilaInformeGerente = false,
                IdsLugaresEnVentas = lugares
            });
        }

        return resultado;
    }

    private List<ResumenIncentivosVentasMensualFilaAgregadaDto> ConstruirFilasPorGerente(
        List<VentaMesProyeccion> datos,
        ConsultarResumenIncentivosVentasMensualContextoAgregacionDto contexto,
        IReadOnlyList<Zv.ZonificacionVenta> zonas,
        IReadOnlyList<Guid> idsGerentesInforme,
        int idPlanTitularSolo,
        int idPlanTitularFamilia)
    {
        var filtro = new ResumenIncentivosVentasFiltroConsultaDto(
            contexto.IdCompania,
            contexto.FechaInicioReporte,
            contexto.FechaFinReporteExclusiva,
            contexto.CodigoPerfil,
            contexto.IdsLugaresExpandidos,
            contexto.IdsVendedores,
            contexto.IdsGerentes,
            contexto.IdsPerfilZonificacionPermitidos);

        var resultado = new List<ResumenIncentivosVentasMensualFilaAgregadaDto>();
        foreach (var idGerente in idsGerentesInforme)
        {
            if (idGerente == Guid.Empty)
                continue;

            var datosG = datos.Where(r =>
                IncentivosVentasZonificacionHelper.VentaCuentaComoEquipoDeGerenteIncentivosVentas(
                    zonas, contexto.IdCompania, idGerente, r.IdVendedor, r.IdLugar, r.FechaVenta)
                || IncentivosVentasZonificacionHelper.VentaCuentaComoPropioGerenteEnRolGerente(
                    zonas, contexto.IdCompania, idGerente, r.IdVendedor, r.IdLugar, r.FechaVenta)).ToList();

            var porVendedorPlan = datosG
                .GroupBy(x => new { x.IdVendedor, x.IdPlan })
                .Select(g => new
                {
                    g.Key.IdVendedor,
                    g.Key.IdPlan,
                    Cantidad = g.Select(x => x.IdVentas).Distinct().Count()
                })
                .ToList();

            var ventasTitularSolo = porVendedorPlan.Where(x => x.IdPlan == idPlanTitularSolo).Sum(x => x.Cantidad);
            var ventasTitularFamilia = porVendedorPlan.Where(x => x.IdPlan == idPlanTitularFamilia).Sum(x => x.Cantidad);
            var totalVentas = porVendedorPlan.Sum(x => x.Cantidad);
            var lugares = datosG.Select(d => d.IdLugar).Where(x => x != Guid.Empty).Distinct().OrderBy(x => x).ToList();
            if (lugares.Count == 0)
            {
                lugares = IncentivosVentasZonificacionHelper.ObtenerIdLugaresDondeUsuarioEsGerenteEnPeriodo(
                        zonas,
                        contexto.IdCompania,
                        idGerente,
                        contexto.FechaInicioReporte,
                        contexto.FechaFinReporteExclusiva)
                    .OrderBy(x => x)
                    .ToList();
            }

            var equipo = IncentivosVentasResumenFiltrosHelper.ConstruirFiltroGerenteIncentivosVentasDesdeZonificacion(
                zonas, filtro, idGerente);

            var desgloseGerente = string.Join(
                ", ",
                porVendedorPlan.OrderBy(x => x.IdPlan).Select(x => $"{x.IdPlan}:{x.Cantidad}"));
            var idPerfilGerente = IncentivosVentasZonificacionHelper.ResolverIdPerfilDesdeZonificacionParaUsuario(
                zonas, contexto.IdCompania, idGerente, contexto.FechaInicioReporte, contexto.FechaFinReporteExclusiva);
            RegistrarDiagnosticoAgregacionFila(new ParametrosDiagnosticoAgregacionFila(
                EsGerente: true,
                IdUsuario: idGerente,
                IdPlanTitularSolo: idPlanTitularSolo,
                IdPlanTitularFamilia: idPlanTitularFamilia,
                VentasTitularSolo: ventasTitularSolo,
                VentasTitularFamilia: ventasTitularFamilia,
                TotalVentas: totalVentas,
                DesgloseIdPlanCantidad: desgloseGerente,
                IdPerfilNexsa: idPerfilGerente));

            resultado.Add(new ResumenIncentivosVentasMensualFilaAgregadaDto
            {
                IdUsuario = idGerente,
                VentasTitularSolo = ventasTitularSolo,
                VentasTitularFamilia = ventasTitularFamilia,
                TotalVentas = totalVentas,
                NumeroVendedores = equipo.VendedoresEquipo.Count,
                ConPresupuesto = null,
                IdPerfilNexsa = idPerfilGerente,
                EsFilaInformeGerente = true,
                IdsLugaresEnVentas = lugares
            });
        }

        return resultado.OrderBy(r => r.IdUsuario).ToList();
    }

    private readonly record struct VentaMesProyeccion(Guid IdVentas, Guid IdVendedor, int IdPlan, DateTime FechaVenta, Guid IdLugar);

    private void RegistrarDiagnosticoPlanesVentas(
        List<VentaMesProyeccion> datos,
        int idPlanTitularSolo,
        int idPlanTitularFamilia)
    {
        var conteoPorPlan = datos
            .GroupBy(d => d.IdPlan)
            .ToDictionary(g => g.Key, g => g.Select(x => x.IdVentas).Distinct().Count());

        var resumenPlanes = string.Join(
            ", ",
            conteoPorPlan.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key}:{kv.Value}"));

        var propiedades = new Dictionary<string, string>
        {
            { "IdPlanTitularSoloParametrizado", idPlanTitularSolo.ToString() },
            { "IdPlanTitularFamiliaParametrizado", idPlanTitularFamilia.ToString() },
            { "VentasDistintasPorIdPlan", string.IsNullOrEmpty(resumenPlanes) ? "(ninguna)" : resumenPlanes },
            { "FilasVentaCargadas", datos.Count.ToString() }
        };

        _logger.Info(
            "Resumen incentivos ventas mensual: conteo de ventas distintas (IdVentas) agrupadas por IdPlan de la fila de venta. " +
            "Si titularSolo/familia salen 0 pero hay totalVentas, los IdPlan en BD no coinciden con los parametrizados.",
            propiedades);
    }

    /// <summary>
    /// Datos de una fila para el log de diagnóstico de agregación del resumen mensual de incentivos por ventas.
    /// </summary>
    private readonly record struct ParametrosDiagnosticoAgregacionFila(
        bool EsGerente,
        Guid IdUsuario,
        int IdPlanTitularSolo,
        int IdPlanTitularFamilia,
        int VentasTitularSolo,
        int VentasTitularFamilia,
        int TotalVentas,
        string DesgloseIdPlanCantidad,
        Guid? IdPerfilNexsa);

    private void RegistrarDiagnosticoAgregacionFila(ParametrosDiagnosticoAgregacionFila p)
    {
        var rol = p.EsGerente ? "gerente" : "vendedor";
        _logger.Info(
            $"Resumen incentivos ventas: agregación por {rol} (comparación IdPlan de cada venta con ids esperados de parametrización).",
            new Dictionary<string, string>
            {
                { "RolFila", rol },
                { "IdUsuario", p.IdUsuario.ToString() },
                { "IdPlanTitularSoloEsperado", p.IdPlanTitularSolo.ToString() },
                { "IdPlanTitularFamiliaEsperado", p.IdPlanTitularFamilia.ToString() },
                { "VentasTitularSolo", p.VentasTitularSolo.ToString() },
                { "VentasTitularFamilia", p.VentasTitularFamilia.ToString() },
                { "TotalVentas", p.TotalVentas.ToString() },
                { "DesglosePorIdPlan_cantidadVentasDistintas", p.DesgloseIdPlanCantidad },
                { "IdPerfilNexsaZonificacion", p.IdPerfilNexsa?.ToString() ?? "(null)" }
            });
    }
}
