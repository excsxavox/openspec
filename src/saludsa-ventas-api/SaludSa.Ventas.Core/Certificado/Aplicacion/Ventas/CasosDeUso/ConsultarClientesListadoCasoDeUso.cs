using System.Text;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using Entidades = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using EntidadesVenta = SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para consultar listado de clientes con información resumida
/// </summary>
public class ConsultarClientesListadoCasoDeUso
{
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IServicioUsuarios _servicioUsuarios;
    private readonly ILoggerPort _loggerEventGrid;

    public ConsultarClientesListadoCasoDeUso(
        IClienteRepositorio clienteRepositorio,
        IIntervinienteRepositorio intervinienteRepositorio,
        IVentaRepositorio ventaRepositorio,
        IServicioUsuarios servicioUsuarios,
        ILoggerPort loggerEventGrid)
    {
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _intervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _servicioUsuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta de listado de clientes
    /// </summary>
    public async Task<ConsultarClientesListadoResponse> EjecutarAsync(
        ConsultarClientesListadoRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Obtener clientes con filtros básicos
            var filtrosCliente = new ConsultarClientesFiltros();
            List<Entidades.Cliente> clientes;
            int totalRegistros;

            if (request.Pagina.HasValue && request.TamanoPagina.HasValue)
            {
                // Consulta paginada
                var (clientesPaginados, total) = await _clienteRepositorio.ConsultarAsync(
                    filtrosCliente,
                    request.Pagina.Value,
                    request.TamanoPagina.Value,
                    cancellationToken);
                clientes = clientesPaginados;
                totalRegistros = total;
            }
            else
            {
                // Consulta sin paginación
                clientes = await _clienteRepositorio.ConsultarTodosAsync(
                    filtrosCliente,
                    cancellationToken);
                totalRegistros = clientes.Count;
            }

            if (clientes.Count == 0)
            {
                return new ConsultarClientesListadoResponse
                {
                    Clientes = new List<ClienteListadoDto>(),
                    TotalRegistros = totalRegistros,
                    Pagina = request.Pagina,
                    TamanoPagina = request.TamanoPagina
                };
            }

            // Obtener intervinientes para todos los clientes
            var idsIntervinientes = clientes.Select(c => c.IdIntervinientes).ToList();
            var intervinientesDict = await ObtenerIntervinientesAsync(idsIntervinientes, cancellationToken);

            // Obtener ventas para determinar roles y sponsors
            var idsClientes = clientes.Select(c => c.IdClientes).ToList();
            var ventasPorCliente = await ObtenerVentasPorClientesAsync(idsClientes, cancellationToken);

            // Obtener sponsors únicos y sus nombres
            var idsCompaniasUnicos = ventasPorCliente
                .SelectMany(v => v.Select(venta => venta.IdCompania))
                .Distinct()
                .ToList();

            var nombresSponsorsDict = await ObtenerNombresSponsorsAsync(idsCompaniasUnicos, cancellationToken);

            // Construir lista de clientes listado
            var clientesListado = new List<ClienteListadoDto>();

            foreach (var cliente in clientes)
            {
                var interviniente = intervinientesDict.GetValueOrDefault(cliente.IdIntervinientes);
                if (interviniente == null)
                {
                    continue; // Saltar si no hay interviniente asociado
                }

                // Obtener ventas del cliente
                var ventasCliente = ventasPorCliente.GetValueOrDefault(cliente.IdClientes, new List<EntidadesVenta.Venta>());

                // Determinar rol (prioridad: Titular > Contratante)
                var rol = DeterminarRol(ventasCliente, cliente.IdClientes);

                // Obtener sponsor (del interviniente o de la primera venta)
                var idSponsor = interviniente.IdCompania;
                var nombreSponsor = nombresSponsorsDict.GetValueOrDefault(idSponsor) ?? $"Sponsor {idSponsor.ToString().Substring(0, 8)}";

                // Construir nombre completo
                var nombreCompleto = ConstruirNombreCompleto(interviniente);

                // Construir ubicación
                var ubicacion = ConstruirUbicacion(interviniente.IdCatProvincia, interviniente.IdCatCiudad);

                // Obtener tipo de identificador
                var tipoIdentificador = ObtenerTipoIdentificador(interviniente.IdCatTipoIdentificacion);

                // Calcular iniciales
                var iniciales = CalcularIniciales(interviniente);

                // Aplicar filtros si se proporcionan
                if (request.IdSponsor.HasValue && idSponsor != request.IdSponsor.Value)
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(request.Busqueda))
                {
                    var busquedaLower = request.Busqueda.ToLowerInvariant();
                    var coincide = nombreCompleto.ToLowerInvariant().Contains(busquedaLower) ||
                                   (interviniente.NumeroIdentificacion?.ToLowerInvariant().Contains(busquedaLower) ?? false) ||
                                   ubicacion.ToLowerInvariant().Contains(busquedaLower);
                    if (!coincide)
                    {
                        continue;
                    }
                }

                var clienteListado = new ClienteListadoDto(
                    Id: cliente.IdClientes.ToString(),
                    Nombre: nombreCompleto,
                    Identificador: interviniente.NumeroIdentificacion ?? string.Empty,
                    TipoIdentificador: tipoIdentificador,
                    Ubicacion: ubicacion,
                    Rol: rol,
                    Iniciales: iniciales,
                    IdSponsor: idSponsor.ToString(),
                    NombreSponsor: nombreSponsor,
                    Activo: cliente.Activo
                );

                clientesListado.Add(clienteListado);
            }

            return new ConsultarClientesListadoResponse
            {
                Clientes = clientesListado,
                TotalRegistros = clientesListado.Count, // Ajustar después de filtros
                Pagina = request.Pagina,
                TamanoPagina = request.TamanoPagina
            };
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar listado de clientes",
                ex,
                new Dictionary<string, string>
                {
                    { "Pagina", request.Pagina?.ToString() ?? "null" },
                    { "TamanoPagina", request.TamanoPagina?.ToString() ?? "null" },
                    { "IdSponsor", request.IdSponsor?.ToString() ?? "null" },
                    { "Busqueda", request.Busqueda ?? "null" },
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    /// <summary>
    /// Obtiene intervinientes por sus IDs
    /// </summary>
    private async Task<Dictionary<Guid, Interviniente>> ObtenerIntervinientesAsync(
        List<Guid> idsIntervinientes,
        CancellationToken cancellationToken)
    {
        var intervinientesDict = new Dictionary<Guid, Interviniente>();

        foreach (var idInterviniente in idsIntervinientes)
        {
            var interviniente = await _intervinienteRepositorio.ObtenerPorIdAsync(idInterviniente, cancellationToken);
            if (interviniente != null && interviniente.Activo)
            {
                intervinientesDict[idInterviniente] = interviniente;
            }
        }

        return intervinientesDict;
    }

    /// <summary>
    /// Obtiene ventas agrupadas por cliente
    /// </summary>
    private async Task<Dictionary<Guid, List<EntidadesVenta.Venta>>> ObtenerVentasPorClientesAsync(
        List<Guid> idsClientes,
        CancellationToken cancellationToken)
    {
        var ventasPorCliente = new Dictionary<Guid, List<EntidadesVenta.Venta>>();

        // Obtener ventas donde el cliente es contratante o titular
        var filtrosVentas = new ConsultarVentasFiltros(IdsClientes: idsClientes);
        var ventas = await _ventaRepositorio.ConsultarTodosAsync(filtrosVentas, cancellationToken);

        foreach (var venta in ventas)
        {
            // Agregar a contratante
            if (venta.IdClienteTipoContratante != Guid.Empty)
            {
                if (!ventasPorCliente.ContainsKey(venta.IdClienteTipoContratante))
                {
                    ventasPorCliente[venta.IdClienteTipoContratante] = new List<EntidadesVenta.Venta>();
                }
                ventasPorCliente[venta.IdClienteTipoContratante].Add(venta);
            }

            // Agregar a titular
            if (venta.IdClienteTipoTitular != Guid.Empty && venta.IdClienteTipoTitular != venta.IdClienteTipoContratante)
            {
                if (!ventasPorCliente.ContainsKey(venta.IdClienteTipoTitular))
                {
                    ventasPorCliente[venta.IdClienteTipoTitular] = new List<EntidadesVenta.Venta>();
                }
                ventasPorCliente[venta.IdClienteTipoTitular].Add(venta);
            }
        }

        return ventasPorCliente;
    }

    /// <summary>
    /// Obtiene nombres de sponsors por sus IDs de compañía
    /// </summary>
    private async Task<Dictionary<Guid, string>> ObtenerNombresSponsorsAsync(
        List<Guid> idsCompanias,
        CancellationToken cancellationToken)
    {
        var nombresSponsorsDict = new Dictionary<Guid, string>();

        // Por ahora usar un nombre genérico basado en el ID
        // En el futuro se puede consultar el catálogo de empresas vía gRPC
        foreach (var idCompania in idsCompanias)
        {
            nombresSponsorsDict[idCompania] = $"Sponsor {idCompania.ToString().Substring(0, 8)}";
        }

        return nombresSponsorsDict;
    }

    /// <summary>
    /// Determina el rol del cliente basado en sus ventas
    /// </summary>
    private static string DeterminarRol(
        List<EntidadesVenta.Venta> ventas,
        Guid idCliente)
    {
        if (ventas.Count == 0)
        {
            return "Sin rol";
        }

        // Prioridad: Titular > Contratante
        var esTitular = ventas.Any(v => v.IdClienteTipoTitular == idCliente);
        var esContratante = ventas.Any(v => v.IdClienteTipoContratante == idCliente);

        if (esTitular)
        {
            return "Titular";
        }

        if (esContratante)
        {
            return "Contratante";
        }

        return "Sin rol";
    }

    /// <summary>
    /// Construye el nombre completo del interviniente
    /// </summary>
    private static string ConstruirNombreCompleto(Interviniente interviniente)
    {
        if (!string.IsNullOrWhiteSpace(interviniente.RazonSocial))
        {
            return interviniente.RazonSocial;
        }

        var partes = new List<string>();
        if (!string.IsNullOrWhiteSpace(interviniente.Nombres))
        {
            partes.Add(interviniente.Nombres);
        }
        if (!string.IsNullOrWhiteSpace(interviniente.Apellidos))
        {
            partes.Add(interviniente.Apellidos);
        }

        return partes.Count > 0 ? string.Join(" ", partes) : "Sin nombre";
    }

    /// <summary>
    /// Construye la ubicación desde provincia y ciudad
    /// </summary>
    private static string ConstruirUbicacion(string idCatProvincia, string idCatCiudad)
    {
        var provincia = !string.IsNullOrWhiteSpace(idCatProvincia) ? idCatProvincia : "N/A";
        var ciudad = !string.IsNullOrWhiteSpace(idCatCiudad) ? idCatCiudad : "N/A";
        return $"{ciudad}, {provincia} - Ecuador";
    }

    /// <summary>
    /// Obtiene el tipo de identificador legible
    /// </summary>
    private static string ObtenerTipoIdentificador(string idCatTipoIdentificacion)
    {
        if (string.IsNullOrWhiteSpace(idCatTipoIdentificacion))
        {
            return "N/A";
        }

        var tipoUpper = idCatTipoIdentificacion.ToUpperInvariant();
        if (tipoUpper.Contains("CEDULA") || tipoUpper.Contains("CI"))
        {
            return "CI";
        }
        if (tipoUpper.Contains("RUC"))
        {
            return "RUC";
        }
        if (tipoUpper.Contains("PASAPORTE") || tipoUpper.Contains("PAS"))
        {
            return "PAS";
        }

        return idCatTipoIdentificacion;
    }

    /// <summary>
    /// Calcula las iniciales del interviniente
    /// </summary>
    private static string CalcularIniciales(Interviniente interviniente)
    {
        if (!string.IsNullOrWhiteSpace(interviniente.RazonSocial))
        {
            // Para empresas, usar las primeras letras de cada palabra
            var palabras = interviniente.RazonSocial
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Take(2)
                .Select(p => p.Length > 0 ? p[0].ToString().ToUpperInvariant() : "")
                .Where(i => !string.IsNullOrEmpty(i))
                .ToList();

            return palabras.Count > 0 ? string.Join("", palabras) : "??";
        }

        // Para personas, usar primera letra de nombres y apellidos
        var iniciales = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(interviniente.Nombres))
        {
            iniciales.Append(interviniente.Nombres.Trim()[0].ToString().ToUpperInvariant());
        }
        if (!string.IsNullOrWhiteSpace(interviniente.Apellidos))
        {
            iniciales.Append(interviniente.Apellidos.Trim()[0].ToString().ToUpperInvariant());
        }

        return iniciales.Length > 0 ? iniciales.ToString() : "??";
    }
}
