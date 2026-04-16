using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Modelos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;
using SaludSa.Ventas.Core.Incentivo.Dominio.Entidades;
using SaludSa.Ventas.Infraestructura.DbContext;

namespace SaludSa.Ventas.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de parametrización de incentivos (esquema Incentivos).
/// </summary>
public class ParametrizacionIncentivoRepositorio : IParametrizacionIncentivoRepositorio
{
    private const string JustificacionSuppressCa1862ComparacionLinqEf =
        "LINQ traducido por EF Core: string.Equals(..., StringComparison) no es traducible; se usa Trim().ToUpper().";

    private readonly VentasDbContext _contexto;
    private readonly ILoggerPort _loggerPort;

    /// <summary>
    /// Constructor del repositorio de parametrización de incentivos
    /// </summary>
    public ParametrizacionIncentivoRepositorio(
        VentasDbContext contexto,
        ILoggerPort loggerPort)
    {
        _contexto = contexto ?? throw new ArgumentNullException(nameof(contexto));
        _loggerPort = loggerPort ?? throw new ArgumentNullException(nameof(loggerPort));
    }

    /// <inheritdoc />
    public async Task<ParametrizacionIncentivoDto?> ObtenerPorCodigoAsync(
        string codigo,
        Guid? idCompania,
        DateOnly fechaVigencia,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(codigo))
        {
            return null;
        }

        try
        {
            var query = _contexto.Incentivos
                .AsNoTracking()
                .Where(i => i.Codigo == codigo && i.Activo && i.FechaEliminacion == null);

            if (idCompania.HasValue)
            {
                query = query.Where(i => i.IdCompania == idCompania.Value);
            }

            var incentivo = await query
                .Select(i => new { i.IdIncentivo })
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            if (incentivo == null)
            {
                return null;
            }

            var candidatosIar = await _contexto.IncentivoApiReglas
                .AsNoTracking()
                .Where(r => r.IdIncentivo == incentivo.IdIncentivo && r.Activo && r.FechaEliminacion == null)
                .Join(_contexto.Apis.AsNoTracking().Where(a => a.Activo && a.FechaEliminacion == null),
                    r => r.IdApi,
                    a => a.IdApi,
                    (r, a) => new { r.IdIncentivoApiRegla, r.IdRegla, Api = a })
                .Join(_contexto.Reglas.AsNoTracking().Where(reg => reg.Activo && reg.FechaEliminacion == null),
                    x => x.IdRegla,
                    regla => regla.IdRegla,
                    (x, regla) => new ParametrizacionIncentivoCandidataApiReglaFila(
                        x.IdIncentivoApiRegla,
                        x.Api.Ruta ?? string.Empty,
                        x.Api.Tipo ?? string.Empty,
                        x.Api.Query,
                        x.Api.ParametrosEntrada ?? string.Empty,
                        x.Api.ParametrosSalida ?? string.Empty,
                        regla.ParametrosSalida ?? string.Empty,
                        regla.XStageCode,
                        regla.XPlan,
                        regla.FechaInicioVigencia,
                        regla.FechaFinVigencia))
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            var iar = ParametrizacionIncentivoApiReglaSeleccionHelper.SeleccionarPorVigenciaRegla(
                candidatosIar,
                fechaVigencia);

            if (iar == null)
            {
                return null;
            }

            var mapeos = await _contexto.ApiReglaEntradas
                .AsNoTracking()
                .Where(are => are.IdIncentivoApiRegla == iar.IdIncentivoApiRegla && are.Activo && are.FechaEliminacion == null)
                .Select(are => new MapeoApiReglaDto
                {
                    ParametroApi = are.ParametroApi,
                    ParametroRegla = are.ParametroRegla
                })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            var consultaParametros = (
                    from vinculo in _contexto.IncentivoParametroIncentivos.AsNoTracking()
                    join p in _contexto.IncentivoParametros.AsNoTracking() on vinculo.IdIncentivoParametros equals p.IdIncentivoParametros
                    where vinculo.IdIncentivo == incentivo.IdIncentivo
                          && p.Activo
                          && p.FechaEliminacion == null
                          && (!idCompania.HasValue || p.IdCompania == idCompania.Value)
                          && (p.Tipo == ResumenIncentivosVentasMensualConstantes.TipoParametroIncentivoPlanesHunter
                              || (p.VigenciaDesde <= fechaVigencia
                                  && (p.VigenciaHasta == null || p.VigenciaHasta >= fechaVigencia)))
                    select new ParametroIncentivoDto
                    {
                        Id = p.IdIncentivoParametros,
                        Descripcion = p.Descripcion ?? string.Empty,
                        Tipo = p.Tipo,
                        Valor = p.Valor ?? string.Empty,
                        Parametro = p.Parametro,
                        TipoParametro = p.TipoParametro,
                        CalculoExtra = p.CalculoExtra,
                        RelacionId = p.RelacionId,
                        ValorMinimo = p.ValorMinimo,
                        ValorMaximo = p.ValorMaximo,
                        CodigoPerfil = p.CodigoPerfil,
                        IdPerfil = p.IdPerfil,
                        IdCompania = p.IdCompania,
                        VigenciaDesde = p.VigenciaDesde,
                        VigenciaHasta = p.VigenciaHasta
                    });

            var parametros = await consultaParametros
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            return new ParametrizacionIncentivoDto
            {
                IdIncentivo = incentivo.IdIncentivo,
                ApiRuta = iar.Ruta,
                ApiTipo = iar.Tipo,
                ApiQuery = iar.Query,
                ApiParametrosEntrada = iar.ParametrosEntrada,
                ApiParametrosSalida = iar.ParametrosSalida,
                ReglaParametrosSalida = iar.ReglaParametrosSalida,
                XStageCode = iar.XStageCode,
                XPlan = iar.XPlan,
                MapeoApiRegla = mapeos,
                Parametros = parametros
            };
        }
        catch (Exception ex)
        {
            _loggerPort.Error("Error al obtener parametrización de incentivo por código", ex);
            throw new ErrorOperacionException("Error al obtener parametrización de incentivo por código", ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<ParametroIncentivoDto>> ObtenerParametrosPorCodigoIncentivoAsync(
        string codigo,
        Guid? idCompania,
        DateOnly fechaVigencia,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(codigo))
        {
            return new List<ParametroIncentivoDto>();
        }

        try
        {
            var query = _contexto.Incentivos
                .AsNoTracking()
                .Where(i => i.Codigo == codigo && i.Activo && i.FechaEliminacion == null);

            if (idCompania.HasValue)
            {
                query = query.Where(i => i.IdCompania == idCompania.Value);
            }

            var incentivo = await query
                .Select(i => new { i.IdIncentivo })
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            if (incentivo == null)
            {
                return new List<ParametroIncentivoDto>();
            }

            var consultaParametros = (
                    from vinculo in _contexto.IncentivoParametroIncentivos.AsNoTracking()
                    join p in _contexto.IncentivoParametros.AsNoTracking() on vinculo.IdIncentivoParametros equals p.IdIncentivoParametros
                    where vinculo.IdIncentivo == incentivo.IdIncentivo
                          && p.Activo
                          && p.FechaEliminacion == null
                          && (!idCompania.HasValue || p.IdCompania == idCompania.Value)
                          && (p.Tipo == ResumenIncentivosVentasMensualConstantes.TipoParametroIncentivoPlanesHunter
                              || (p.VigenciaDesde <= fechaVigencia
                                  && (p.VigenciaHasta == null || p.VigenciaHasta >= fechaVigencia)))
                    select new ParametroIncentivoDto
                    {
                        Id = p.IdIncentivoParametros,
                        Descripcion = p.Descripcion ?? string.Empty,
                        Tipo = p.Tipo,
                        Valor = p.Valor ?? string.Empty,
                        Parametro = p.Parametro,
                        TipoParametro = p.TipoParametro,
                        CalculoExtra = p.CalculoExtra,
                        RelacionId = p.RelacionId,
                        ValorMinimo = p.ValorMinimo,
                        ValorMaximo = p.ValorMaximo,
                        CodigoPerfil = p.CodigoPerfil,
                        IdPerfil = p.IdPerfil,
                        IdCompania = p.IdCompania,
                        VigenciaDesde = p.VigenciaDesde,
                        VigenciaHasta = p.VigenciaHasta
                    });

            return await consultaParametros
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _loggerPort.Error("Error al obtener parámetros de incentivo por código", ex);
            throw new ErrorOperacionException("Error al obtener parámetros de incentivo por código", ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<ParametroIncentivoDto>> ObtenerParametrosPorCompaniaTiposParametroYRangoVigenciaAsync(
        Guid idCompania,
        IReadOnlyCollection<string> tiposParametro,
        DateOnly fechaInicioRango,
        DateOnly fechaFinRango,
        CancellationToken cancellationToken = default)
    {
        var tipos = tiposParametro
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (tipos.Count == 0)
            return new List<ParametroIncentivoDto>();

        var inicio = fechaInicioRango <= fechaFinRango ? fechaInicioRango : fechaFinRango;
        var fin = fechaInicioRango <= fechaFinRango ? fechaFinRango : fechaInicioRango;

        try
        {
            var consulta = _contexto.IncentivoParametros.AsNoTracking()
                .Where(p => p.IdCompania == idCompania
                    && p.Activo
                    && p.FechaEliminacion == null
                    && p.TipoParametro != null
                    && tipos.Contains(p.TipoParametro)
                    && p.VigenciaDesde <= fin
                    && (p.VigenciaHasta == null || p.VigenciaHasta >= inicio))
                .Select(p => new ParametroIncentivoDto
                {
                    Id = p.IdIncentivoParametros,
                    Descripcion = p.Descripcion ?? string.Empty,
                    Tipo = p.Tipo,
                    Valor = p.Valor ?? string.Empty,
                    Parametro = p.Parametro,
                    TipoParametro = p.TipoParametro,
                    CalculoExtra = p.CalculoExtra,
                    RelacionId = p.RelacionId,
                    ValorMinimo = p.ValorMinimo,
                    ValorMaximo = p.ValorMaximo,
                    CodigoPerfil = p.CodigoPerfil,
                    IdPerfil = p.IdPerfil,
                    IdCompania = p.IdCompania,
                    VigenciaDesde = p.VigenciaDesde,
                    VigenciaHasta = p.VigenciaHasta
                });

            return await consulta
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _loggerPort.Error("Error al obtener IncentivoParametros por compañía, Parametro y rango de vigencia", ex);
            throw new ErrorOperacionException(
                "Error al obtener parámetros de incentivo por compañía, códigos de parámetro y rango de fechas",
                ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<ParametroIncentivoDto>> ObtenerParametrosPresupuestoMetaPorEjecutivoPorCompaniaYRangoAsync(
        Guid idCompania,
        DateOnly fechaInicioRango,
        DateOnly fechaFinRango,
        CancellationToken cancellationToken = default)
    {
        var (inicio, fin) = OrdenarRangoPresupuestoMeta(fechaInicioRango, fechaFinRango);
        var claves = ClavesPresupuestoMetaEjecutivo.DesdeConstantes();

        try
        {
            var baseQuery = CrearConsultaBasePresupuestoMeta(_contexto, idCompania, inicio, fin);
            var consulta = UnirPresupuestoMetaVentasYNivel1(baseQuery, claves)
                .Select(p => new ParametroIncentivoDto
                {
                    Id = p.IdIncentivoParametros,
                    Descripcion = p.Descripcion ?? string.Empty,
                    Tipo = p.Tipo,
                    Valor = p.Valor ?? string.Empty,
                    Parametro = p.Parametro,
                    TipoParametro = p.TipoParametro,
                    CalculoExtra = p.CalculoExtra,
                    RelacionId = p.RelacionId,
                    ValorMinimo = p.ValorMinimo,
                    ValorMaximo = p.ValorMaximo,
                    CodigoPerfil = p.CodigoPerfil,
                    IdPerfil = p.IdPerfil,
                    IdCompania = p.IdCompania,
                    VigenciaDesde = p.VigenciaDesde,
                    VigenciaHasta = p.VigenciaHasta
                });

            return await consulta
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _loggerPort.Error("Error al obtener parámetros presupuesto meta por ejecutivo por compañía y rango", ex);
            throw new ErrorOperacionException(
                "Error al obtener parámetros presupuesto meta por ejecutivo por compañía y rango de fechas",
                ex);
        }
    }

    private readonly record struct ClavesPresupuestoMetaEjecutivo(
        string MetaVentasPorEjecutivo,
        string MetaPuntosGerenteNivel1,
        string TipoPresupuesto,
        string TipoPunto)
    {
        public static ClavesPresupuestoMetaEjecutivo DesdeConstantes() => new(
            IncentivosPorAgenciaParametrizacionConstantes.ParametroMetaVentasPorEjecutivo,
            IncentivosPorAgenciaParametrizacionConstantes.ParametroMetaPuntosGerenteNivel1,
            IncentivosPorAgenciaParametrizacionConstantes.TipoParametroPresupuesto,
            IncentivosPorAgenciaParametrizacionConstantes.TipoParametroPunto);
    }

    private static (DateOnly Inicio, DateOnly Fin) OrdenarRangoPresupuestoMeta(DateOnly inicio, DateOnly fin) =>
        inicio <= fin ? (inicio, fin) : (fin, inicio);

    private static IQueryable<IncentivoParametros> CrearConsultaBasePresupuestoMeta(
        VentasDbContext contexto,
        Guid idCompania,
        DateOnly inicio,
        DateOnly fin) =>
        contexto.IncentivoParametros.AsNoTracking()
            .Where(p => p.IdCompania == idCompania
                && p.Activo
                && p.FechaEliminacion == null
                && p.VigenciaDesde <= fin
                && (p.VigenciaHasta == null || p.VigenciaHasta >= inicio)
                && p.Parametro != null);

    [SuppressMessage("Performance", "CA1862", Justification = JustificacionSuppressCa1862ComparacionLinqEf)]
    private static IQueryable<IncentivoParametros> DondeMetaVentasPorEjecutivoTipoPresupuesto(
        IQueryable<IncentivoParametros> baseQuery,
        ClavesPresupuestoMetaEjecutivo c)
    {
        var metaEjecutivoUpper = c.MetaVentasPorEjecutivo.Trim().ToUpperInvariant();
        var tipoPresupuestoUpper = c.TipoPresupuesto.Trim().ToUpperInvariant();
#pragma warning disable CA1862 // LINQ a EF Core: string.Equals(..., StringComparison) no traducible.
        return baseQuery.Where(p =>
            p.Parametro != null
            && p.Parametro.Trim().ToUpper() == metaEjecutivoUpper
            && ((p.Tipo != null && p.Tipo.Trim().ToUpper() == tipoPresupuestoUpper)
                || (p.TipoParametro != null && p.TipoParametro.Trim().ToUpper() == tipoPresupuestoUpper)));
#pragma warning restore CA1862
    }

    [SuppressMessage("Performance", "CA1862", Justification = JustificacionSuppressCa1862ComparacionLinqEf)]
    private static IQueryable<IncentivoParametros> DondeMetaGerenteNivel1PresupuestoOPunto(
        IQueryable<IncentivoParametros> baseQuery,
        ClavesPresupuestoMetaEjecutivo c)
    {
        var metaGerenteN1Upper = c.MetaPuntosGerenteNivel1.Trim().ToUpperInvariant();
        var tipoPresupuestoUpper = c.TipoPresupuesto.Trim().ToUpperInvariant();
        var tipoPuntoUpper = c.TipoPunto.Trim().ToUpperInvariant();
#pragma warning disable CA1862 // LINQ a EF Core: string.Equals(..., StringComparison) no traducible.
        return baseQuery.Where(p =>
            p.Parametro != null
            && p.Parametro.Trim().ToUpper() == metaGerenteN1Upper
            && ((p.Tipo != null && p.Tipo.Trim().ToUpper() == tipoPresupuestoUpper)
                || (p.TipoParametro != null && p.TipoParametro.Trim().ToUpper() == tipoPresupuestoUpper)
                || (p.Tipo != null && p.Tipo.Trim().ToUpper() == tipoPuntoUpper)
                || (p.TipoParametro != null && p.TipoParametro.Trim().ToUpper() == tipoPuntoUpper)));
#pragma warning restore CA1862
    }

    private static IQueryable<IncentivoParametros> UnirPresupuestoMetaVentasYNivel1(
        IQueryable<IncentivoParametros> baseQuery,
        ClavesPresupuestoMetaEjecutivo c) =>
        DondeMetaVentasPorEjecutivoTipoPresupuesto(baseQuery, c)
            .Union(DondeMetaGerenteNivel1PresupuestoOPunto(baseQuery, c));

    /// <inheritdoc />
    [SuppressMessage("Performance", "CA1862", Justification = JustificacionSuppressCa1862ComparacionLinqEf)]
    public async Task<List<ParametroIncentivoDto>> ObtenerParametrosMetaCmpNumeroMetasVigenciaAbiertaPorCompaniaAsync(
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        var tipoMetaUpper = IncentivosPorAgenciaParametrizacionConstantes.TipoMetaIncentivoParametro
            .Trim()
            .ToUpperInvariant();
        var parametroCmpUpper = IncentivosPorAgenciaParametrizacionConstantes.ParametroCmpNumeroMetas
            .Trim()
            .ToUpperInvariant();

        try
        {
#pragma warning disable CA1862 // LINQ a EF Core: string.Equals(..., StringComparison) no traducible.
            var consulta = _contexto.IncentivoParametros.AsNoTracking()
                .Where(p =>
                    p.IdCompania == idCompania
                    && p.Activo
                    && p.FechaEliminacion == null
                    && p.VigenciaHasta == null
                    && p.Tipo != null
                    && p.Parametro != null
                    && p.Tipo.Trim().ToUpper() == tipoMetaUpper
                    && p.Parametro.Trim().ToUpper() == parametroCmpUpper)
#pragma warning restore CA1862
                .Select(p => new ParametroIncentivoDto
                {
                    Id = p.IdIncentivoParametros,
                    Descripcion = p.Descripcion ?? string.Empty,
                    Tipo = p.Tipo,
                    Valor = p.Valor ?? string.Empty,
                    Parametro = p.Parametro,
                    TipoParametro = p.TipoParametro,
                    CalculoExtra = p.CalculoExtra,
                    RelacionId = p.RelacionId,
                    ValorMinimo = p.ValorMinimo,
                    ValorMaximo = p.ValorMaximo,
                    CodigoPerfil = p.CodigoPerfil,
                    IdPerfil = p.IdPerfil,
                    IdCompania = p.IdCompania,
                    VigenciaDesde = p.VigenciaDesde,
                    VigenciaHasta = p.VigenciaHasta
                });

            return await consulta
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _loggerPort.Error("Error al obtener parámetros META CMP_NUMERO_METAS con vigencia abierta por compañía", ex);
            throw new ErrorOperacionException(
                "Error al obtener parámetros de meta CMP_NUMERO_METAS por compañía",
                ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<IncentivoParametrosMetaPorPerfilGrupoDto>>
        ObtenerParametrosMetaValorMonetarioYCantidadVigenciaAbiertaAgrupadosPorIdPerfilAsync(
            Guid idCompania,
            CancellationToken cancellationToken = default)
    {
        var patronTipoMeta = IncentivosPuntosParametrizacionConstantes.PatronSqlLikeTipoContieneMeta;
        var tipoMonetario = IncentivosPuntosParametrizacionConstantes.TipoParametroMetaValorMonetario;
        var tipoCantidad = IncentivosPuntosParametrizacionConstantes.TipoParametroMetaCantidad;

        try
        {
            IQueryable<IncentivoParametros> ConsultaBaseVigenciaAbierta() =>
                _contexto.IncentivoParametros.AsNoTracking()
                    .Where(p =>
                        p.Activo
                        && p.FechaEliminacion == null
                        && p.VigenciaHasta == null
                        && p.IdCompania == idCompania);

            IQueryable<IncentivoParametros> DondeMetaYValorMonetario(IQueryable<IncentivoParametros> baseQuery) =>
                baseQuery.Where(p =>
                    p.Tipo != null
                    && EF.Functions.Like(p.Tipo, patronTipoMeta)
                    && p.TipoParametro != null
                    && p.TipoParametro.Trim() == tipoMonetario);

            IQueryable<IncentivoParametros> DondeMetaYCantidad(IQueryable<IncentivoParametros> baseQuery) =>
                baseQuery.Where(p =>
                    p.Tipo != null
                    && EF.Functions.Like(p.Tipo, patronTipoMeta)
                    && p.TipoParametro != null
                    && p.TipoParametro.Trim() == tipoCantidad);

            var consultaMonetario = DondeMetaYValorMonetario(ConsultaBaseVigenciaAbierta());
            var consultaCantidad = DondeMetaYCantidad(ConsultaBaseVigenciaAbierta());

            var monetarios = await ProyectarAParametroIncentivoDto(consultaMonetario)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);
            var cantidades = await ProyectarAParametroIncentivoDto(consultaCantidad)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            return IncentivoParametrosMetaPorPerfilAgrupacionHelper.AgruparPorIdPerfil(monetarios, cantidades);
        }
        catch (Exception ex)
        {
            _loggerPort.Error(
                "Error al obtener parámetros META (VALOR_MONETARIO y CANTIDAD) con vigencia abierta agrupados por IdPerfil",
                ex);
            throw new ErrorOperacionException(
                "Error al obtener parámetros de meta por perfil (valor monetario y cantidad)",
                ex);
        }
    }

    /// <inheritdoc />
    [SuppressMessage("Performance", "CA1862", Justification = JustificacionSuppressCa1862ComparacionLinqEf)]
    public async Task<List<ParametroIncentivoDto>>
        ObtenerParametrosAgrupacionCatalogoYPuntosNumeroPuntosVigenciaAbiertaPorCompaniaAsync(
            Guid idCompania,
            CancellationToken cancellationToken = default)
    {
        var patronAgrupa = IncentivosPuntosParametrizacionConstantes.PatronSqlLikeTipoContieneAgrupa;
        var tipoPunto = IncentivosPuntosParametrizacionConstantes.TipoParametroIncentivoPunto;
        var tipoNumeroPuntos = IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntos;
        var tipoNumeroPuntosUpgrade = IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntosUpgrade;
        var parametroPuntoCantidad = IncentivosPuntosParametrizacionConstantes.ParametroFilaTipoPuntoCantidad;
        var tipoPuntoUpper = tipoPunto.Trim().ToUpperInvariant();
        var parametroPuntoCantidadUpper = parametroPuntoCantidad.Trim().ToUpperInvariant();
        var tipoNumeroPuntosUpper = tipoNumeroPuntos.Trim().ToUpperInvariant();
        var tipoNumeroPuntosUpgradeUpper = tipoNumeroPuntosUpgrade.Trim().ToUpperInvariant();

        try
        {
#pragma warning disable CA1862 // LINQ a EF Core: string.Equals(..., StringComparison) no traducible.
            var consulta = _contexto.IncentivoParametros.AsNoTracking()
                .Where(p =>
                    p.Activo
                    && p.FechaEliminacion == null
                    && p.VigenciaHasta == null
                    && p.IdCompania == idCompania
                    && p.Tipo != null
                    && (
                        EF.Functions.Like(p.Tipo, patronAgrupa)
                        || (p.Tipo.Trim().ToUpper() == tipoPuntoUpper
                            && p.Parametro != null
                            && p.Parametro.Trim().ToUpper() == parametroPuntoCantidadUpper
                            && p.TipoParametro != null
                            && (
                                p.TipoParametro.Trim().ToUpper() == tipoNumeroPuntosUpper
                                || p.TipoParametro.Trim().ToUpper() == tipoNumeroPuntosUpgradeUpper))));
#pragma warning restore CA1862

            return await ProyectarAParametroIncentivoDto(consulta)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _loggerPort.Error(
                "Error al obtener parámetros de agrupación (LIKE agrupa) y PUNTO Parametro=CANTIDAD (NUMERO_PUNTOS / NUMERO_PUNTOS_UPGRADE) con vigencia abierta por compañía",
                ex);
            throw new ErrorOperacionException(
                "Error al obtener parámetros de catálogo de productos y puntos por compañía",
                ex);
        }
    }

    private static IQueryable<ParametroIncentivoDto> ProyectarAParametroIncentivoDto(
        IQueryable<IncentivoParametros> consulta) =>
        consulta.Select(p => new ParametroIncentivoDto
        {
            Id = p.IdIncentivoParametros,
            Descripcion = p.Descripcion ?? string.Empty,
            Tipo = p.Tipo,
            Valor = p.Valor ?? string.Empty,
            Parametro = p.Parametro,
            TipoParametro = p.TipoParametro,
            CalculoExtra = p.CalculoExtra,
            RelacionId = p.RelacionId,
            ValorMinimo = p.ValorMinimo,
            ValorMaximo = p.ValorMaximo,
            CodigoPerfil = p.CodigoPerfil,
            IdPerfil = p.IdPerfil,
            IdCompania = p.IdCompania,
            VigenciaDesde = p.VigenciaDesde,
            VigenciaHasta = p.VigenciaHasta
        });
}
