using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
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

            var iar = await _contexto.IncentivoApiReglas
                .AsNoTracking()
                .Where(r => r.IdIncentivo == incentivo.IdIncentivo && r.Activo && r.FechaEliminacion == null)
                .Join(_contexto.Apis.AsNoTracking().Where(a => a.Activo && a.FechaEliminacion == null),
                    r => r.IdApi,
                    a => a.IdApi,
                    (r, a) => new { r.IdIncentivoApiRegla, r.IdRegla, Api = a })
                .Join(_contexto.Reglas.AsNoTracking().Where(r => r.Activo && r.FechaEliminacion == null),
                    x => x.IdRegla,
                    regla => regla.IdRegla,
                    (x, regla) => new
                    {
                        x.IdIncentivoApiRegla,
                        Ruta = x.Api.Ruta,
                        Tipo = x.Api.Tipo,
                        Query = x.Api.Query,
                        ParametrosEntrada = x.Api.ParametrosEntrada ?? string.Empty,
                        ParametrosSalida = x.Api.ParametrosSalida ?? string.Empty,
                        ReglaParametrosSalida = regla.ParametrosSalida ?? string.Empty,
                        XStageCode = regla.XStageCode,
                        XPlan = regla.XPlan
                    })
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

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

            var parametros = await (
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
                        IdCompania = p.IdCompania
                    })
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

            return await (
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
                        IdCompania = p.IdCompania
                    })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _loggerPort.Error("Error al obtener parámetros de incentivo por código", ex);
            throw new ErrorOperacionException("Error al obtener parámetros de incentivo por código", ex);
        }
    }
}
