using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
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
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly IServicioUsuarios _servicioUsuarios;
    private readonly ILoggerPort _loggerEventGrid;

    public ConsultarVentasConClienteCasoDeUso(
        IVentaRepositorio ventaRepositorio,
        IClienteRepositorio clienteRepositorio,
        IServicioCatalogos servicioCatalogos,
        IServicioUsuarios servicioUsuarios,
        ILoggerPort loggerEventGrid)
    {
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _servicioUsuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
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
            var ventasConCliente = await MapearVentasConClienteAsync(ventas, idCompania, cancellationToken);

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
    /// Mapea las ventas agregando información de clientes y catálogos
    /// Optimizado para evitar consultas N+1 usando Include
    /// </summary>
    private async Task<List<VentaConClienteDto>> MapearVentasConClienteAsync(
        List<EntidadesVenta.Venta> ventas,
        Guid? idCompania,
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

        // Obtener información de catálogos (productos, grupos de productos y planes)
        // Usar un sponsorId por defecto (9L es el valor común en el sistema)
        const long sponsorIdDefault = 9L;
        var planesCompletosDict = await _servicioCatalogos.ObtenerPlanesCompletosAsync(
            sponsorIdDefault,
            cancellationToken);

        // Crear diccionarios para búsqueda rápida por ID
        var productosDict = planesCompletosDict.Values
            .Where(p => p.ProductoId > 0)
            .GroupBy(p => p.ProductoId)
            .ToDictionary(g => g.Key, g => g.First().ProductoNombre ?? string.Empty);

        var gruposProductoDict = planesCompletosDict.Values
            .Where(p => p.GrupoProductoId.HasValue && p.GrupoProductoId.Value > 0)
            .GroupBy(p => p.GrupoProductoId!.Value)
            .ToDictionary(g => g.Key, g => g.First().GrupoProductoNombre ?? string.Empty);

        // Obtener todos los IDs únicos de zonas y lugares para optimizar las consultas
        var idsZonas = ventas
            .Where(v => v.IdJerarquiaZona != Guid.Empty)
            .Select(v => v.IdJerarquiaZona)
            .Distinct()
            .ToList();

        var idsLugares = ventas
            .Where(v => v.IdLugar != Guid.Empty)
            .Select(v => v.IdLugar)
            .Distinct()
            .ToList();

        // Obtener nombres de zonas y lugares
        // Primero intentar desde el catálogo de zonificación, luego desde usuarios si es necesario
        var (nombresZonasDictCatalogo, nombresLugaresDictCatalogo) = await _servicioCatalogos.ObtenerNombresZonificacionAsync(
            idsZonas,
            idsLugares,
            sponsorIdDefault, // Reutilizar la constante definida arriba
            cancellationToken);

        // Si el catálogo no devolvió nombres (porque usa IDs numéricos diferentes a los GUIDs),
        // obtener desde el servicio de usuarios que maneja las jerarquías con GUIDs
        var nombresZonasDict = nombresZonasDictCatalogo.Count > 0 
            ? nombresZonasDictCatalogo 
            : await _servicioUsuarios.ObtenerNombresZonasAsync(idsZonas, idCompania, cancellationToken);

        var nombresLugaresDict = nombresLugaresDictCatalogo.Count > 0 
            ? nombresLugaresDictCatalogo 
            : await _servicioUsuarios.ObtenerNombresLugaresAsync(idsLugares, idCompania, cancellationToken);

        // Mapear ventas con información de clientes, catálogos, zonas y lugares
        var ventasConCliente = new List<VentaConClienteDto>();

        foreach (var venta in ventas)
        {
            var cliente = clientesDict.GetValueOrDefault(venta.IdClienteTipoTitular);
            var nombreCliente = ObtenerNombreCliente(cliente);

            // Obtener información de catálogos
            var nombreProducto = venta.IdProducto > 0 && productosDict.TryGetValue(venta.IdProducto, out var prodNombre)
                ? prodNombre
                : null;

            var nombreGrupoProducto = venta.IdGrupoProducto > 0 && gruposProductoDict.TryGetValue(venta.IdGrupoProducto, out var grupoNombre)
                ? grupoNombre
                : null;

            var nombrePlan = venta.IdPlan > 0 && planesCompletosDict.TryGetValue(venta.IdPlan, out var planInfo)
                ? planInfo.PlanNombre
                : null;

            // Obtener nombres de zona y lugar desde el servicio de usuarios
            var nombreZona = venta.IdJerarquiaZona != Guid.Empty && nombresZonasDict.TryGetValue(venta.IdJerarquiaZona, out var zonaNombre)
                ? zonaNombre
                : null;

            var nombreLugar = venta.IdLugar != Guid.Empty && nombresLugaresDict.TryGetValue(venta.IdLugar, out var lugarNombre)
                ? lugarNombre
                : null;

            var ventaConCliente = new VentaConClienteDto(
                IdVentas: venta.IdVentas,
                IdProducto: venta.IdProducto,                    // ID del catálogo Producto
                NombreProducto: nombreProducto,                  // Nombre del producto (obtenido del catálogo)
                FechaVenta: venta.FechaVenta,                    // Fecha de la venta
                IdGrupoProducto: venta.IdGrupoProducto,         // ID del catálogo GrupoPlan
                NombreGrupoProducto: nombreGrupoProducto,        // Nombre del grupo de producto (obtenido del catálogo)
                IdPlan: venta.IdPlan,                            // ID del catálogo Plan
                NombrePlan: nombrePlan,                          // Nombre del plan (obtenido del catálogo)
                IdVendedor: venta.IdVendedor,                   // ID del vendedor
                NombreVendedor: venta.UsuarioCreacion,          // Nombre del vendedor (es el mismo que UsuarioCreacion)
                IdCliente: venta.IdClienteTipoTitular,          // ID del cliente
                NombreCliente: nombreCliente,                    // Nombre del cliente (si existe relación)
                IdCatEstado: venta.IdCatEstado,                 // Estado de la venta
                IdJerarquiaZona: venta.IdJerarquiaZona,         // ID de jerarquía de zona
                NombreJerarquiaZona: nombreZona,                // Nombre de jerarquía de zona (obtenido del servicio de usuarios)
                IdLugar: venta.IdLugar,                         // ID de lugar
                NombreLugar: nombreLugar);                       // Nombre del lugar (obtenido del servicio de usuarios)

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
