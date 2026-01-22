using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using EntidadesVenta = SaludSa.Ventas.Core.Certificado.Entidades;
using EntidadesCliente = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para consultar ventas con información de clientes
/// </summary>
public class ConsultarVentasConClienteCasoDeUso
{
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public ConsultarVentasConClienteCasoDeUso(
        IVentaRepositorio ventaRepositorio,
        IClienteRepositorio clienteRepositorio,
        ILoggerPort loggerEventGrid)
    {
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta de ventas con información de clientes
    /// </summary>
    public async Task<RespuestaConsultaRepositorio<VentaConClienteDto>> EjecutarAsync(
        ConsultarVentasRequest request,
        Guid? idCompania,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Convertir request a filtros del repositorio
            var filtros = new ConsultarVentasFiltros(
                IdCompania: idCompania,
                IdVentas: request.IdVentas,
                IdCliente: request.IdCliente,
                IdsClientes: request.IdsClientes,
                IdInterviniente: request.IdInterviniente,
                IdCatEtapa: request.IdCatEtapa,
                IdCatEstado: request.IdCatEstado,
                IdCatTipoVenta: request.IdCatTipoVenta,
                IdVendedor: request.IdVendedor,
                IdGrupoProducto: request.IdGrupoProducto,
                IdProducto: request.IdProducto,
                IdPlan: request.IdPlan,
                MontoMinimo: request.MontoMinimo,
                MontoMaximo: request.MontoMaximo,
                FechaCreacionDesde: request.FechaCreacionDesde,
                FechaCreacionHasta: request.FechaCreacionHasta);

            // Logging detallado de filtros aplicados
            _loggerEventGrid.Info("Filtros aplicados para consulta de ventas", new Dictionary<string, string>
            {
                { "IdCompania", idCompania?.ToString() ?? "null" },
                { "IdCatEstado", request.IdCatEstado ?? "null" },
                { "IdVentas", request.IdVentas?.ToString() ?? "null" },
                { "IdCliente", request.IdCliente?.ToString() ?? "null" },
                { "IdVendedor", request.IdVendedor?.ToString() ?? "null" },
                { "Pagina", pagina?.ToString() ?? "null" },
                { "TamanoPagina", tamanoPagina?.ToString() ?? "null" }
            });

            List<EntidadesVenta.Venta> ventas;
            int totalRegistros = 0;

            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                // Consulta paginada
                var resultado = await _ventaRepositorio.ConsultarAsync(
                    filtros,
                    pagina.Value,
                    tamanoPagina.Value,
                    cancellationToken);
                ventas = resultado.Datos;
                totalRegistros = resultado.TotalRegistros;
            }
            else
            {
                // Consulta sin paginación
                ventas = await _ventaRepositorio.ConsultarTodosAsync(
                    filtros,
                    cancellationToken);
                totalRegistros = ventas.Count;
            }

            // Logging de resultados obtenidos
            _loggerEventGrid.Info("Resultados de consulta de ventas", new Dictionary<string, string>
            {
                { "TotalVentasObtenidas", ventas.Count.ToString() },
                { "TotalRegistros", totalRegistros.ToString() },
                { "IdsVentas", string.Join(", ", ventas.Select(v => v.IdVentas.ToString()).Take(10)) }
            });

            // Obtener información de clientes para todas las ventas (optimizado)
            var ventasConCliente = await MapearVentasConClienteAsync(ventas, cancellationToken);

            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                return RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                    datos: ventasConCliente,
                    totalRegistros: totalRegistros,
                    pagina: pagina.Value,
                    tamanoPagina: tamanoPagina.Value);
            }
            else
            {
                return RespuestaConsultaRepositorio<VentaConClienteDto>.SinPaginacion(ventasConCliente);
            }
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar ventas con cliente",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    /// <summary>
    /// Mapea las ventas agregando información de clientes
    /// Optimizado para evitar consultas N+1 usando Include
    /// </summary>
    private async Task<List<VentaConClienteDto>> MapearVentasConClienteAsync(
        List<EntidadesVenta.Venta> ventas,
        CancellationToken cancellationToken)
    {
        if (ventas.Count == 0)
        {
            return new List<VentaConClienteDto>();
        }

        // Obtener todos los IDs de clientes únicos
        var idsClientes = ventas
            .Select(v => v.IdClienteTipoTitular)
            .Distinct()
            .ToList();

        // Cargar todos los clientes con sus intervinientes de una vez (optimizado)
        var clientesConInterviniente = await _clienteRepositorio.ObtenerPorIdsConIntervinienteAsync(
            idsClientes,
            cancellationToken);

        var clientesDict = clientesConInterviniente
            .ToDictionary(c => c.IdClientes, c => c);

        // Mapear ventas con información de clientes
        var ventasConCliente = new List<VentaConClienteDto>();

        foreach (var venta in ventas)
        {
            var cliente = clientesDict.GetValueOrDefault(venta.IdClienteTipoTitular);
            var nombreCliente = ObtenerNombreCliente(cliente);

            // Para catálogos solo devolvemos IDs (IdProducto, IdGrupoProducto, IdPlan)
            // Para relaciones devolvemos nombre si existe, sino solo el ID
            var ventaConCliente = new VentaConClienteDto(
                IdVentas: venta.IdVentas,
                IdProducto: venta.IdProducto,                    // ID del catálogo Producto
                FechaVenta: venta.FechaVenta,                    // Fecha de la venta
                IdGrupoProducto: venta.IdGrupoProducto,         // ID del catálogo GrupoPlan
                IdPlan: venta.IdPlan,                            // ID del catálogo Plan
                IdVendedor: venta.IdVendedor,                   // ID del vendedor
                NombreVendedor: null,                            // Nombre del vendedor (si existe relación, se puede obtener de servicio de usuarios)
                IdCliente: venta.IdClienteTipoTitular,          // ID del cliente
                NombreCliente: nombreCliente,                    // Nombre del cliente (si existe relación)
                IdCatEstado: venta.IdCatEstado);                 // Estado de la venta

            ventasConCliente.Add(ventaConCliente);
        }

        return ventasConCliente;
    }

    /// <summary>
    /// Obtiene el nombre del cliente desde el interviniente
    /// </summary>
    private static string? ObtenerNombreCliente(EntidadesCliente.Cliente? cliente)
    {
        if (cliente?.Interviniente == null)
        {
            return null;
        }

        var interviniente = cliente.Interviniente;

        // Si es persona natural, usar nombres y apellidos
        if (!string.IsNullOrWhiteSpace(interviniente.Nombres) || 
            !string.IsNullOrWhiteSpace(interviniente.Apellidos))
        {
            return $"{interviniente.Nombres} {interviniente.Apellidos}".Trim();
        }

        // Si es empresa, usar razón social
        if (!string.IsNullOrWhiteSpace(interviniente.RazonSocial))
        {
            return interviniente.RazonSocial;
        }

        return null;
    }
}
