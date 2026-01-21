using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de dominio para actividad reciente
/// </summary>
public class ServicioActividadReciente : IServicioActividadReciente
{
    private readonly IVentaRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public ServicioActividadReciente(
        IVentaRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<IEnumerable<ActividadReciente>> ObtenerActividadesAsync(
        Guid? idCliente,
        Guid? idVendedor,
        int limite,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Construir filtros según los parámetros recibidos
            var filtros = new ConsultarVentasFiltros(
                IdCliente: idCliente,
                IdVendedor: idVendedor
            );

            // Consultar ventas más recientes
            var ventas = await _repositorio.ConsultarTodosAsync(filtros, cancellationToken);

            // Ordenar por fecha de creación descendente y tomar el límite
            var ventasRecientes = ventas
                .OrderByDescending(v => v.FechaCreacion)
                .Take(limite)
                .ToList();

            // Transformar entidades de venta a entidades de dominio de actividad
            return ventasRecientes.Select(v => new ActividadReciente
            {
                IdVenta = v.IdVentas,
                FechaCreacion = v.FechaCreacion,
                IdCatEstado = v.IdCatEstado,
                IdCatPeriodicidadPago = v.IdCatPeriodicidadPago,
                IdPlan = v.IdPlan,
                IdCompania = v.IdCompania
            });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener actividades recientes desde el servicio",
                ex,
                new Dictionary<string, string>
                {
                    { "IdCliente", idCliente?.ToString() ?? "null" },
                    { "IdVendedor", idVendedor?.ToString() ?? "null" },
                    { "Limite", limite.ToString() },
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }
}
