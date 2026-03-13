using System.Text;
using Microsoft.Extensions.Caching.Memory;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para consultar listado de clientes con información resumida (Ficha de Cliente).
/// Flujo optimizado cuando hay IdSponsor: 1) Intervinientes (filtros IdCompania, Busqueda), 2) Clientes activos, 3) restricción Ventas completadas del sponsor.
/// La búsqueda aplica sobre nombre, identificación, ubicación del interviniente y número de certificado.
/// Se exige Busqueda (nombre, apellido, cédula, etc.) siempre; si no se envía, se devuelve lista vacía.
/// </summary>
public class ConsultarClientesListadoCasoDeUso : IConsultarClientesListadoCasoDeUso
{
    private const string ClaveCacheMapaCiudades = "FichaCliente:MapaCiudades";
    private static readonly TimeSpan TtlMapaCiudades = TimeSpan.FromMinutes(10);
    private const string RolSinRol = "Sin rol";
    private const string RolTitularContratante = "Titular, Contratante";
    private const string RolTitular = "Titular";
    private const string RolContratante = "Contratante";

    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly IServicioCompania _servicioCompania;
    private readonly IMemoryCache _cache;
    private readonly ILoggerPort _loggerEventGrid;

    public ConsultarClientesListadoCasoDeUso(
        IClienteRepositorio clienteRepositorio,
        IVentaRepositorio ventaRepositorio,
        IServicioUsuarios servicioUsuarios,
        IServicioCatalogos servicioCatalogos,
        IServicioCompania servicioCompania,
        IMemoryCache cache,
        ILoggerPort loggerEventGrid)
    {
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _servicioCompania = servicioCompania ?? throw new ArgumentNullException(nameof(servicioCompania));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>Código del catálogo estado de venta (ESTADO) para resolver COMPLETADO a código y GUID.</summary>
    private const string CodigoCatalogoEstadoVenta = "ESTADO";

    /// <summary>
    /// Ejecuta la consulta de listado de clientes
    /// </summary>
    public async Task<ConsultarClientesListadoResponse> EjecutarAsync(
        ConsultarClientesListadoRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var idsCatEstadoCompletado = await ObtenerIdsEstadoCompletadoDesdeCatalogosAsync(cancellationToken);

            var (clientes, totalRegistros, intervinientesDict, paginaNormalizada, tamanoPaginaNormalizado) = await ObtenerClientesConIntervinientesAsync(request, idsCatEstadoCompletado, cancellationToken);

            if (clientes == null || clientes.Count == 0)
            {
                return new ConsultarClientesListadoResponse
                {
                    Clientes = new List<ClienteListadoDto>(),
                    TotalRegistros = totalRegistros,
                    Pagina = paginaNormalizada,
                    TamanoPagina = tamanoPaginaNormalizado
                };
            }

            var idsClientes = clientes.Select(c => c.IdClientes).ToList();

            var (rolPorCliente, idsCompaniasUnicos) = await ObtenerRolYCompaniasPorClientesAsync(idsClientes, request.IdSponsor, idsCatEstadoCompletado, cancellationToken);

            var tareaNombresSponsors = ObtenerNombresSponsorsAsync(idsCompaniasUnicos, cancellationToken);
            var tareaMapaCiudades = ObtenerMapaCiudadesAsync(cancellationToken);
            var idsContratantes = clientes
                .Where(c => EsRolContratante(rolPorCliente.GetValueOrDefault(c.IdClientes, RolSinRol)))
                .Select(c => c.IdClientes)
                .Distinct()
                .ToList();
            var tareaTitulares = idsContratantes.Count > 0
                ? _clienteRepositorio.ObtenerTitularesAsociadosPorContratantesAsync(idsContratantes, cancellationToken)
                : Task.FromResult<IReadOnlyDictionary<Guid, List<Cliente.Dominio.Entidades.Cliente>>>(new Dictionary<Guid, List<Cliente.Dominio.Entidades.Cliente>>());

            await Task.WhenAll(tareaNombresSponsors, tareaMapaCiudades, tareaTitulares);
            var nombresSponsorsDict = await tareaNombresSponsors ?? new Dictionary<Guid, string>();
            var mapaCiudades = await tareaMapaCiudades ?? new Dictionary<string, string>();
            var titularesPorContratante = await tareaTitulares ?? new Dictionary<Guid, List<Cliente.Dominio.Entidades.Cliente>>();

            var clientesListado = await ConstruirClientesListadoAsync(
                clientes,
                intervinientesDict,
                rolPorCliente,
                nombresSponsorsDict,
                mapaCiudades,
                titularesPorContratante,
                request);

            var listaFinal = clientesListado ?? new List<ClienteListadoDto>();
            var totalParaPaginado = totalRegistros;
            if (!request.IdSponsor.HasValue && listaFinal.Count > 0)
            {
                totalParaPaginado = listaFinal.Count;
            }

            return new ConsultarClientesListadoResponse
            {
                Clientes = listaFinal,
                TotalRegistros = totalParaPaginado,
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
    /// Obtiene de Catálogos el código y GUID del estado COMPLETADO para filtrar ventas; si falla, usa lista estática.
    /// </summary>
    private async Task<IReadOnlyList<string>> ObtenerIdsEstadoCompletadoDesdeCatalogosAsync(CancellationToken cancellationToken)
    {
        var ids = await _servicioCatalogos.ObtenerValoresEstadoParaFiltroAsync(
            CodigoCatalogoEstadoVenta,
            new[] { VentaConsultaHelper.CodigoEstadoCompletado },
            cancellationToken);
        if (ids != null && ids.Count > 0)
            return ids;

        return VentaConsultaHelper.IdsCatEstadoCompletado;
    }

    /// <summary>
    /// Obtiene clientes con intervinientes. Flujo optimizado: Intervinientes (filtros) → Clientes → Ventas (restricción completadas).
    /// Cuando hay IdSponsor se usa ConsultarIdsClientesParaListadoDesdeIntervinientesAsync; si no, consulta directa a clientes.
    /// </summary>
    private async Task<(List<Cliente.Dominio.Entidades.Cliente> Clientes, int TotalRegistros, Dictionary<Guid, Interviniente> IntervinientesDict, int? PaginaNormalizada, int? TamanoPaginaNormalizado)> ObtenerClientesConIntervinientesAsync(
        ConsultarClientesListadoRequest request,
        IReadOnlyList<string> idsCatEstadoCompletado,
        CancellationToken cancellationToken)
    {
        int? paginaNormalizada = request.Pagina.HasValue ? Math.Max(1, request.Pagina.Value) : null;
        int? tamanoPaginaNormalizado = request.TamanoPagina.HasValue ? Math.Max(1, Math.Min(request.TamanoPagina.Value, 1000)) : null;
        int p = paginaNormalizada ?? 1;
        int t = tamanoPaginaNormalizado ?? 1000;

        // Siempre se exige filtro de búsqueda (nombre, apellido, cédula, etc.), con o sin IdSponsor, para no consultar todos los registros.
        if (string.IsNullOrWhiteSpace(request.Busqueda))
        {
            return (new List<Cliente.Dominio.Entidades.Cliente>(), 0, new Dictionary<Guid, Interviniente>(), p, t);
        }

        // Flujo Intervinientes → Clientes → Ventas: cuando hay IdSponsor (filtro por sponsor y ventas completadas)
        if (request.IdSponsor.HasValue)
        {
            t = Math.Min(t, 1000);
            var filtrosCliente = new ConsultarClientesFiltros(
                IdCompania: request.IdSponsor,
                Busqueda: request.Busqueda,
                IdsClientes: null,
                IdSponsorRestriccionVentasCompletadas: request.IdSponsor,
                IdsCatEstadoCompletadoRestriccion: idsCatEstadoCompletado);

            var (idsClientes, totalDesdeIntervinientes) = await _clienteRepositorio.ConsultarIdsClientesParaListadoDesdeIntervinientesAsync(
                filtrosCliente,
                p,
                t,
                cancellationToken);

            if (idsClientes == null || idsClientes.Count == 0)
            {
                var vacio = new List<Cliente.Dominio.Entidades.Cliente>();
                return (vacio, totalDesdeIntervinientes, new Dictionary<Guid, Interviniente>(), p, t);
            }

            var clientesPorIds = await _clienteRepositorio.ObtenerPorIdsConIntervinienteAsync(idsClientes, cancellationToken);
            var porId = (clientesPorIds ?? new List<Cliente.Dominio.Entidades.Cliente>())
                .ToDictionary(c => c.IdClientes, c => c);
            var clientesOrdenados = idsClientes
                .Select(id => porId.GetValueOrDefault(id))
                .Where(c => c != null)
                .Cast<Cliente.Dominio.Entidades.Cliente>()
                .ToList();

            var intervinientesDict = clientesOrdenados
                .Where(c => c.Interviniente != null)
                .Select(c => new { c.IdIntervinientes, c.Interviniente })
                .ToDictionary(x => x.IdIntervinientes, x => x.Interviniente!);

            return (clientesOrdenados, totalDesdeIntervinientes, intervinientesDict, p, t);
        }

        // Sin IdSponsor: mismo flujo optimizado Intervinientes → IDs → Clientes (evita JOIN pesado Clientes+Intervinientes)
        var filtrosSinSponsor = new ConsultarClientesFiltros(
            IdCompania: null,
            Busqueda: request.Busqueda,
            IdsClientes: null,
            IdSponsorRestriccionVentasCompletadas: null,
            IdsCatEstadoCompletadoRestriccion: null);

        var (idsClientesSinSponsor, totalSinSponsor) = await _clienteRepositorio.ConsultarIdsClientesParaListadoDesdeIntervinientesAsync(
            filtrosSinSponsor,
            p,
            t,
            cancellationToken);

        if (idsClientesSinSponsor == null || idsClientesSinSponsor.Count == 0)
        {
            var vacio = new List<Cliente.Dominio.Entidades.Cliente>();
            return (vacio, totalSinSponsor, new Dictionary<Guid, Interviniente>(), p, t);
        }

        var clientesPorIdsSinSponsor = await _clienteRepositorio.ObtenerPorIdsConIntervinienteAsync(idsClientesSinSponsor, cancellationToken);

        var porIdSinSponsor = (clientesPorIdsSinSponsor ?? new List<Cliente.Dominio.Entidades.Cliente>())
            .ToDictionary(c => c.IdClientes, c => c);
        var clientesOrdenadosSinSponsor = idsClientesSinSponsor
            .Select(id => porIdSinSponsor.GetValueOrDefault(id))
            .Where(c => c != null)
            .Cast<Cliente.Dominio.Entidades.Cliente>()
            .ToList();

        var intervinientesDictSinSponsor = clientesOrdenadosSinSponsor
            .Where(c => c.Interviniente != null)
            .Select(c => new { c.IdIntervinientes, c.Interviniente })
            .ToDictionary(x => x.IdIntervinientes, x => x.Interviniente!);

        return (clientesOrdenadosSinSponsor, totalSinSponsor, intervinientesDictSinSponsor, p, t);
    }

    /// <summary>
    /// Construye la lista de clientes listado aplicando filtros.
    /// Si una misma persona (identificador + sponsor) tiene ambos roles (Titular y Contratante), se muestra una sola fila priorizando el rol Titular.
    /// </summary>
    /// <param name="mapaCiudades">Mapa código/GUID ciudad -> nombre, cargado una vez para evitar N+1 al resolver ubicaciones.</param>
    /// <param name="titularesPorContratante">Titulares asociados por IdCliente contratante (para rellenar TitularesAsociados).</param>
    private static async Task<List<ClienteListadoDto>> ConstruirClientesListadoAsync(
        List<Cliente.Dominio.Entidades.Cliente> clientes,
        Dictionary<Guid, Interviniente> intervinientesDict,
        Dictionary<Guid, string> rolPorCliente,
        Dictionary<Guid, string> nombresSponsorsDict,
        IReadOnlyDictionary<string, string> mapaCiudades,
        IReadOnlyDictionary<Guid, List<Cliente.Dominio.Entidades.Cliente>> titularesPorContratante,
        ConsultarClientesListadoRequest request)
    {
        var clientesActivos = clientes.Where(c => c.Activo).ToList();
        var tareasDto = clientesActivos
            .SelectMany(c => ObtenerTareasDtoParaCliente(c, intervinientesDict, rolPorCliente, nombresSponsorsDict, mapaCiudades, titularesPorContratante, request))
            .ToList();

        var resultadosDto = await Task.WhenAll(tareasDto);
        var clientesListado = resultadosDto.Where(dto => dto != null).Cast<ClienteListadoDto>().ToList();

        return request.IdSponsor.HasValue
            ? ColapsarListadoConIdSponsor(clientesListado)
            : ColapsarListadoSinIdSponsor(clientesListado);
    }

    /// <summary>
    /// Devuelve las tareas para construir los DTOs de listado de un cliente (una para empresa, varias por rol si es persona).
    /// </summary>
    private static IEnumerable<Task<ClienteListadoDto?>> ObtenerTareasDtoParaCliente(
        Cliente.Dominio.Entidades.Cliente cliente,
        Dictionary<Guid, Interviniente> intervinientesDict,
        Dictionary<Guid, string> rolPorCliente,
        Dictionary<Guid, string> nombresSponsorsDict,
        IReadOnlyDictionary<string, string> mapaCiudades,
        IReadOnlyDictionary<Guid, List<Cliente.Dominio.Entidades.Cliente>> titularesPorContratante,
        ConsultarClientesListadoRequest request)
    {
        var rolCompleto = rolPorCliente.GetValueOrDefault(cliente.IdClientes, RolSinRol);
        if (rolCompleto == RolSinRol)
        {
            yield break;
        }

        var interviniente = intervinientesDict.GetValueOrDefault(cliente.IdIntervinientes);
        var tipoIdentificador = interviniente != null ? ObtenerTipoIdentificador(interviniente.IdCatTipoIdentificacion) : null;
        var esEmpresa = EsTipoIdentificadorSinRol(tipoIdentificador);

        if (esEmpresa)
        {
            yield return ConstruirClienteListadoDtoAsync(cliente, intervinientesDict, string.Empty, nombresSponsorsDict, mapaCiudades, titularesPorContratante, request);
            yield break;
        }

        foreach (var rolParaFila in ObtenerRolesParaFilasSeparadas(rolCompleto))
        {
            yield return ConstruirClienteListadoDtoAsync(cliente, intervinientesDict, rolParaFila, nombresSponsorsDict, mapaCiudades, titularesPorContratante, request);
        }
    }

    /// <summary>
    /// Colapsa el listado con IdSponsor: una fila por (identificador, sponsor), priorizando Titular.
    /// </summary>
    private static List<ClienteListadoDto> ColapsarListadoConIdSponsor(List<ClienteListadoDto> clientesListado)
    {
        return clientesListado
            .GroupBy(c => (Identificador: c.Identificador?.Trim() ?? string.Empty, IdSponsor: c.IdSponsor?.Trim() ?? string.Empty))
            .Select(g =>
            {
                var conTitular = g.FirstOrDefault(c => c.Rol == RolTitular);
                return conTitular ?? g.First();
            })
            .ToList();
    }

    /// <summary>
    /// Colapsa el listado sin IdSponsor: una sola fila por persona; clave = identificador normalizado (o Id si no hay identificador).
    /// </summary>
    private static List<ClienteListadoDto> ColapsarListadoSinIdSponsor(List<ClienteListadoDto> clientesListado)
    {
        return clientesListado
            .GroupBy(ClavePersonaParaColapso, StringComparer.OrdinalIgnoreCase)
            .Select(g => CrearDtoColapsado(g))
            .ToList();
    }

    private static string ClavePersonaParaColapso(ClienteListadoDto c)
    {
        var id = (c.Identificador ?? string.Empty).Trim();
        return string.IsNullOrEmpty(id) ? c.Id ?? string.Empty : id;
    }

    private static ClienteListadoDto CrearDtoColapsado(IGrouping<string, ClienteListadoDto> g)
    {
        var conTitular = g.FirstOrDefault(c => c.Rol == RolTitular);
        var elegido = conTitular ?? g.First();
        var nombresSponsors = g
            .Select(c => c.NombreSponsor)
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var nombreSponsorColapsado = nombresSponsors.Count == 1 && !string.IsNullOrWhiteSpace(nombresSponsors[0])
            ? nombresSponsors[0]
            : "Todos";
        return new ClienteListadoDto(
            elegido.Id,
            elegido.Nombre,
            elegido.Identificador,
            elegido.TipoIdentificador,
            elegido.Ubicacion,
            elegido.IdUbicacion,
            elegido.Rol,
            elegido.Iniciales,
            IdSponsor: string.Empty,
            NombreSponsor: nombreSponsorColapsado,
            elegido.Activo,
            elegido.TitularesAsociados,
            NombresSponsors: nombresSponsors.Count > 0 ? nombresSponsors : null);
    }

    /// <summary>
    /// Devuelve los roles a mostrar como filas separadas (una fila "Titular" y otra "Contratante" si aplica).
    /// </summary>
    private static string[] ObtenerRolesParaFilasSeparadas(string rolCompleto)
    {
        if (rolCompleto == RolTitularContratante)
        {
            return new[] { RolTitular, RolContratante };
        }

        return new[] { rolCompleto };
    }

    /// <summary>
    /// Construye un DTO de cliente listado para una fila con el rol indicado.
    /// </summary>
    /// <param name="rolParaFila">Rol a mostrar en esta fila (Titular o Contratante).</param>
    /// <param name="mapaCiudades">Mapa código/GUID ciudad -> nombre; evita llamadas repetidas al catálogo.</param>
    /// <param name="titularesPorContratante">Titulares asociados por IdCliente contratante.</param>
    private static Task<ClienteListadoDto?> ConstruirClienteListadoDtoAsync(
        Cliente.Dominio.Entidades.Cliente cliente,
        Dictionary<Guid, Interviniente> intervinientesDict,
        string rolParaFila,
        Dictionary<Guid, string> nombresSponsorsDict,
        IReadOnlyDictionary<string, string> mapaCiudades,
        IReadOnlyDictionary<Guid, List<Cliente.Dominio.Entidades.Cliente>> titularesPorContratante,
        ConsultarClientesListadoRequest request)
    {
        var interviniente = intervinientesDict.GetValueOrDefault(cliente.IdIntervinientes);
        if (interviniente == null)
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
        // Empresas (tipo identificador sin rol, p. ej. RUC): rol vacío. Personas: Titular o Contratante.
        var rolFinal = EsTipoIdentificadorSinRol(tipoIdentificador) ? string.Empty : rolParaFila;
        var iniciales = CalcularIniciales(interviniente);

        IReadOnlyList<TitularListadoDto>? titularesAsociados = null;
        if (rolParaFila == RolContratante && titularesPorContratante != null && titularesPorContratante.TryGetValue(cliente.IdClientes, out var titulares) && titulares != null && titulares.Count > 0)
        {
            titularesAsociados = titulares
                .Select(t => new TitularListadoDto(
                    t.IdClientes.ToString(),
                    t.Interviniente != null ? ConstruirNombreCompleto(t.Interviniente) : "Sin nombre"))
                .ToList();
        }

        var idClienteStr = cliente.IdClientes.ToString();

        return Task.FromResult<ClienteListadoDto?>(new ClienteListadoDto(
            Id: idClienteStr,
            Nombre: nombreCompleto,
            Identificador: interviniente.NumeroIdentificacion ?? string.Empty,
            TipoIdentificador: tipoIdentificador,
            Ubicacion: ubicacion ?? string.Empty,
            IdUbicacion: idUbicacion,
            Rol: rolFinal,
            Iniciales: iniciales,
            IdSponsor: idSponsor.ToString(),
            NombreSponsor: nombreSponsor,
            Activo: cliente.Activo,
            TitularesAsociados: titularesAsociados
        ));
    }

    /// <summary>
    /// Obtiene rol (Titular/Contratante/Sin rol) e IDs de compañía por cliente desde ventas.
    /// El rol lo define la venta: IdClienteTipoContratante e IdClienteTipoTitular en Ventas relacionan cada IdCliente con su rol en esa venta.
    /// </summary>
    private async Task<(Dictionary<Guid, string> RolPorCliente, List<Guid> IdsCompaniasUnicos)> ObtenerRolYCompaniasPorClientesAsync(
        List<Guid> idsClientes,
        Guid? idCompania,
        IReadOnlyList<string> idsCatEstadoCompletado,
        CancellationToken cancellationToken)
    {
        var rolPorCliente = new Dictionary<Guid, string>();
        var idsCompaniasUnicos = new List<Guid>();

        var minimos = await _ventaRepositorio.ObtenerVentasRolMinimoParaClientesAsync(
            idsClientes,
            idCompania,
            idsCatEstadoCompletado,
            cancellationToken);

        if (minimos == null || minimos.Count == 0)
        {
            if (idsClientes != null)
            {
                foreach (var id in idsClientes)
                {
                    rolPorCliente[id] = RolSinRol;
                }
            }
            return (rolPorCliente, idsCompaniasUnicos);
        }

        idsCompaniasUnicos = minimos.Select(m => m.IdCompania).Distinct().ToList();

        foreach (var g in minimos.GroupBy(m => m.IdCliente))
        {
            var esTitular = g.Any(m => m.EsTitular);
            var esContratante = g.Any(m => m.EsContratante);
            string rol;
            if (esTitular && esContratante)
            {
                rol = RolTitularContratante;
            }
            else if (esTitular)
            {
                rol = RolTitular;
            }
            else if (esContratante)
            {
                rol = RolContratante;
            }
            else
            {
                rol = RolSinRol;
            }
            rolPorCliente[g.Key] = rol;
        }

        var idsSinRol = idsClientes?.Where(id => !rolPorCliente.ContainsKey(id)) ?? Enumerable.Empty<Guid>();
        foreach (var id in idsSinRol)
        {
            rolPorCliente[id] = RolSinRol;
        }

        return (rolPorCliente, idsCompaniasUnicos);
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
    /// Carga el catálogo de ciudades una vez (con cache 10 min) y devuelve un mapa código/GUID -> nombre para evitar N+1 en el listado.
    /// </summary>
    private async Task<IReadOnlyDictionary<string, string>> ObtenerMapaCiudadesAsync(CancellationToken cancellationToken)
    {
        var result = await _cache.GetOrCreateAsync(ClaveCacheMapaCiudades, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TtlMapaCiudades;
            return await ConstruirMapaCiudadesDesdeCatalogoAsync(cancellationToken);
        }) ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        return result;
    }

    /// <summary>
    /// Construye el mapa código/GUID -> nombre de ciudades desde el catálogo (para uso en cache).
    /// </summary>
    private async Task<Dictionary<string, string>> ConstruirMapaCiudadesDesdeCatalogoAsync(CancellationToken cancellationToken)
    {
        try
        {
            var catalogo = await _servicioCatalogos.ObtenerCatalogoCompletoAsync("ciudades", cancellationToken);
            if (catalogo?.Variables == null || catalogo.Variables.Count == 0)
            {
                return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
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
            _loggerEventGrid.Error(
                "Error al cargar mapa de ciudades para listado; ubicaciones pueden quedar vacías",
                ex);
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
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

    /// <summary>
    /// Indica si el rol incluye Contratante (Contratante o Titular, Contratante).
    /// </summary>
    private static bool EsRolContratante(string? rol)
    {
        return rol == RolContratante || rol == RolTitularContratante;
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
