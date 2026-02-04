using System.Text;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using Venta = SaludSa.Ventas.Core.Certificado.Entidades.Venta;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para consultar listado de clientes con información resumida
/// </summary>
public class ConsultarClientesListadoCasoDeUso
{
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly ILoggerPort _loggerEventGrid;

    public ConsultarClientesListadoCasoDeUso(
        IClienteRepositorio clienteRepositorio,
        IIntervinienteRepositorio intervinienteRepositorio,
        IVentaRepositorio ventaRepositorio,
        IServicioUsuarios servicioUsuarios,
        IServicioCatalogos servicioCatalogos,
        ILoggerPort loggerEventGrid)
    {
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _intervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta de listado de clientes
    /// </summary>
    public async Task<ConsultarClientesListadoResponse> EjecutarAsync(
        ConsultarClientesListadoRequest request,
        CancellationToken cancellationToken = default)
    {
        Console.WriteLine($"[DEBUG] ConsultarClientesListadoCasoDeUso.EjecutarAsync - INICIO");
        Console.WriteLine($"[DEBUG] Request - Pagina: {request.Pagina}, TamanoPagina: {request.TamanoPagina}, IdSponsor: {request.IdSponsor}, Busqueda: {request.Busqueda ?? "null"}");
        
        try
        {
            Console.WriteLine($"[DEBUG] Paso 1: ObtenerClientesConIntervinientesAsync - INICIO");
            // Obtener clientes con intervinientes incluidos en una sola consulta
            var (clientes, totalRegistros, intervinientesDict) = await ObtenerClientesConIntervinientesAsync(request, cancellationToken);
            Console.WriteLine($"[DEBUG] Paso 1: ObtenerClientesConIntervinientesAsync - FIN. Clientes: {clientes.Count}, TotalRegistros: {totalRegistros}");
            
            if (clientes.Count == 0)
            {
                Console.WriteLine($"[DEBUG] No hay clientes, retornando lista vacía");
                return new ConsultarClientesListadoResponse
                {
                    Clientes = new List<ClienteListadoDto>(),
                    TotalRegistros = totalRegistros,
                    Pagina = request.Pagina,
                    TamanoPagina = request.TamanoPagina
                };
            }
            
            Console.WriteLine($"[DEBUG] Paso 2: ObtenerVentasPorClientesAsync - INICIO. IdsClientes: {clientes.Count}");
            // Obtener ventas para determinar roles y sponsors
            var idsClientes = clientes.Select(c => c.IdClientes).ToList();
            var ventasPorCliente = await ObtenerVentasPorClientesAsync(idsClientes, request.IdSponsor, cancellationToken);
            Console.WriteLine($"[DEBUG] Paso 2: ObtenerVentasPorClientesAsync - FIN. VentasPorCliente: {ventasPorCliente.Count}");
            
            Console.WriteLine($"[DEBUG] Paso 3: ObtenerNombresSponsorsAsync - INICIO");
            // Obtener sponsors únicos y sus nombres
            var idsCompaniasUnicos = ventasPorCliente
                .Values
                .SelectMany(ventas => ventas.Select(venta => venta.IdCompania))
                .Distinct()
                .ToList();
            var nombresSponsorsDict = ObtenerNombresSponsorsAsync(idsCompaniasUnicos);
            Console.WriteLine($"[DEBUG] Paso 3: ObtenerNombresSponsorsAsync - FIN. IdsCompanias: {idsCompaniasUnicos.Count}");
            
            Console.WriteLine($"[DEBUG] Paso 4: ConstruirClientesListadoAsync - INICIO");
            // Construir lista de clientes listado
            var clientesListado = await ConstruirClientesListadoAsync(
                clientes,
                intervinientesDict,
                ventasPorCliente,
                nombresSponsorsDict,
                request,
                cancellationToken);
            Console.WriteLine($"[DEBUG] Paso 4: ConstruirClientesListadoAsync - FIN. ClientesListado: {clientesListado.Count}");
            
            Console.WriteLine($"[DEBUG] ConsultarClientesListadoCasoDeUso.EjecutarAsync - FIN EXITOSO");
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
            Console.WriteLine($"[DEBUG] ERROR en EjecutarAsync: {ex.Message}");
            Console.WriteLine($"[DEBUG] StackTrace: {ex.StackTrace}");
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
    /// Obtiene clientes con intervinientes incluidos en una sola consulta LINQ usando Include
    /// Usa métodos del repositorio que siempre incluyen Interviniente para optimizar en un solo SELECT
    /// </summary>
    private async Task<(List<Cliente.Dominio.Entidades.Cliente> Clientes, int TotalRegistros, Dictionary<Guid, Interviniente> IntervinientesDict)> ObtenerClientesConIntervinientesAsync(
        ConsultarClientesListadoRequest request,
        CancellationToken cancellationToken)
    {
        Console.WriteLine($"[DEBUG] ObtenerClientesConIntervinientesAsync - INICIO");
        var filtrosCliente = new ConsultarClientesFiltros();
        
        List<Cliente.Dominio.Entidades.Cliente> clientes;
        int totalRegistros;

        if (request.Pagina.HasValue && request.TamanoPagina.HasValue)
        {
            Console.WriteLine($"[DEBUG] Usando ConsultarConIntervinienteAsync con paginación - Pagina: {request.Pagina.Value}, TamanoPagina: {request.TamanoPagina.Value}");
            // Limitar tamaño de página a máximo 100 para pruebas
            var tamanoPaginaLimitado = Math.Min(request.TamanoPagina.Value, 100);
            Console.WriteLine($"[DEBUG] Tamaño de página limitado a: {tamanoPaginaLimitado} (para pruebas)");
            
            // Usar método que siempre incluye Interviniente en un solo SELECT
            var (clientesPaginados, total) = await _clienteRepositorio.ConsultarConIntervinienteAsync(
                filtrosCliente,
                request.Pagina.Value,
                tamanoPaginaLimitado,
                cancellationToken);
            
            // Filtrar solo clientes activos
            clientes = clientesPaginados
                .Where(c => c.Activo)
                .ToList();
            totalRegistros = total;
            Console.WriteLine($"[DEBUG] ConsultarConIntervinienteAsync completado - Clientes obtenidos: {clientesPaginados.Count}, Clientes activos: {clientes.Count}, Total: {total}");
        }
        else
        {
            Console.WriteLine($"[DEBUG] Usando ConsultarTodosConIntervinienteAsync sin paginación");
            // Usar método que siempre incluye Interviniente en un solo SELECT
            var todosClientes = await _clienteRepositorio.ConsultarTodosConIntervinienteAsync(
                filtrosCliente,
                cancellationToken);
            
            // LIMITAR A 100 CLIENTES ACTIVOS PARA PRUEBAS
            Console.WriteLine($"[DEBUG] Filtrando solo clientes activos y limitando a 100 para pruebas");
            clientes = todosClientes
                .Where(c => c.Activo)
                .Take(100)
                .ToList();
            totalRegistros = todosClientes.Count(c => c.Activo); // Total real de activos
            Console.WriteLine($"[DEBUG] ConsultarTodosConIntervinienteAsync completado - Clientes obtenidos: {todosClientes.Count}, Clientes activos totales: {totalRegistros}, Limitados a: {clientes.Count}");
        }

        // Extraer intervinientes de los clientes ya cargados usando LINQ Select en una sola operación en memoria
        // Los intervinientes ya vienen cargados gracias al Include en el repositorio
        Console.WriteLine($"[DEBUG] Extrayendo intervinientes del diccionario");
        var intervinientesDict = clientes
            .Where(c => c.Interviniente != null)
            .Select(c => new { c.IdIntervinientes, c.Interviniente })
            .ToDictionary(x => x.IdIntervinientes, x => x.Interviniente!);
        Console.WriteLine($"[DEBUG] ObtenerClientesConIntervinientesAsync - FIN. Intervinientes: {intervinientesDict.Count}");

        return (clientes, totalRegistros, intervinientesDict);
    }

    /// <summary>
    /// Construye la lista de clientes listado aplicando filtros
    /// </summary>
    private async Task<List<ClienteListadoDto>> ConstruirClientesListadoAsync(
        List<Cliente.Dominio.Entidades.Cliente> clientes,
        Dictionary<Guid, Interviniente> intervinientesDict,
        Dictionary<Guid, List<Venta>> ventasPorCliente,
        Dictionary<Guid, string> nombresSponsorsDict,
        ConsultarClientesListadoRequest request,
        CancellationToken cancellationToken)
    {
        Console.WriteLine($"[DEBUG] ConstruirClientesListadoAsync - INICIO. Clientes: {clientes.Count}");
        
        // LIMITAR A 100 CLIENTES ACTIVOS PARA PRUEBAS (medida adicional de seguridad)
        const int limitePruebas = 30;
        var clientesProcesar = clientes
            .Where(c => c.Activo)
            .Take(limitePruebas)
            .ToList();
        
        Console.WriteLine($"[DEBUG] Clientes a procesar (activos, limitados a {limitePruebas}): {clientesProcesar.Count}");
        
        var clientesListado = new List<ClienteListadoDto>();
        int contador = 0;
        foreach (var cliente in clientesProcesar)
        {
            contador++;
            if (contador % 10 == 0)
            {
                Console.WriteLine($"[DEBUG] Procesando cliente {contador}/{clientesProcesar.Count}");
            }
            var clienteListado = await ConstruirClienteListadoDtoAsync(
                cliente,
                intervinientesDict,
                ventasPorCliente,
                nombresSponsorsDict,
                request,
                cancellationToken);
            if (clienteListado != null)
            {
                clientesListado.Add(clienteListado);
            }
        }
        Console.WriteLine($"[DEBUG] ConstruirClientesListadoAsync - FIN. ClientesListado: {clientesListado.Count}");
        return clientesListado;
    }

    /// <summary>
    /// Construye un DTO de cliente listado aplicando filtros
    /// </summary>
    private async Task<ClienteListadoDto?> ConstruirClienteListadoDtoAsync(
        Cliente.Dominio.Entidades.Cliente cliente,
        Dictionary<Guid, Interviniente> intervinientesDict,
        Dictionary<Guid, List<Venta>> ventasPorCliente,
        Dictionary<Guid, string> nombresSponsorsDict,
        ConsultarClientesListadoRequest request,
        CancellationToken cancellationToken)
    {
        var interviniente = intervinientesDict.GetValueOrDefault(cliente.IdIntervinientes);
        if (interviniente == null)
        {
            Console.WriteLine($"[DEBUG] Cliente {cliente.IdClientes} sin interviniente asociado, saltando");
            return null; // Saltar si no hay interviniente asociado
        }
        // Obtener ventas del cliente
        var ventasCliente = ventasPorCliente.GetValueOrDefault(cliente.IdClientes, new List<Venta>());
        // Determinar rol (prioridad: Titular > Contratante)
        var rol = DeterminarRol(ventasCliente, cliente.IdClientes);
        // Obtener sponsor (del interviniente o de la primera venta)
        var idSponsor = interviniente.IdCompania;
        var nombreSponsor = nombresSponsorsDict.GetValueOrDefault(idSponsor) ?? $"Sponsor {idSponsor.ToString().Substring(0, 8)}";
        // Aplicar filtros si se proporcionan
        if (request.IdSponsor.HasValue && idSponsor != request.IdSponsor.Value)
        {
            return null;
        }
        // Construir nombre completo
        var nombreCompleto = ConstruirNombreCompleto(interviniente);
        // Construir ubicación con nombres desde catálogos
        var ubicacion = await ConstruirUbicacionAsync(interviniente.IdCatCiudad, cancellationToken);
        // Obtener ID de ubicación (GUID de la ciudad)
        var idUbicacion = !string.IsNullOrWhiteSpace(interviniente.IdCatCiudad) 
            ? interviniente.IdCatCiudad 
            : string.Empty;
        // Aplicar filtro de búsqueda
        if (!string.IsNullOrWhiteSpace(request.Busqueda))
        {
            var coincide = nombreCompleto.Contains(request.Busqueda, StringComparison.OrdinalIgnoreCase) ||
                           (interviniente.NumeroIdentificacion?.Contains(request.Busqueda, StringComparison.OrdinalIgnoreCase) ?? false) ||
                           ubicacion.Contains(request.Busqueda, StringComparison.OrdinalIgnoreCase);
            if (!coincide)
            {
                return null;
            }
        }
        // Obtener tipo de identificador
        var tipoIdentificador = ObtenerTipoIdentificador(interviniente.IdCatTipoIdentificacion);
        // Calcular iniciales
        var iniciales = CalcularIniciales(interviniente);
        return new ClienteListadoDto(
            Id: cliente.IdClientes.ToString(),
            Nombre: nombreCompleto,
            Identificador: interviniente.NumeroIdentificacion ?? string.Empty,
            TipoIdentificador: tipoIdentificador,
            Ubicacion: ubicacion,
            IdUbicacion: idUbicacion,
            Rol: rol,
            Iniciales: iniciales,
            IdSponsor: idSponsor.ToString(),
            NombreSponsor: nombreSponsor,
            Activo: cliente.Activo
        );
    }

    /// <summary>
    /// Obtiene intervinientes por sus IDs
    /// </summary>
    private async Task<Dictionary<Guid, Interviniente>> ObtenerIntervinientesAsync(
        List<Guid> idsIntervinientes,
        CancellationToken cancellationToken)
    {
        if (idsIntervinientes.Count == 0)
        {
            return new Dictionary<Guid, Interviniente>();
        }
        var intervinientes = await _intervinienteRepositorio.ObtenerPorIdsAsync(idsIntervinientes, cancellationToken);
        return intervinientes.ToDictionary(i => i.IdIntervinientes);
    }

    /// <summary>
    /// Obtiene ventas agrupadas por cliente
    /// </summary>
    private async Task<Dictionary<Guid, List<Venta>>> ObtenerVentasPorClientesAsync(
        List<Guid> idsClientes,
        Guid? idCompania,
        CancellationToken cancellationToken)
    {
        Console.WriteLine($"[DEBUG] ObtenerVentasPorClientesAsync - INICIO. IdsClientes: {idsClientes.Count}, IdCompania: {idCompania?.ToString() ?? "null"}");
        var ventasPorCliente = new Dictionary<Guid, List<Venta>>();
        // Obtener ventas donde el cliente es contratante o titular, filtrando por compañía si se proporciona
        var filtrosVentas = new ConsultarVentasFiltros(
            IdCompania: idCompania,
            IdsClientes: idsClientes);
        Console.WriteLine($"[DEBUG] Llamando a ConsultarTodosAsync con filtros");
        var ventas = await _ventaRepositorio.ConsultarTodosAsync(filtrosVentas, cancellationToken);
        Console.WriteLine($"[DEBUG] ConsultarTodosAsync completado - Ventas obtenidas: {ventas.Count}");
        
        Console.WriteLine($"[DEBUG] Agrupando ventas por cliente");
        foreach (var venta in ventas)
        {
            // Agregar a contratante
            if (venta.IdClienteTipoContratante != Guid.Empty)
            {
                if (!ventasPorCliente.TryGetValue(venta.IdClienteTipoContratante, out var listaVentasContratante))
                {
                    listaVentasContratante = new List<Venta>();
                    ventasPorCliente[venta.IdClienteTipoContratante] = listaVentasContratante;
                }
                listaVentasContratante.Add(venta);
            }
            // Agregar a titular
            if (venta.IdClienteTipoTitular != Guid.Empty && venta.IdClienteTipoTitular != venta.IdClienteTipoContratante)
            {
                if (!ventasPorCliente.TryGetValue(venta.IdClienteTipoTitular, out var listaVentasTitular))
                {
                    listaVentasTitular = new List<Venta>();
                    ventasPorCliente[venta.IdClienteTipoTitular] = listaVentasTitular;
                }
                listaVentasTitular.Add(venta);
            }
        }
        Console.WriteLine($"[DEBUG] ObtenerVentasPorClientesAsync - FIN. VentasPorCliente: {ventasPorCliente.Count}");
        return ventasPorCliente;
    }

    /// <summary>
    /// Obtiene nombres de sponsors por sus IDs de compañía
    /// </summary>
    private static Dictionary<Guid, string> ObtenerNombresSponsorsAsync(
        List<Guid> idsCompanias)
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
        List<Venta> ventas,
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
    /// Construye la ubicación desde provincia y ciudad usando nombres del catálogo
    /// </summary>
    private async Task<string> ConstruirUbicacionAsync(
        string? idCatCiudad,
        CancellationToken cancellationToken)
    {
        var nombreCiudad = await ObtenerNombreCiudadAsync(idCatCiudad, cancellationToken);
        
        // Retornar solo el nombre de la ciudad (o cadena vacía si no se encuentra)
        return !string.IsNullOrWhiteSpace(nombreCiudad) ? nombreCiudad : string.Empty;
    }

    /// <summary>
    /// Obtiene el nombre de la ciudad desde el catálogo usando el código o GUID
    /// </summary>
    private async Task<string?> ObtenerNombreCiudadAsync(
        string? codigoCiudad,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(codigoCiudad))
        {
            return null;
        }

        try
        {
            var catalogo = await _servicioCatalogos.ObtenerCatalogoCompletoAsync("ciudades", cancellationToken);
            if (catalogo?.Variables == null || catalogo.Variables.Count == 0)
            {
                return null;
            }

            // Intentar parsear como GUID primero
            if (Guid.TryParse(codigoCiudad, out var guidCiudad))
            {
                var variablePorGuid = catalogo.Variables
                    .FirstOrDefault(v => v.EstaActiva && v.IdCatalogoDetalles == guidCiudad);
                
                if (variablePorGuid != null)
                {
                    return variablePorGuid.Descripcion;
                }
            }

            // Si no es GUID o no se encontró por GUID, buscar por código
            var codigoNormalizado = codigoCiudad.Trim().ToUpperInvariant();
            
            var variable = catalogo.Variables
                .FirstOrDefault(v => v.EstaActiva && 
                    (v.CodigoVariable.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase) ||
                     v.CodigoVariable.Replace("@", "").Replace("prm", "").Replace("_", "").Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase) ||
                     codigoNormalizado.Equals(v.CodigoVariable.Replace("@", "").Replace("prm", "").Replace("_", ""), StringComparison.OrdinalIgnoreCase)));

            return variable?.Descripcion;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Warning(
                "Error al obtener nombre de ciudad desde catálogo",
                new Dictionary<string, string>
                {
                    { "CodigoCiudad", codigoCiudad ?? "null" },
                    { "Mensaje", ex.Message }
                });
            return null;
        }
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
