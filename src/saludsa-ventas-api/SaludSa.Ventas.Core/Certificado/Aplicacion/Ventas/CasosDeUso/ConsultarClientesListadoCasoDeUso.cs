using System.Diagnostics;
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

    /// <summary>
    /// Ejecuta la consulta de listado de clientes
    /// </summary>
    public async Task<ConsultarClientesListadoResponse> EjecutarAsync(
        ConsultarClientesListadoRequest request,
        CancellationToken cancellationToken = default)
    {
        var cronoTotal = Stopwatch.StartNew();
        try
        {
            // 1. Obtener clientes con intervinientes (Intervinientes → Clientes → Ventas o consulta directa)
            var swPaso = Stopwatch.StartNew();
            var (clientes, totalRegistros, intervinientesDict, paginaNormalizada, tamanoPaginaNormalizado) = await ObtenerClientesConIntervinientesAsync(request, cancellationToken);
            swPaso.Stop();
            Console.WriteLine($"[Listado clientes] Paso 1: ObtenerClientesConIntervinientes = {swPaso.ElapsedMilliseconds} ms (clientes: {clientes.Count}, total: {totalRegistros})");
            _loggerEventGrid.Info(
                "Listado clientes - Paso 1: ObtenerClientesConIntervinientes",
                new Dictionary<string, string>
                {
                    { "Paso", "ObtenerClientesConIntervinientes" },
                    { "ElapsedMs", swPaso.ElapsedMilliseconds.ToString() },
                    { "CantidadClientes", clientes.Count.ToString() },
                    { "TotalRegistros", totalRegistros.ToString() }
                });

            if (clientes.Count == 0)
            {
                cronoTotal.Stop();
                Console.WriteLine($"[Listado clientes] Total = {cronoTotal.ElapsedMilliseconds} ms (sin datos)");
                _loggerEventGrid.Info("Listado clientes - Total", new Dictionary<string, string> { { "ElapsedMs", cronoTotal.ElapsedMilliseconds.ToString() } });
                return new ConsultarClientesListadoResponse
                {
                    Clientes = new List<ClienteListadoDto>(),
                    TotalRegistros = totalRegistros,
                    Pagina = paginaNormalizada,
                    TamanoPagina = tamanoPaginaNormalizado
                };
            }

            var idsClientes = clientes.Select(c => c.IdClientes).ToList();

            // 2. Roles y compañías por clientes (Ventas)
            swPaso.Restart();
            var (rolPorCliente, idsCompaniasUnicos) = await ObtenerRolYCompaniasPorClientesAsync(idsClientes, request.IdSponsor, cancellationToken);
            swPaso.Stop();
            Console.WriteLine($"[Listado clientes] Paso 2: ObtenerRolYCompaniasPorClientes = {swPaso.ElapsedMilliseconds} ms");
            _loggerEventGrid.Info(
                "Listado clientes - Paso 2: ObtenerRolYCompaniasPorClientes",
                new Dictionary<string, string>
                {
                    { "Paso", "ObtenerRolYCompaniasPorClientes" },
                    { "ElapsedMs", swPaso.ElapsedMilliseconds.ToString() }
                });

            // 3. Nombres sponsors y mapa ciudades (paralelo)
            swPaso.Restart();
            var tareaNombresSponsors = ObtenerNombresSponsorsAsync(idsCompaniasUnicos, cancellationToken);
            var tareaMapaCiudades = ObtenerMapaCiudadesAsync(cancellationToken);
            await Task.WhenAll(tareaNombresSponsors, tareaMapaCiudades);
            var nombresSponsorsDict = await tareaNombresSponsors;
            var mapaCiudades = await tareaMapaCiudades;
            swPaso.Stop();
            Console.WriteLine($"[Listado clientes] Paso 3: NombresSponsorsYMapaCiudades = {swPaso.ElapsedMilliseconds} ms");
            _loggerEventGrid.Info(
                "Listado clientes - Paso 3: NombresSponsorsYMapaCiudades",
                new Dictionary<string, string>
                {
                    { "Paso", "NombresSponsorsYMapaCiudades" },
                    { "ElapsedMs", swPaso.ElapsedMilliseconds.ToString() }
                });

            // 4. Construir DTOs listado
            swPaso.Restart();
            var clientesListado = await ConstruirClientesListadoAsync(
                clientes,
                intervinientesDict,
                rolPorCliente,
                nombresSponsorsDict,
                mapaCiudades,
                request);
            swPaso.Stop();
            Console.WriteLine($"[Listado clientes] Paso 4: ConstruirClientesListado = {swPaso.ElapsedMilliseconds} ms (listado: {clientesListado.Count})");
            _loggerEventGrid.Info(
                "Listado clientes - Paso 4: ConstruirClientesListado",
                new Dictionary<string, string>
                {
                    { "Paso", "ConstruirClientesListado" },
                    { "ElapsedMs", swPaso.ElapsedMilliseconds.ToString() },
                    { "CantidadListado", clientesListado.Count.ToString() }
                });

            cronoTotal.Stop();
            Console.WriteLine($"[Listado clientes] TOTAL = {cronoTotal.ElapsedMilliseconds} ms (pagina: {paginaNormalizada}, tamano: {tamanoPaginaNormalizado})");
            _loggerEventGrid.Info(
                "Listado clientes - Total",
                new Dictionary<string, string>
                {
                    { "ElapsedMsTotal", cronoTotal.ElapsedMilliseconds.ToString() },
                    { "Pagina", (paginaNormalizada?.ToString() ?? "null") },
                    { "TamanoPagina", (tamanoPaginaNormalizado?.ToString() ?? "null") }
                });

            return new ConsultarClientesListadoResponse
            {
                Clientes = clientesListado,
                TotalRegistros = totalRegistros,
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
    /// Obtiene clientes con intervinientes. Flujo optimizado: Intervinientes (filtros) → Clientes → Ventas (restricción completadas).
    /// Cuando hay IdSponsor se usa ConsultarIdsClientesParaListadoDesdeIntervinientesAsync; si no, consulta directa a clientes.
    /// </summary>
    private async Task<(List<Cliente.Dominio.Entidades.Cliente> Clientes, int TotalRegistros, Dictionary<Guid, Interviniente> IntervinientesDict, int? PaginaNormalizada, int? TamanoPaginaNormalizado)> ObtenerClientesConIntervinientesAsync(
        ConsultarClientesListadoRequest request,
        CancellationToken cancellationToken)
    {
        int? paginaNormalizada = request.Pagina.HasValue ? Math.Max(1, request.Pagina.Value) : null;
        int? tamanoPaginaNormalizado = request.TamanoPagina.HasValue ? Math.Max(1, Math.Min(request.TamanoPagina.Value, 1000)) : null;

        // Siempre se exige filtro de búsqueda (nombre, apellido, cédula, etc.), con o sin IdSponsor, para no consultar todos los registros.
        if (string.IsNullOrWhiteSpace(request.Busqueda))
        {
            var p = paginaNormalizada ?? 1;
            var t = tamanoPaginaNormalizado ?? 20;
            return (new List<Cliente.Dominio.Entidades.Cliente>(), 0, new Dictionary<Guid, Interviniente>(), p, t);
        }

        // Flujo Intervinientes → Clientes → Ventas: cuando hay IdSponsor (filtro por sponsor y ventas completadas)
        if (request.IdSponsor.HasValue)
        {
            var p = paginaNormalizada ?? 1;
            var t = tamanoPaginaNormalizado ?? 1000;
            var filtrosCliente = new ConsultarClientesFiltros(
                IdCompania: request.IdSponsor,
                Busqueda: request.Busqueda,
                IdsClientes: null,
                IdSponsorRestriccionVentasCompletadas: request.IdSponsor,
                IdsCatEstadoCompletadoRestriccion: VentaConsultaHelper.IdsCatEstadoCompletado);

            var swIds = Stopwatch.StartNew();
            var (idsClientes, totalDesdeIntervinientes) = await _clienteRepositorio.ConsultarIdsClientesParaListadoDesdeIntervinientesAsync(
                filtrosCliente,
                p,
                t,
                cancellationToken);
            swIds.Stop();
            Console.WriteLine($"[Listado clientes] Paso 1a: ConsultarIdsDesdeIntervinientes (BD) = {swIds.ElapsedMilliseconds} ms (ids: {idsClientes?.Count ?? 0}, total: {totalDesdeIntervinientes})");
            _loggerEventGrid.Info(
                "Listado clientes - Paso 1a: ConsultarIdsDesdeIntervinientes (BD)",
                new Dictionary<string, string>
                {
                    { "Paso", "ConsultarIdsDesdeIntervinientes" },
                    { "ElapsedMs", swIds.ElapsedMilliseconds.ToString() },
                    { "CantidadIds", (idsClientes?.Count ?? 0).ToString() },
                    { "TotalRegistros", totalDesdeIntervinientes.ToString() }
                });

            if (idsClientes == null || idsClientes.Count == 0)
            {
                var vacio = new List<Cliente.Dominio.Entidades.Cliente>();
                return (vacio, totalDesdeIntervinientes, new Dictionary<Guid, Interviniente>(), p, t);
            }

            var swCargar = Stopwatch.StartNew();
            var clientesPorIds = await _clienteRepositorio.ObtenerPorIdsConIntervinienteAsync(idsClientes, cancellationToken);
            swCargar.Stop();
            Console.WriteLine($"[Listado clientes] Paso 1b: ObtenerPorIdsConInterviniente (BD) = {swCargar.ElapsedMilliseconds} ms");
            _loggerEventGrid.Info(
                "Listado clientes - Paso 1b: ObtenerPorIdsConInterviniente (BD)",
                new Dictionary<string, string>
                {
                    { "Paso", "ObtenerPorIdsConInterviniente" },
                    { "ElapsedMs", swCargar.ElapsedMilliseconds.ToString() }
                });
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

        // Sin IdSponsor: consulta directa a Clientes con Include Interviniente (sin restricción por ventas)
        var filtrosSinSponsor = new ConsultarClientesFiltros(
            IdCompania: request.IdSponsor,
            Busqueda: request.Busqueda,
            IdsClientes: null,
            IdSponsorRestriccionVentasCompletadas: null,
            IdsCatEstadoCompletadoRestriccion: null);

        List<Cliente.Dominio.Entidades.Cliente> clientes;
        int totalRegistros;
        var swConsulta = Stopwatch.StartNew();

        if (request.Pagina.HasValue && request.TamanoPagina.HasValue)
        {
            var p = Math.Max(1, request.Pagina.Value);
            var t = Math.Max(1, Math.Min(request.TamanoPagina.Value, 1000));
            paginaNormalizada = p;
            tamanoPaginaNormalizado = t;
            var (clientesPaginados, total) = await _clienteRepositorio.ConsultarConIntervinienteAsync(
                filtrosSinSponsor,
                p,
                t,
                cancellationToken);
            clientes = clientesPaginados ?? new List<Cliente.Dominio.Entidades.Cliente>();
            totalRegistros = total;
        }
        else
        {
            var clientesTodos = await _clienteRepositorio.ConsultarTodosConIntervinienteAsync(
                filtrosSinSponsor,
                cancellationToken);
            clientes = clientesTodos ?? new List<Cliente.Dominio.Entidades.Cliente>();
            totalRegistros = clientes.Count;
        }

        swConsulta.Stop();
        Console.WriteLine($"[Listado clientes] Paso 1 (sin IdSponsor): ConsultarConInterviniente = {swConsulta.ElapsedMilliseconds} ms (clientes: {clientes?.Count ?? 0})");
        _loggerEventGrid.Info(
            "Listado clientes - Paso 1 (sin IdSponsor): ConsultarConInterviniente",
            new Dictionary<string, string>
            {
                { "Paso", "ConsultarConInterviniente" },
                { "ElapsedMs", swConsulta.ElapsedMilliseconds.ToString() },
                { "CantidadClientes", (clientes?.Count ?? 0).ToString() }
            });

        var clientesNoNull = clientes ?? new List<Cliente.Dominio.Entidades.Cliente>();
        var intervinientesDictSinSponsor = clientesNoNull
            .Where(c => c.Interviniente != null)
            .Select(c => new { c.IdIntervinientes, c.Interviniente })
            .ToDictionary(x => x.IdIntervinientes, x => x.Interviniente!);

        return (clientesNoNull, totalRegistros, intervinientesDictSinSponsor, paginaNormalizada, tamanoPaginaNormalizado);
    }

    /// <summary>
    /// Construye la lista de clientes listado aplicando filtros.
    /// Agrupa por identificador (misma persona en varios sponsors) y devuelve un solo registro por cliente,
    /// usando el último IdSponsor y NombreSponsor encontrados en el grupo.
    /// </summary>
    /// <param name="mapaCiudades">Mapa código/GUID ciudad -> nombre, cargado una vez para evitar N+1 al resolver ubicaciones.</param>
    private static async Task<List<ClienteListadoDto>> ConstruirClientesListadoAsync(
        List<Cliente.Dominio.Entidades.Cliente> clientes,
        Dictionary<Guid, Interviniente> intervinientesDict,
        Dictionary<Guid, string> rolPorCliente,
        Dictionary<Guid, string> nombresSponsorsDict,
        IReadOnlyDictionary<string, string> mapaCiudades,
        ConsultarClientesListadoRequest request)
    {
        var clientesActivos = clientes.Where(c => c.Activo).ToList();
        var tareasDto = clientesActivos.Select(cliente =>
            ConstruirClienteListadoDtoAsync(
                cliente,
                intervinientesDict,
                rolPorCliente,
                nombresSponsorsDict,
                mapaCiudades,
                request));
        var resultadosDto = await Task.WhenAll(tareasDto);
        var clientesListado = resultadosDto.Where(dto => dto != null).Cast<ClienteListadoDto>().ToList();

        return clientesListado
            .GroupBy(c => c.Identificador?.Trim() ?? string.Empty)
            .Select(g => g.Last())
            .ToList();
    }

    /// <summary>
    /// Construye un DTO de cliente listado aplicando filtros
    /// </summary>
    /// <param name="mapaCiudades">Mapa código/GUID ciudad -> nombre; evita llamadas repetidas al catálogo.</param>
    /// <param name="rolPorCliente">Rol (Titular/Contratante/Sin rol) por IdCliente.</param>
    private static Task<ClienteListadoDto?> ConstruirClienteListadoDtoAsync(
        Cliente.Dominio.Entidades.Cliente cliente,
        Dictionary<Guid, Interviniente> intervinientesDict,
        Dictionary<Guid, string> rolPorCliente,
        Dictionary<Guid, string> nombresSponsorsDict,
        IReadOnlyDictionary<string, string> mapaCiudades,
        ConsultarClientesListadoRequest request)
    {
        var interviniente = intervinientesDict.GetValueOrDefault(cliente.IdIntervinientes);
        if (interviniente == null)
        {
            return Task.FromResult<ClienteListadoDto?>(null);
        }
        var rol = rolPorCliente.GetValueOrDefault(cliente.IdClientes, RolSinRol);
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
    /// Obtiene rol (Titular/Contratante/Sin rol) e IDs de compañía por cliente usando consulta ligera (solo columnas necesarias).
    /// </summary>
    private async Task<(Dictionary<Guid, string> RolPorCliente, List<Guid> IdsCompaniasUnicos)> ObtenerRolYCompaniasPorClientesAsync(
        List<Guid> idsClientes,
        Guid? idCompania,
        CancellationToken cancellationToken)
    {
        var rolPorCliente = new Dictionary<Guid, string>();
        var idsCompaniasUnicos = new List<Guid>();

        var minimos = await _ventaRepositorio.ObtenerVentasRolMinimoParaClientesAsync(
            idsClientes,
            idCompania,
            VentaConsultaHelper.IdsCatEstadoCompletado,
            cancellationToken);

        if (minimos == null || minimos.Count == 0)
        {
            foreach (var id in idsClientes)
            {
                rolPorCliente[id] = RolSinRol;
            }
            return (rolPorCliente, idsCompaniasUnicos);
        }

        idsCompaniasUnicos = minimos.Select(m => m.IdCompania).Distinct().ToList();

        foreach (var g in minimos.GroupBy(m => m.IdCliente))
        {
            var esTitular = g.Any(m => m.EsTitular);
            var esContratante = g.Any(m => m.EsContratante);
            string rol;
            if (esTitular)
            {
                rol = "Titular";
            }
            else if (esContratante)
            {
                rol = "Contratante";
            }
            else
            {
                rol = RolSinRol;
            }
            rolPorCliente[g.Key] = rol;
        }

        foreach (var id in idsClientes.Where(id => !rolPorCliente.ContainsKey(id)))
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
            _loggerEventGrid.Warning(
                "Error al cargar mapa de ciudades para listado; ubicaciones pueden quedar vacías",
                new Dictionary<string, string> { { "Mensaje", ex.Message } });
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
