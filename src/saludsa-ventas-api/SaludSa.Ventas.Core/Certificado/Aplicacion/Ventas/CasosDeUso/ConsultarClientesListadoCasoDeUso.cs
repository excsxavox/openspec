using System.Text;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using Venta = SaludSa.Ventas.Core.Certificado.Entidades.Venta;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para consultar listado de clientes con información resumida.
/// La búsqueda (Busqueda) aplica sobre nombre, identificación, ubicación del interviniente
/// y también por número de certificado (Ventas.Documentos.NumeroCertificado).
/// </summary>
public class ConsultarClientesListadoCasoDeUso : IConsultarClientesListadoCasoDeUso
{
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly IServicioCompania _servicioCompania;
    private readonly ILoggerPort _loggerEventGrid;

    public ConsultarClientesListadoCasoDeUso(
        IClienteRepositorio clienteRepositorio,
        IVentaRepositorio ventaRepositorio,
        IServicioUsuarios servicioUsuarios,
        IServicioCatalogos servicioCatalogos,
        IServicioCompania servicioCompania,
        ILoggerPort loggerEventGrid)
    {
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _servicioCompania = servicioCompania ?? throw new ArgumentNullException(nameof(servicioCompania));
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
            // Obtener clientes con intervinientes incluidos en una sola consulta
            var (clientes, totalRegistros, intervinientesDict, paginaNormalizada, tamanoPaginaNormalizado) = await ObtenerClientesConIntervinientesAsync(request, cancellationToken);
            
            if (clientes.Count == 0)
            {
                return new ConsultarClientesListadoResponse
                {
                    Clientes = new List<ClienteListadoDto>(),
                    TotalRegistros = totalRegistros,
                    Pagina = paginaNormalizada,
                    TamanoPagina = tamanoPaginaNormalizado
                };
            }
            
            // Obtener ventas para determinar roles y sponsors
            var idsClientes = clientes.Select(c => c.IdClientes).ToList();
            var ventasPorCliente = await ObtenerVentasPorClientesAsync(idsClientes, request.IdSponsor, cancellationToken);
            
            // Obtener sponsors únicos y sus nombres
            var idsCompaniasUnicos = ventasPorCliente
                .Values
                .SelectMany(ventas => ventas.Select(venta => venta.IdCompania))
                .Distinct()
                .ToList();
            var nombresSponsorsDict = await ObtenerNombresSponsorsAsync(idsCompaniasUnicos, cancellationToken);
            
            // Construir lista de clientes listado
            var clientesListado = await ConstruirClientesListadoAsync(
                clientes,
                intervinientesDict,
                ventasPorCliente,
                nombresSponsorsDict,
                request,
                cancellationToken);
            
            return new ConsultarClientesListadoResponse
            {
                Clientes = clientesListado,
                TotalRegistros = totalRegistros, // Usar el total real del repositorio después de aplicar filtros
                Pagina = paginaNormalizada,
                TamanoPagina = tamanoPaginaNormalizado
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
    /// Obtiene clientes con intervinientes incluidos en una sola consulta LINQ usando Include
    /// Usa métodos del repositorio que siempre incluyen Interviniente para optimizar en un solo SELECT
    /// </summary>
    private async Task<(List<Cliente.Dominio.Entidades.Cliente> Clientes, int TotalRegistros, Dictionary<Guid, Interviniente> IntervinientesDict, int? PaginaNormalizada, int? TamanoPaginaNormalizado)> ObtenerClientesConIntervinientesAsync(
        ConsultarClientesListadoRequest request,
        CancellationToken cancellationToken)
    {
        // Construir filtros incluyendo búsqueda (nombre, identificación, ubicación y número de certificado en Ventas.Documentos)
        var filtrosCliente = new ConsultarClientesFiltros(
            IdCompania: request.IdSponsor,
            Busqueda: request.Busqueda);
        
        List<Cliente.Dominio.Entidades.Cliente> clientes;
        int totalRegistros;
        int? paginaNormalizada = null;
        int? tamanoPaginaNormalizado = null;

        if (request.Pagina.HasValue && request.TamanoPagina.HasValue)
        {
            // Validar valores de paginación para la consulta y respuesta
            paginaNormalizada = Math.Max(1, request.Pagina.Value);
            tamanoPaginaNormalizado = Math.Max(1, Math.Min(request.TamanoPagina.Value, 1000)); // Máximo 1000 por página
            
            // Usar método que siempre incluye Interviniente en un solo SELECT
            var (clientesPaginados, total) = await _clienteRepositorio.ConsultarConIntervinienteAsync(
                filtrosCliente,
                paginaNormalizada.Value,
                tamanoPaginaNormalizado.Value,
                cancellationToken);
            
            // Los clientes ya vienen filtrados por Activo desde el repositorio
            // Asegurar que nunca sea null usando null-coalescing
            clientes = clientesPaginados ?? new List<Cliente.Dominio.Entidades.Cliente>();
            totalRegistros = total;
        }
        else
        {
            // Si no se proporciona paginación, obtener todos los registros
            var clientesTodos = await _clienteRepositorio.ConsultarTodosConIntervinienteAsync(
                filtrosCliente,
                cancellationToken);
            
            // Asegurar que nunca sea null usando null-coalescing
            clientes = clientesTodos ?? new List<Cliente.Dominio.Entidades.Cliente>();
            totalRegistros = clientes.Count;
        }

        // Extraer intervinientes de los clientes ya cargados usando LINQ Select en una sola operación en memoria
        // Los intervinientes ya vienen cargados gracias al Include en el repositorio
        // Asegurar que clientes nunca sea null antes de usar LINQ
        var clientesNoNull = clientes ?? new List<Cliente.Dominio.Entidades.Cliente>();
        var intervinientesDict = clientesNoNull
            .Where(c => c.Interviniente != null)
            .Select(c => new { c.IdIntervinientes, c.Interviniente })
            .ToDictionary(x => x.IdIntervinientes, x => x.Interviniente!);

        return (clientesNoNull, totalRegistros, intervinientesDict, paginaNormalizada, tamanoPaginaNormalizado);
    }

    /// <summary>
    /// Construye la lista de clientes listado aplicando filtros.
    /// Agrupa por identificador (misma persona en varios sponsors) y devuelve un solo registro por cliente,
    /// usando el último IdSponsor y NombreSponsor encontrados en el grupo.
    /// </summary>
    private async Task<List<ClienteListadoDto>> ConstruirClientesListadoAsync(
        List<Cliente.Dominio.Entidades.Cliente> clientes,
        Dictionary<Guid, Interviniente> intervinientesDict,
        Dictionary<Guid, List<Venta>> ventasPorCliente,
        Dictionary<Guid, string> nombresSponsorsDict,
        ConsultarClientesListadoRequest request,
        CancellationToken cancellationToken)
    {
        // Los clientes ya vienen filtrados y paginados desde el repositorio
        // Filtrar clientes inactivos por si el repositorio no los filtró (ej. en pruebas con mocks)
        var clientesListado = new List<ClienteListadoDto>();
        foreach (var cliente in clientes)
        {
            if (!cliente.Activo)
            {
                continue;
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

        // Evitar duplicados: mismo cliente (misma identificación) en varios sponsors → un solo registro con el último sponsor
        return clientesListado
            .GroupBy(c => c.Identificador?.Trim() ?? string.Empty)
            .Select(g => g.Last())
            .ToList();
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
            return null; // Saltar si no hay interviniente asociado
        }
        // Obtener ventas del cliente
        var ventasCliente = ventasPorCliente.GetValueOrDefault(cliente.IdClientes, new List<Venta>());
        // Determinar rol (prioridad: Titular > Contratante)
        var rol = DeterminarRol(ventasCliente, cliente.IdClientes);
        // Obtener sponsor (del interviniente o de la primera venta)
        var idSponsor = interviniente.IdCompania;
        var nombreSponsor = nombresSponsorsDict.GetValueOrDefault(idSponsor) ?? $"Sponsor {idSponsor.ToString().Substring(0, 8)}";
        
        // Los filtros de IdSponsor y Busqueda ya se aplicaron en el repositorio (SQL)
        // Solo validar que el sponsor coincida si se proporcionó (validación adicional de seguridad)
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
        
        // El filtro de búsqueda ya se aplicó en SQL, no es necesario aplicarlo aquí
        // Obtener tipo de identificador
        var tipoIdentificador = ObtenerTipoIdentificador(interviniente.IdCatTipoIdentificacion);
        // Cuando el tipo de identificador es el GUID que indica "sin rol", dejar rol vacío
        var rolFinal = EsTipoIdentificadorSinRol(tipoIdentificador) ? string.Empty : rol;
        // Calcular iniciales
        var iniciales = CalcularIniciales(interviniente);
        return new ClienteListadoDto(
            Id: cliente.IdClientes.ToString(),
            Nombre: nombreCompleto,
            Identificador: interviniente.NumeroIdentificacion ?? string.Empty,
            TipoIdentificador: tipoIdentificador,
            Ubicacion: ubicacion,
            IdUbicacion: idUbicacion,
            Rol: rolFinal,
            Iniciales: iniciales,
            IdSponsor: idSponsor.ToString(),
            NombreSponsor: nombreSponsor,
            Activo: cliente.Activo
        );
    }

    /// <summary>
    /// Obtiene ventas agrupadas por cliente
    /// </summary>
    private async Task<Dictionary<Guid, List<Venta>>> ObtenerVentasPorClientesAsync(
        List<Guid> idsClientes,
        Guid? idCompania,
        CancellationToken cancellationToken)
    {
        var ventasPorCliente = new Dictionary<Guid, List<Venta>>();
        // Obtener ventas donde el cliente es contratante o titular, filtrando por compañía si se proporciona
        var filtrosVentas = new ConsultarVentasFiltros(
            IdCompania: idCompania,
            IdsClientes: idsClientes);
        var ventas = await _ventaRepositorio.ConsultarTodosAsync(filtrosVentas, cancellationToken);
        
        // Asegurar que nunca sea null usando null-coalescing
        if (ventas == null)
        {
            return ventasPorCliente;
        }
        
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
        return ventasPorCliente;
    }

    /// <summary>
    /// Obtiene nombres de sponsors por sus IDs de compañía usando el mismo catálogo que Ventas (IServicioCompania / gRPC Usuarios).
    /// </summary>
    private async Task<Dictionary<Guid, string>> ObtenerNombresSponsorsAsync(
        List<Guid> idsCompanias,
        CancellationToken cancellationToken)
    {
        var nombresSponsorsDict = new Dictionary<Guid, string>();
        foreach (var idCompania in idsCompanias)
        {
            var nombre = await ObtenerNombreSponsorPorCompaniaAsync(idCompania, cancellationToken);
            nombresSponsorsDict[idCompania] = nombre;
        }
        return nombresSponsorsDict;
    }

    /// <summary>
    /// Obtiene el nombre del sponsor (compañía) por IdCompania vía gRPC Usuarios, con fallback legible si no se encuentra.
    /// </summary>
    private async Task<string> ObtenerNombreSponsorPorCompaniaAsync(Guid idCompania, CancellationToken cancellationToken)
    {
        try
        {
            var resultado = await _servicioCompania.ObtenerNombreCompaniaAsync(idCompania, cancellationToken);
            if (resultado.EsExitoso && !string.IsNullOrWhiteSpace(resultado.Valor))
            {
                return resultado.Valor;
            }
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener nombre de compañía para sponsor; se usará fallback genérico.", ex);
        }

        return $"Sponsor {idCompania.ToString().Substring(0, 8)}";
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
    /// <summary>
    /// GUID de tipo de identificador para el cual el rol debe mostrarse vacío en el listado.
    /// </summary>
    private const string TipoIdentificadorSinRolGuid = "f7714614-ce86-4e99-8d10-6ee3931d9a36";

    /// <summary>
    /// Indica si el tipo de identificador corresponde al valor que debe mostrar rol vacío.
    /// </summary>
    private static bool EsTipoIdentificadorSinRol(string? tipoIdentificador)
    {
        return string.Equals(tipoIdentificador, TipoIdentificadorSinRolGuid, StringComparison.OrdinalIgnoreCase);
    }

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
                .Take(5)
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
