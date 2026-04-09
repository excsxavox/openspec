using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Modelos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;
using SaludSa.Ventas.Infraestructura.DbContext;

namespace SaludSa.Ventas.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de parametrización de incentivos (esquema Incentivos).
/// </summary>
public class ParametrizacionIncentivoRepositorio : IParametrizacionIncentivoRepositorio
{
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
        var inicio = fechaInicioRango <= fechaFinRango ? fechaInicioRango : fechaFinRango;
        var fin = fechaInicioRango <= fechaFinRango ? fechaFinRango : fechaInicioRango;
        var claveMetaVentasPorEjecutivo = IncentivosPorAgenciaParametrizacionConstantes.ParametroMetaVentasPorEjecutivo;
        var claveMetaNivel1 = IncentivosPorAgenciaParametrizacionConstantes.ParametroMetaPuntosGerenteNivel1;
        var tipoPresupuesto = IncentivosPorAgenciaParametrizacionConstantes.TipoParametroPresupuesto;

        try
        {
            var consulta = _contexto.IncentivoParametros.AsNoTracking()
                .Where(p => p.IdCompania == idCompania
                    && p.Activo
                    && p.FechaEliminacion == null
                    && p.VigenciaDesde <= fin
                    && (p.VigenciaHasta == null || p.VigenciaHasta >= inicio)
                    && p.Parametro != null
                    && (
                        string.Equals(
                            p.Parametro.Trim(),
                            claveMetaVentasPorEjecutivo,
                            StringComparison.OrdinalIgnoreCase)
                        || string.Equals(
                            p.Parametro.Trim(),
                            claveMetaNivel1,
                            StringComparison.OrdinalIgnoreCase))
                    && (
                        (p.Tipo != null
                            && string.Equals(
                                p.Tipo.Trim(),
                                tipoPresupuesto,
                                StringComparison.OrdinalIgnoreCase))
                        || (p.TipoParametro != null
                            && string.Equals(
                                p.TipoParametro.Trim(),
                                tipoPresupuesto,
                                StringComparison.OrdinalIgnoreCase))))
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

    /// <inheritdoc />
    public async Task<List<ParametroIncentivoDto>> ObtenerParametrosMetaCmpNumeroMetasVigenciaAbiertaPorCompaniaAsync(
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        var tipoMeta = IncentivosPorAgenciaParametrizacionConstantes.TipoMetaIncentivoParametro;
        var parametroCmp = IncentivosPorAgenciaParametrizacionConstantes.ParametroCmpNumeroMetas;

        try
        {
            var consulta = _contexto.IncentivoParametros.AsNoTracking()
                .Where(p =>
                    p.IdCompania == idCompania
                    && p.Activo
                    && p.FechaEliminacion == null
                    && p.VigenciaHasta == null
                    && p.Tipo != null
                    && p.Parametro != null
                    && string.Equals(p.Tipo.Trim(), tipoMeta, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(p.Parametro.Trim(), parametroCmp, StringComparison.OrdinalIgnoreCase))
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

    /// <summary>
    /// Elige el vínculo API-regla cuya regla aplica a <paramref name="fechaVigencia"/>, o en su defecto la regla abierta más reciente.
    /// </summary>
    private static FilaCandidataIncentivoApiRegla? SeleccionarIncentivoApiReglaPorVigenciaRegla(
        List<FilaCandidataIncentivoApiRegla> filas,
        DateOnly fechaVigencia)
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
                          && p.VigenciaDesde <= fechaVigencia
                          && (p.VigenciaHasta == null || p.VigenciaHasta >= fechaVigencia)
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
            _loggerPort.Error("Error al obtener parámetros de incentivo por código (sin Hunter)", ex);
            throw new ErrorOperacionException(
                "Error al obtener parámetros de incentivo por código",
                ex);
        }
    }
}
