using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaludSa.Digitalizacion.Core.Aplicacion.Contratos;
using SaludSa.Digitalizacion.Core.Dominio.Entidades;
using SaludSa.Digitalizacion.Core.Puertos.Salida;
using SaludSa.Digitalizacion.Infraestructura.Persistencia;

namespace SaludSa.Digitalizacion.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de registros de digitalización
/// </summary>
public class RegistroDigitalizacionRepositorio : IRegistroDigitalizacionRepositorio
{
    private readonly DigitalizacionContextoDb _contexto;
    private readonly ILogger<RegistroDigitalizacionRepositorio> _logger;

    public RegistroDigitalizacionRepositorio(
        DigitalizacionContextoDb contexto,
        ILogger<RegistroDigitalizacionRepositorio> logger)
    {
        _contexto = contexto;
        _logger = logger;
    }

    public async Task<(List<RegistroDigitalizacion> registros, int total)> BuscarAsync(
        BuscarRegistrosSolicitud solicitud,
        Guid? idSponsorFiltro,
        Guid? idAgenciaFiltro,
        Guid? idRegionFiltro,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = _contexto.RegistrosDigitalizacion.AsQueryable();

            // Filtro por Sponsor (aplicado según perfil)
            if (idSponsorFiltro.HasValue)
            {
                query = query.Where(r => r.IdSponsor == idSponsorFiltro.Value);
            }

            // Filtro por Agencia (para digitadores)
            if (idAgenciaFiltro.HasValue)
            {
                query = query.Where(r => r.IdAgencia == idAgenciaFiltro.Value);
            }

            // Filtro por Región (aplicado según perfil o solicitado)
            if (idRegionFiltro.HasValue)
            {
                query = query.Where(r => r.IdRegion == idRegionFiltro.Value);
            }
            else if (solicitud.IdRegion.HasValue)
            {
                query = query.Where(r => r.IdRegion == solicitud.IdRegion.Value);
            }

            // Filtro por fechas
            if (solicitud.FechaDesde.HasValue)
            {
                query = query.Where(r => r.FechaVenta >= solicitud.FechaDesde.Value);
            }

            if (solicitud.FechaHasta.HasValue)
            {
                query = query.Where(r => r.FechaVenta <= solicitud.FechaHasta.Value);
            }

            // Filtro por identificación del cliente
            if (!string.IsNullOrWhiteSpace(solicitud.IdentificacionCliente))
            {
                query = query.Where(r => r.IdentificacionCliente == solicitud.IdentificacionCliente);
            }

            // Filtro por Producto
            if (!string.IsNullOrWhiteSpace(solicitud.Producto))
            {
                query = query.Where(r => r.Producto != null && r.Producto.Contains(solicitud.Producto));
            }

            // Filtro por Escaneado (código de digitalización)
            if (!string.IsNullOrWhiteSpace(solicitud.CodigoEscaneado))
            {
                query = query.Where(r => r.CodigoDigitalizacion != null && r.CodigoDigitalizacion.Contains(solicitud.CodigoEscaneado));
            }

            // Filtro por Estado
            if (!string.IsNullOrWhiteSpace(solicitud.Estado))
            {
                query = query.Where(r => r.Estado == solicitud.Estado);
            }

            // Contar total
            var total = await query.CountAsync(cancellationToken);

            // Ordenar y paginar
            query = query.OrderByDescending(r => r.FechaVenta ?? r.FechaCreacion);

            var skip = (solicitud.Pagina - 1) * solicitud.TamañoPagina;
            var registros = await query
                .Skip(skip)
                .Take(solicitud.TamañoPagina)
                .ToListAsync(cancellationToken);

            return (registros, total);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al buscar registros de digitalización");
            throw;
        }
    }

    public async Task<RegistroDigitalizacion?> ObtenerPorIdAsync(
        Guid idRegistro,
        CancellationToken cancellationToken = default)
    {
        return await _contexto.RegistrosDigitalizacion
            .Include(r => r.Documentos)
            .FirstOrDefaultAsync(r => r.IdRegistro == idRegistro, cancellationToken);
    }

    public async Task<RegistroDigitalizacion> CrearAsync(
        RegistroDigitalizacion registro,
        CancellationToken cancellationToken = default)
    {
        _contexto.RegistrosDigitalizacion.Add(registro);
        await _contexto.SaveChangesAsync(cancellationToken);
        return registro;
    }

    public async Task ActualizarAsync(
        RegistroDigitalizacion registro,
        CancellationToken cancellationToken = default)
    {
        _contexto.RegistrosDigitalizacion.Update(registro);
        await _contexto.SaveChangesAsync(cancellationToken);
    }
}
