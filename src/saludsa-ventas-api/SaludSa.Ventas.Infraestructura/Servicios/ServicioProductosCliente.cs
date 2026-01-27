using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Infraestructura.DbContext;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de dominio para obtener productos del cliente
/// </summary>
public class ServicioProductosCliente : IServicioProductosCliente
{
    private readonly VentasDbContext _context;
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public ServicioProductosCliente(
        VentasDbContext context,
        IVentaRepositorio ventaRepositorio,
        IIntervinienteRepositorio intervinienteRepositorio,
        IClienteRepositorio clienteRepositorio,
        ILoggerPort loggerEventGrid)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _intervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<IEnumerable<ProductoClienteDominio>> ObtenerProductosAsync(
        string? numeroIdentificacion,
        Guid? idCliente,
        bool soloActivos,
        CancellationToken cancellationToken = default)
    {
        try
        {
            Guid? idClienteConsulta = null;

            // Si se proporciona número de identificación, buscar el cliente
            if (!string.IsNullOrWhiteSpace(numeroIdentificacion))
            {
                var interviniente = await _intervinienteRepositorio.ObtenerPorNumeroIdentificacionAsync(
                    numeroIdentificacion.Trim(), cancellationToken);

                if (interviniente != null && interviniente.Activo)
                {
                    var cliente = await _clienteRepositorio.ObtenerPorIdIntervinienteAsync(
                        interviniente.IdIntervinientes, cancellationToken);

                    if (cliente != null && cliente.Activo)
                    {
                        idClienteConsulta = cliente.IdClientes;
                    }
                }
            }
            else if (idCliente.HasValue)
            {
                idClienteConsulta = idCliente.Value;
            }

            if (!idClienteConsulta.HasValue)
            {
                return Enumerable.Empty<ProductoClienteDominio>();
            }

            // Consultar ventas donde el cliente es contratante o titular
            var filtros = new ConsultarVentasFiltros(
                IdCliente: idClienteConsulta.Value
            );

            var ventas = await _ventaRepositorio.ConsultarTodosAsync(filtros, cancellationToken);

            // Filtrar por activas si se solicita
            if (soloActivos)
            {
                ventas = ventas.Where(v => v.Activo).ToList();
            }

            // Obtener documentos (certificados) para cada venta
            var productos = new List<ProductoClienteDominio>();

            foreach (var venta in ventas)
            {
                // Obtener el primer certificado de la venta
                var documento = await _context.Documentos
                    .AsNoTracking()
                    .Where(d => d.IdVentas == venta.IdVentas && d.Activo)
                    .OrderByDescending(d => d.FechaCreacion)
                    .FirstOrDefaultAsync(cancellationToken);

                var producto = new ProductoClienteDominio
                {
                    IdVenta = venta.IdVentas,
                    IdPlan = venta.IdPlan,
                    IdCompania = venta.IdCompania,
                    Monto = venta.Monto,
                    IdCatPeriodicidadPago = venta.IdCatPeriodicidadPago,
                    IdCatEstado = venta.IdCatEstado,
                    Activo = venta.Activo,
                    FechaCreacion = venta.FechaCreacion,
                    FechaVenta = venta.FechaVenta,
                    IdClienteTipoContratante = venta.IdClienteTipoContratante,
                    IdClienteTipoTitular = venta.IdClienteTipoTitular,
                    IdClienteConsulta = idClienteConsulta.Value,
                    NumeroCertificado = documento?.NumeroCertificado
                };

                productos.Add(producto);
            }

            return productos.OrderByDescending(p => p.FechaCreacion);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener productos del cliente",
                ex,
                new Dictionary<string, string>
                {
                    { "NumeroIdentificacion", numeroIdentificacion ?? "null" },
                    { "IdCliente", idCliente?.ToString() ?? "null" },
                    { "SoloActivos", soloActivos.ToString() },
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }
}
