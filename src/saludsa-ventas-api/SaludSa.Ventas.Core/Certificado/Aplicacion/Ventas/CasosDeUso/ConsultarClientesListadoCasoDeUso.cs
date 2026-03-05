using System.Text;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using Venta = SaludSa.Ventas.Core.Certificado.Entidades.Venta;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para consultar listado de clientes con información resumida (Ficha de Cliente).
/// Cuando se proporciona IdSponsor: primero se obtienen las ventas completadas de ese sponsor,
/// se extraen solo los Id de cliente Contratante (IdClienteTipoContratante) y Titular (IdClienteTipoTitular);
/// no se incluyen facturadores (IdIntervinienteTipoFacturacion). Solo entre esos clientes se aplican los filtros (Busqueda).
/// La búsqueda aplica sobre nombre, identificación, ubicación del interviniente y número de certificado.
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
            
            // Obtener sponsors únicos; cargar nombres y catálogo ciudades en paralelo para reducir latencia
            var idsCompaniasUnicos = ventasPorCliente
                .Values
                .SelectMany(ventas => ventas.Select(venta => venta.IdCompania))
                .Distinct()
                .ToList();
            var tareaNombresSponsors = ObtenerNombresSponsorsAsync(idsCompaniasUnicos, cancellationToken);
            var tareaMapaCiudades = ObtenerMapaCiudadesAsync(cancellationToken);
            await Task.WhenAll(tareaNombresSponsors, tareaMapaCiudades);
            var nombresSponsorsDict = await tareaNombresSponsors;
            var mapaCiudades = await tareaMapaCiudades;

            // Construir lista de clientes listado (usa mapa de ciudades en memoria, sin más llamadas a catálogo)
            var clientesListado = await ConstruirClientesListadoAsync(
                clientes,
                intervinientesDict,
                ventasPorCliente,
                nombresSponsorsDict,
                mapaCiudades,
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
            _loggerEventGrid.Error("Error al consultar listado de clientes", ex);
            throw new ErrorOperacionException("Error al consultar listado de clientes", ex);
        }
    }

    /// <summary>
    /// Obtiene clientes con intervinientes incluidos en una sola consulta LINQ usando Include.
    /// Si hay IdSponsor: primero se traen las ventas completadas de ese sponsor, se obtienen los Id de cliente
    /// (contratante y titular) y solo entre esos IDs se consultan clientes aplicando filtros (Busqueda).
    /// </summary>
    private async Task<(List<Cliente.Dominio.Entidades.Cliente> Clientes, int TotalRegistros, Dictionary<Guid, Interviniente> IntervinientesDict, int? PaginaNormalizada, int? TamanoPaginaNormalizado)> ObtenerClientesConIntervinientesAsync(
        ConsultarClientesListadoRequest request,
        CancellationToken cancellationToken)
    {
        IEnumerable<Guid>? idsClientesDesdeVentas = null;
        if (request.IdSponsor.HasValue)
        {
            idsClientesDesdeVentas = await ObtenerIdsClientesDesdeVentasCompletadasAsync(request.IdSponsor.Value, cancellationToken);
            if (idsClientesDesdeVentas == null || !idsClientesDesdeVentas.Any())
            {
                var vacio = new List<Cliente.Dominio.Entidades.Cliente>();
                return (vacio, 0, new Dictionary<Guid, Interviniente>(), request.Pagina ?? 1, request.TamanoPagina ?? 50);
            }
        }

        var filtrosCliente = new ConsultarClientesFiltros(
            IdCompania: request.IdSponsor,
            Busqueda: request.Busqueda,
            IdsClientes: idsClientesDesdeVentas);
        
        List<Cliente.Dominio.Entidades.Cliente> clientes;
        int totalRegistros;
        int? paginaNormalizada = null;
        int? tamanoPaginaNormalizado = null;

        if (request.Pagina.HasValue && request.TamanoPagina.HasValue)
        {
            paginaNormalizada = Math.Max(1, request.Pagina.Value);
            tamanoPaginaNormalizado = Math.Max(1, Math.Min(request.TamanoPagina.Value, 1000));
            
            var (clientesPaginados, total) = await _clienteRepositorio.ConsultarConIntervinienteAsync(
                filtrosCliente,
                paginaNormalizada.Value,
                tamanoPaginaNormalizado.Value,
                cancellationToken);
            
            clientes = clientesPaginados ?? new List<Cliente.Dominio.Entidades.Cliente>();
            totalRegistros = total;
        }
        else
        {
            var clientesTodos = await _clienteRepositorio.ConsultarTodosConIntervinienteAsync(
                filtrosCliente,
                cancellationToken);
            
            clientes = clientesTodos ?? new List<Cliente.Dominio.Entidades.Cliente>();
            totalRegistros = clientes.Count;
        }

        var clientesNoNull = clientes ?? new List<Cliente.Dominio.Entidades.Cliente>();
        var intervinientesDict = clientesNoNull
            .Where(c => c.Interviniente != null)
            .Select(c => new { c.IdIntervinientes, c.Interviniente })
            .ToDictionary(x => x.IdIntervinientes, x => x.Interviniente!);

        return (clientesNoNull, totalRegistros, intervinientesDict, paginaNormalizada, tamanoPaginaNormalizado);
    }

    /// <summary>
    /// Obtiene los Id de cliente solo como Contratante y Titular de las ventas completadas del sponsor.
    /// No se incluyen facturadores: IdIntervinienteTipoFacturacion es un interviniente, no un IdClientes, y no se usa para el listado de ficha cliente.
    /// </summary>
    private async Task<List<Guid>> ObtenerIdsClientesDesdeVentasCompletadasAsync(Guid idSponsor, CancellationToken cancellationToken)
    {
        var filtrosVentas = new ConsultarVentasFiltros(
            IdCompania: idSponsor,
            IdsCatEstado: VentaConsultaHelper.IdsCatEstadoCompletado.ToList());
        var ventas = await _ventaRepositorio.ConsultarTodosAsync(filtrosVentas, cancellationToken);
        if (ventas == null || ventas.Count == 0)
        {
            return new List<Guid>();
        }
        // Solo IdClienteTipoContratante e IdClienteTipoTitular; no facturadores
        var idsContratantes = ventas.Select(v => v.IdClienteTipoContratante).Where(id => id != Guid.Empty).Distinct();
        var idsTitulares = ventas.Select(v => v.IdClienteTipoTitular).Where(id => id != Guid.Empty).Distinct();
        return idsContratantes.Union(idsTitulares).ToList();
    }

    /// <summary>
    /// Construye la lista de clientes listado aplicando filtros.
    /// Agrupa por identificador (misma persona en varios sponsors) y devuelve un solo registro por cliente,
    /// usando el último IdSponsor y NombreSponsor encontrados en el grupo.
    /// </summary>
    /// <param name="mapaCiudades">Mapa código/GUID ciudad -> nombre, cargado una vez para evitar N+1 al resolver ubicaciones.</param>
    private async Task<List<ClienteListadoDto>> ConstruirClientesListadoAsync(
        List<Cliente.Dominio.Entidades.Cliente> clientes,
        Dictionary<Guid, Interviniente> intervinientesDict,
        Dictionary<Guid, List<Venta>> ventasPorCliente,
        Dictionary<Guid, string> nombresSponsorsDict,
        IReadOnlyDictionary<string, string> mapaCiudades,
        ConsultarClientesListadoRequest request,
        CancellationToken cancellationToken)
    {
        // Los clientes ya vienen filtrados y paginados; construir DTOs en paralelo (solo trabajo en memoria)
        var clientesActivos = clientes.Where(c => c.Activo).ToList();
        var tareasDto = clientesActivos.Select(cliente =>
            ConstruirClienteListadoDtoAsync(
                cliente,
                intervinientesDict,
                ventasPorCliente,
                nombresSponsorsDict,
                mapaCiudades,
                request,
                cancellationToken));
        var resultadosDto = await Task.WhenAll(tareasDto);
        var clientesListado = resultadosDto.Where(dto => dto != null).Cast<ClienteListadoDto>().ToList();

        // Evitar duplicados: mismo cliente (misma identificación) en varios sponsors → un solo registro con el último sponsor
        return clientesListado
            .GroupBy(c => c.Identificador?.Trim() ?? string.Empty)
            .Select(g => g.Last())
            .ToList();
    }

    /// <summary>
    /// Construye un DTO de cliente listado aplicando filtros
    /// </summary>
    /// <param name="mapaCiudades">Mapa código/GUID ciudad -> nombre; evita llamadas repetidas al catálogo.</param>
    private static Task<ClienteListadoDto?> ConstruirClienteListadoDtoAsync(
        Cliente.Dominio.Entidades.Cliente cliente,
        Dictionary<Guid, Interviniente> intervinientesDict,
        Dictionary<Guid, List<Venta>> ventasPorCliente,
        Dictionary<Guid, string> nombresSponsorsDict,
        IReadOnlyDictionary<string, string> mapaCiudades,
        ConsultarClientesListadoRequest request,
        CancellationToken cancellationToken)
    {
        var interviniente = intervinientesDict.GetValueOrDefault(cliente.IdIntervinientes);
        if (interviniente == null)
        {
            return Task.FromResult<ClienteListadoDto?>(null);
        }
        var ventasCliente = ventasPorCliente.GetValueOrDefault(cliente.IdClientes, new List<Venta>());
        var rol = ventasCliente.Count == 0 ? RolSinRol : DeterminarRol(ventasCliente, cliente.IdClientes);
        // No incluir clientes sin rol en el listado de Ficha de Cliente
        if (rol == RolSinRol)
        {
            return Task.FromResult<ClienteListadoDto?>(null);
        }
        var idSponsor = interviniente.IdCompania;
        var nombreSponsor = nombresSponsorsDict.GetValueOrDefault(idSponsor) ?? $"Sponsor {idSponsor.ToString().Substring(0, 8)}";
        if (request.IdSponsor.HasValue && idSponsor != request.IdSponsor.Value)
        {
            return Task.FromResult<ClienteListadoDto?>(null);
        }
        var nombreCompleto = ConstruirNombreCompleto(interviniente);
        var ubicacion = ResolverNombreCiudadDesdeMapa(interviniente.IdCatCiudad, mapaCiudades);
        var idUbicacion = !string.IsNullOrWhiteSpace(interviniente.IdCatCiudad) ? interviniente.IdCatCiudad : string.Empty;
        var tipoIdentificador = ObtenerTipoIdentificador(interviniente.IdCatTipoIdentificacion);
        var rolFinal = EsTipoIdentificadorSinRol(tipoIdentificador) ? string.Empty : rol;
        var iniciales = CalcularIniciales(interviniente);
        return Task.FromResult<ClienteListadoDto?>(new ClienteListadoDto(
            Id: cliente.IdClientes.ToString(),
            Nombre: nombreCompleto,
            Identificador: interviniente.NumeroIdentificacion ?? string.Empty,
            TipoIdentificador: tipoIdentificador,
            Ubicacion: ubicacion ?? string.Empty,
            IdUbicacion: idUbicacion,
            Rol: rolFinal,
            Iniciales: iniciales,
            IdSponsor: idSponsor.ToString(),
            NombreSponsor: nombreSponsor,
            Activo: cliente.Activo
        ));
    }

    /// <summary>
    /// Obtiene ventas COMPLETADAS agrupadas por cliente (solo estado COMPLETADO para el listado de ficha cliente).
    /// </summary>
    private async Task<Dictionary<Guid, List<Venta>>> ObtenerVentasPorClientesAsync(
        List<Guid> idsClientes,
        Guid? idCompania,
        CancellationToken cancellationToken)
    {
        var ventasPorCliente = new Dictionary<Guid, List<Venta>>();
        // Solo ventas en estado completado (código COMPLETADO o GUID del catálogo) donde el cliente es contratante o titular
        var filtrosVentas = new ConsultarVentasFiltros(
            IdCompania: idCompania,
            IdsClientes: idsClientes,
            IdsCatEstado: VentaConsultaHelper.IdsCatEstadoCompletado.ToList());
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
    /// Obtiene nombres de sponsors por sus IDs de compañía en paralelo (IServicioCompania / gRPC Usuarios).
    /// </summary>
    private async Task<Dictionary<Guid, string>> ObtenerNombresSponsorsAsync(
        List<Guid> idsCompanias,
        CancellationToken cancellationToken)
    {
        if (idsCompanias.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }
        var tareas = idsCompanias.Select(async idCompania =>
        {
            var nombre = await ObtenerNombreSponsorPorCompaniaAsync(idCompania, cancellationToken);
            return (idCompania, nombre);
        });
        var resultados = await Task.WhenAll(tareas);
        return resultados.ToDictionary(r => r.idCompania, r => r.nombre);
    }

    /// <summary>
    /// Carga el catálogo de ciudades una vez y devuelve un mapa código/GUID -> nombre para evitar N+1 en el listado.
    /// </summary>
    private async Task<IReadOnlyDictionary<string, string>> ObtenerMapaCiudadesAsync(CancellationToken cancellationToken)
    {
        try
        {
            var catalogo = await _servicioCatalogos.ObtenerCatalogoCompletoAsync("ciudades", cancellationToken);
            if (catalogo?.Variables == null || catalogo.Variables.Count == 0)
            {
                return new Dictionary<string, string>();
            }
            var mapa = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var v in catalogo.Variables.Where(x => x.EstaActiva))
            {
                if (v.IdCatalogoDetalles.HasValue)
                {
                    mapa[v.IdCatalogoDetalles.Value.ToString()] = v.Descripcion;
                }
                if (!string.IsNullOrWhiteSpace(v.CodigoVariable))
                {
                    var codigoNorm = v.CodigoVariable.Trim().ToUpperInvariant();
                    mapa[codigoNorm] = v.Descripcion;
                    var codigoSinPrefijos = v.CodigoVariable.Replace("@", "").Replace("prm", "").Replace("_", "").Trim().ToUpperInvariant();
                    if (!string.IsNullOrEmpty(codigoSinPrefijos))
                    {
                        mapa[codigoSinPrefijos] = v.Descripcion;
                    }
                }
            }
            return mapa;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Warning(
                "Error al cargar mapa de ciudades para listado; ubicaciones pueden quedar vacías",
                new Dictionary<string, string> { { "Mensaje", ex.Message } });
            return new Dictionary<string, string>();
        }
    }

    /// <summary>
    /// Resuelve el nombre de ciudad desde un mapa pre-cargado (evita llamadas repetidas al catálogo).
    /// </summary>
    private static string? ResolverNombreCiudadDesdeMapa(
        string? codigoCiudad,
        IReadOnlyDictionary<string, string> mapaCiudades)
    {
        if (string.IsNullOrWhiteSpace(codigoCiudad) || mapaCiudades.Count == 0)
        {
            return null;
        }
        if (mapaCiudades.TryGetValue(codigoCiudad.Trim(), out var porClave))
        {
            return porClave;
        }
        var codigoNormalizado = codigoCiudad.Trim().ToUpperInvariant();
        if (mapaCiudades.TryGetValue(codigoNormalizado, out var porNorm))
        {
            return porNorm;
        }
        var sinPrefijos = codigoNormalizado.Replace("@", "").Replace("prm", "").Replace("_", "");
        return mapaCiudades.TryGetValue(sinPrefijos, out var porSinPrefijos) ? porSinPrefijos : null;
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
            return RolSinRol;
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
        return RolSinRol;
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
    /// Valor de rol cuando el cliente no tiene ventas o no es contratante/titular en ninguna.
    /// </summary>
    private const string RolSinRol = "Sin rol";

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
