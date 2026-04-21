using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;
using SaludSa.Ventas.Core.ZonificacionVenta.Entidades;
using SaludSa.Ventas.Infraestructura.DbContext;

namespace SaludSa.Ventas.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de ZonificacionVenta
/// </summary>
public class ZonificacionVentaRepositorio : IZonificacionVentaRepositorio
{
    private const string ClaveLogMensaje = "Mensaje";
    
    private readonly VentasDbContext _context;
    private readonly ILoggerPort _loggerEventGrid;

    public ZonificacionVentaRepositorio(
        VentasDbContext context,
        ILoggerPort loggerEventGrid)
    {
        _context = context;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<(List<ZonificacionVenta> Datos, int TotalRegistros)> ConsultarAsync(
        ConsultarZonificacionVentaFiltros filtros,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = _context.ZonificacionesVenta.AsNoTracking();
            if (filtros.IdCompania.HasValue)
            {
                var idComp = filtros.IdCompania.Value;
                query = query.Where(z => z.IdCompania == idComp);
            }

            query = AplicarFiltros(query, filtros);

            var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);

            var resultados = await query
                .OrderByDescending(z => z.FechaCreacion)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            return (resultados, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar zonificaciones de venta",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    public async Task<List<ZonificacionVenta>> ConsultarTodosAsync(
        ConsultarZonificacionVentaFiltros filtros,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = _context.ZonificacionesVenta.AsNoTracking();
            if (filtros.IdCompania.HasValue)
            {
                var idComp = filtros.IdCompania.Value;
                query = query.Where(z => z.IdCompania == idComp);
            }

            query = AplicarFiltros(query, filtros);

            return await query
                .OrderByDescending(z => z.FechaCreacion)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar todas las zonificaciones",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    public async Task<ZonificacionVenta?> ObtenerPorIdAsync(
        Guid idZonificacionVenta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.ZonificacionesVenta
                .AsNoTracking()
                .FirstOrDefaultAsync(z => z.IdZonificacionVenta == idZonificacionVenta && z.Activo, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener zonificación por ID",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    public async Task<ZonificacionVenta?> ObtenerPorIdConTrackingAsync(
        Guid idZonificacionVenta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.ZonificacionesVenta
                .FirstOrDefaultAsync(z => z.IdZonificacionVenta == idZonificacionVenta && z.Activo, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener zonificación con tracking",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    public async Task<ZonificacionVenta> CrearAsync(
        ZonificacionVenta zonificacionVenta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _context.ZonificacionesVenta.AddAsync(zonificacionVenta, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
            return zonificacionVenta;
        }
        catch (Exception ex)
        {
            var innerMessage = ex.InnerException?.Message ?? "Sin excepción interna";
            var innerInnerMessage = ex.InnerException?.InnerException?.Message ?? "Sin excepción interna anidada";
            
            _loggerEventGrid.Error(
                "Error al crear zonificación de venta",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message },
                    { "Inner", innerMessage },
                    { "InnerInner", innerInnerMessage }
                });
            throw;
        }
    }

    public async Task<ZonificacionVenta> ActualizarAsync(
        ZonificacionVenta zonificacionVenta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            return zonificacionVenta;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al actualizar zonificación de venta",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<ZonificacionVenta> CerrarVigenciaYRegistrarNuevaPorCambioEsquemaAsync(
        ZonificacionVenta zonaActualConTracking,
        CambioEsquemaZonificacionVentaParametros cambioEsquema,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var marcaTiempo = DateTime.UtcNow;
            var fechaCambio = cambioEsquema.FechaCambioEsquemaUtc;
            zonaActualConTracking.FechaFinCambio = fechaCambio;
            zonaActualConTracking.Activo = false;
            zonaActualConTracking.FechaModificacion = marcaTiempo;
            zonaActualConTracking.UsuarioModificacion = cambioEsquema.UsuarioModificacion;

            var nueva = new ZonificacionVenta
            {
                IdZonificacionVenta = Guid.NewGuid(),
                IdLugar = cambioEsquema.NuevoIdLugar,
                IdUsuario = cambioEsquema.NuevoIdUsuario,
                Activo = true,
                FechaCreacion = marcaTiempo,
                FechaModificacion = marcaTiempo,
                UsuarioCreacion = cambioEsquema.UsuarioModificacion,
                UsuarioModificacion = cambioEsquema.UsuarioModificacion,
                IdCompania = zonaActualConTracking.IdCompania,
                IdPerfil = cambioEsquema.IdPerfil,
                CodigoPerfil = cambioEsquema.CodigoPerfil,
                FechaInicioCambio = fechaCambio,
                FechaFinCambio = null
            };

            await _context.ZonificacionesVenta.AddAsync(nueva, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
            return nueva;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al cerrar vigencia y registrar nueva zonificación por cambio de esquema",
                ex);
            throw new ErrorOperacionException(
                "Error al cerrar vigencia y registrar nueva zonificación por cambio de esquema",
                ex);
        }
    }

    public async Task<bool> EliminarAsync(
        Guid idZonificacionVenta,
        string usuarioEliminacion,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var zonificacion = await _context.ZonificacionesVenta
                .FirstOrDefaultAsync(z => z.IdZonificacionVenta == idZonificacionVenta && z.Activo, cancellationToken);

            if (zonificacion == null)
                return false;

            zonificacion.Activo = false;
            zonificacion.FechaEliminacion = DateTime.UtcNow;
            zonificacion.UsuarioEliminacion = usuarioEliminacion;
            zonificacion.FechaModificacion = DateTime.UtcNow;
            zonificacion.UsuarioModificacion = usuarioEliminacion;

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al eliminar zonificación de venta",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    public async Task<List<ZonificacionVenta>> ObtenerPorUsuarioAsync(
        Guid idUsuario,
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.ZonificacionesVenta
                .AsNoTracking()
                .Where(z => z.IdUsuario == idUsuario && z.IdCompania == idCompania)
                .OrderByDescending(z => z.FechaCreacion)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener zonificaciones por usuario",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    public async Task<List<ZonificacionVenta>> ObtenerPorLugarAsync(
        Guid idLugar,
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.ZonificacionesVenta
                .AsNoTracking()
                .Where(z => z.IdLugar == idLugar && z.IdCompania == idCompania)
                .OrderByDescending(z => z.FechaCreacion)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener zonificaciones por lugar",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    public async Task<bool> ExisteAsync(
        Guid idUsuario,
        Guid idLugar,
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.ZonificacionesVenta
                .AsNoTracking()
                .AnyAsync(z => 
                    z.IdUsuario == idUsuario && 
                    z.IdLugar == idLugar && 
                    z.IdCompania == idCompania && 
                    z.Activo, 
                    cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al verificar existencia de zonificación",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<int> ContarUsuariosDistintosConVigenciaEnMesAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid> idsLugar,
        DateTime primerDiaMes,
        DateTime ultimoDiaMes,
        IReadOnlyCollection<string> codigosPerfilIncluidos,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(codigosPerfilIncluidos);
        if (codigosPerfilIncluidos.Count == 0)
        {
            throw new ArgumentException(
                "Debe indicar al menos un código de perfil para el conteo de ejecutivos por zonificación.",
                nameof(codigosPerfilIncluidos));
        }

        if (idsLugar == null || idsLugar.Count == 0)
        {
            return 0;
        }

        try
        {
            var idsSet = idsLugar as HashSet<Guid> ?? idsLugar.ToHashSet();
            var codigosPerfilNormalizados = codigosPerfilIncluidos
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c.Trim().ToUpperInvariant())
                .Distinct()
                .ToList();
            var inicioDia = primerDiaMes.Date;
            var finDia = ultimoDiaMes.Date;
            var finExclusivo = finDia.AddDays(1);

            return await _context.ZonificacionesVenta
                .AsNoTracking()
                .Where(z => z.IdCompania == idCompania)
                .Where(z => z.IdUsuario != Guid.Empty)
                .Where(z => idsSet.Contains(z.IdLugar))
                .Where(z =>
                    string.IsNullOrWhiteSpace(z.CodigoPerfil)
                    || codigosPerfilNormalizados.Contains(z.CodigoPerfil.ToUpper()))
                .Where(z => (z.FechaInicioCambio ?? z.FechaCreacion) < finExclusivo)
                .Where(z => !z.FechaFinCambio.HasValue || z.FechaFinCambio.Value.Date >= inicioDia)
                .Select(z => z.IdUsuario)
                .Distinct()
                .CountAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al contar usuarios distintos por zonificación y vigencia en mes",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message },
                    { "IdCompania", idCompania.ToString() }
                });
            throw new ErrorOperacionException(
                "No se pudo contar ejecutivos desde la zonificación de venta para el mes indicado.",
                ex);
        }
    }

    private static IQueryable<ZonificacionVenta> AplicarFiltros(
        IQueryable<ZonificacionVenta> query,
        ConsultarZonificacionVentaFiltros filtros)
    {
        if (filtros.IdCompania.HasValue)
            query = query.Where(z => z.IdCompania == filtros.IdCompania.Value);

        if (filtros.IdZonificacionVenta.HasValue)
            query = query.Where(z => z.IdZonificacionVenta == filtros.IdZonificacionVenta.Value);

        if (filtros.IdUsuario.HasValue)
            query = query.Where(z => z.IdUsuario == filtros.IdUsuario.Value);

        if (filtros.IdLugar.HasValue)
            query = query.Where(z => z.IdLugar == filtros.IdLugar.Value);

        if (filtros.Activo.HasValue)
            query = query.Where(z => z.Activo == filtros.Activo.Value);

        if (filtros.FechaCreacionDesde.HasValue)
            query = query.Where(z => z.FechaCreacion >= filtros.FechaCreacionDesde.Value);

        if (filtros.FechaCreacionHasta.HasValue)
            query = query.Where(z => z.FechaCreacion <= filtros.FechaCreacionHasta.Value);

        if (filtros.IdsPerfilIncluidos is { Count: > 0 })
        {
            var idsPerfil = filtros.IdsPerfilIncluidos
                .Where(id => id != Guid.Empty)
                .Distinct()
                .ToList();
            if (idsPerfil.Count > 0)
            {
                var codGerente = IncentivosVentasZonificacionHelper.CodigoPerfilGerente;
                var codComisiona = IncentivosVentasZonificacionHelper.CodigoPerfilComisiona;
                var codVendedor = IncentivosVentasZonificacionHelper.CodigoPerfilVendedor;
                query = query.Where(z =>
                    (z.IdPerfil != null && idsPerfil.Contains(z.IdPerfil.Value))
                    || (z.IdPerfil == null
                        && z.CodigoPerfil != null
                        && (z.CodigoPerfil.Contains(codGerente)
                            || z.CodigoPerfil.Contains(codComisiona)
                            || z.CodigoPerfil.Contains(codVendedor))));
            }
        }

        return query;
    }
}
