using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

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
    private const string ClaveCacheMapaCiudades = "FichaCliente:MapaCiudades";
    private static readonly TimeSpan TtlMapaCiudades = TimeSpan.FromMinutes(10);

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
        var sw = Stopwatch.StartNew();
        try
        {
            Console.WriteLine($"[FichaCliente/Clientes] Inicio request. IdSponsor={request.IdSponsor}, Pagina={request.Pagina}, TamanoPagina={request.TamanoPagina}");

            // Obtener clientes con intervinientes incluidos en una sola consulta
            var (clientes, totalRegistros, intervinientesDict, paginaNormalizada, tamanoPaginaNormalizado) = await ObtenerClientesConIntervinientesAsync(request, cancellationToken);
            Console.WriteLine($"[FichaCliente/Clientes] ObtenerClientesConIntervinientesAsync: {sw.ElapsedMilliseconds} ms (clientes={clientes.Count}, total={totalRegistros})");

            if (clientes.Count == 0)
            {
                Console.WriteLine($"[FichaCliente/Clientes] Fin (lista vacía): {sw.ElapsedMilliseconds} ms total");
                return new ConsultarClientesListadoResponse
                {
                    Clientes = new List<ClienteListadoDto>(),
                    TotalRegistros = totalRegistros,
                    Pagina = paginaNormalizada,
                    TamanoPagina = tamanoPaginaNormalizado
                };
            }

            var idsClientes = clientes.Select(c => c.IdClientes).ToList();
            var (rolPorCliente, idsCompaniasUnicos) = await ObtenerRolYCompaniasPorClientesAsync(idsClientes, request.IdSponsor, cancellationToken);
            Console.WriteLine($"[FichaCliente/Clientes] ObtenerRolYCompaniasPorClientesAsync: {sw.ElapsedMilliseconds} ms (idsCompanias={idsCompaniasUnicos.Count})");

            var t0 = sw.ElapsedMilliseconds;
            var tareaNombresSponsors = ObtenerNombresSponsorsAsync(idsCompaniasUnicos, cancellationToken);
            var tareaMapaCiudades = ObtenerMapaCiudadesAsync(cancellationToken);
            await Task.WhenAll(tareaNombresSponsors, tareaMapaCiudades);
            var nombresSponsorsDict = await tareaNombresSponsors;
            var mapaCiudades = await tareaMapaCiudades;
            Console.WriteLine($"[FichaCliente/Clientes] NombresSponsors + MapaCiudades (paralelo): {sw.ElapsedMilliseconds - t0} ms (total hasta aquí: {sw.ElapsedMilliseconds} ms)");

            var t1 = sw.ElapsedMilliseconds;
            var clientesListado = await ConstruirClientesListadoAsync(
                clientes,
                intervinientesDict,
                rolPorCliente,
                nombresSponsorsDict,
                mapaCiudades,
                request,
                cancellationToken);
            Console.WriteLine($"[FichaCliente/Clientes] ConstruirClientesListadoAsync: {sw.ElapsedMilliseconds - t1} ms");

            Console.WriteLine($"[FichaCliente/Clientes] Fin OK: {sw.ElapsedMilliseconds} ms total");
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
            Console.WriteLine($"[FichaCliente/Clientes] Error a los {sw.ElapsedMilliseconds} ms: {ex.Message}");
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
        var sw = Stopwatch.StartNew();
        int? paginaNormalizada = request.Pagina.HasValue ? Math.Max(1, request.Pagina.Value) : null;
        int? tamanoPaginaNormalizado = request.TamanoPagina.HasValue ? Math.Max(1, Math.Min(request.TamanoPagina.Value, 1000)) : null;

        // Ruta optimizada: IdSponsor sin búsqueda y con paginación → paginar IDs en BD y cargar solo esa página de clientes
        if (request.IdSponsor.HasValue
            && string.IsNullOrWhiteSpace(request.Busqueda)
            && paginaNormalizada.HasValue
            && tamanoPaginaNormalizado.HasValue)
        {
            var t0 = sw.ElapsedMilliseconds;
            var (idsPagina, totalPagina) = await _ventaRepositorio.ObtenerIdsClientesUnicosVentasCompletadasPaginadoAsync(
                request.IdSponsor.Value,
                VentaConsultaHelper.IdsCatEstadoCompletado,
                paginaNormalizada.Value,
                tamanoPaginaNormalizado.Value,
                cancellationToken);
            Console.WriteLine($"[FichaCliente/Clientes]   -> ObtenerIdsClientesUnicosVentasCompletadasPaginadoAsync: {sw.ElapsedMilliseconds - t0} ms (ids={idsPagina?.Count ?? 0}, total={totalPagina})");

            if (idsPagina == null || idsPagina.Count == 0)
            {
                var vacio = new List<Cliente.Dominio.Entidades.Cliente>();
                return (vacio, totalPagina, new Dictionary<Guid, Interviniente>(), paginaNormalizada, tamanoPaginaNormalizado);
            }

            var t1 = sw.ElapsedMilliseconds;
            var clientesPorIds = await _clienteRepositorio.ObtenerPorIdsConIntervinienteAsync(idsPagina, cancellationToken);
            Console.WriteLine($"[FichaCliente/Clientes]   -> ObtenerPorIdsConIntervinienteAsync: {sw.ElapsedMilliseconds - t1} ms");

            // Mantener el orden de la página de IDs (la BD puede devolver en otro orden)
            var porId = (clientesPorIds ?? new List<Cliente.Dominio.Entidades.Cliente>())
                .ToDictionary(c => c.IdClientes, c => c);
            var clientesOrdenados = idsPagina
                .Select(id => porId.GetValueOrDefault(id))
                .Where(c => c != null)
                .Cast<Cliente.Dominio.Entidades.Cliente>()
                .ToList();

            var intervinientesDictPagina = clientesOrdenados
                .Where(c => c.Interviniente != null)
                .Select(c => new { c.IdIntervinientes, c.Interviniente })
                .ToDictionary(x => x.IdIntervinientes, x => x.Interviniente!);

            return (clientesOrdenados, totalPagina, intervinientesDictPagina, paginaNormalizada, tamanoPaginaNormalizado);
        }

        // Ruta con IdSponsor y búsqueda (o sin paginación): restricción en BD por ventas completadas del sponsor, sin materializar IDs
        var filtrosCliente = new ConsultarClientesFiltros(
            IdCompania: request.IdSponsor,
            Busqueda: request.Busqueda,
            IdsClientes: null,
            IdSponsorRestriccionVentasCompletadas: request.IdSponsor,
            IdsCatEstadoCompletadoRestriccion: request.IdSponsor.HasValue ? VentaConsultaHelper.IdsCatEstadoCompletado : null);

        List<Cliente.Dominio.Entidades.Cliente> clientes;
        int totalRegistros;

        if (request.Pagina.HasValue && request.TamanoPagina.HasValue)
        {
            var p = Math.Max(1, request.Pagina.Value);
            var t = Math.Max(1, Math.Min(request.TamanoPagina.Value, 1000));
            paginaNormalizada = p;
            tamanoPaginaNormalizado = t;
            var t0 = sw.ElapsedMilliseconds;
            var (clientesPaginados, total) = await _clienteRepositorio.ConsultarConIntervinienteAsync(
                filtrosCliente,
                p,
                t,
                cancellationToken);
            Console.WriteLine($"[FichaCliente/Clientes]   -> ConsultarConIntervinienteAsync: {sw.ElapsedMilliseconds - t0} ms");
            clientes = clientesPaginados ?? new List<Cliente.Dominio.Entidades.Cliente>();
            totalRegistros = total;
        }
        else
        {
            var t0 = sw.ElapsedMilliseconds;
            var clientesTodos = await _clienteRepositorio.ConsultarTodosConIntervinienteAsync(
                filtrosCliente,
                cancellationToken);
            Console.WriteLine($"[FichaCliente/Clientes]   -> ConsultarTodosConIntervinienteAsync: {sw.ElapsedMilliseconds - t0} ms");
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
    /// No se incluyen facturadores. Usa consulta optimizada que solo proyecta IDs en BD (sin cargar todas las ventas).
    /// </summary>
    private async Task<List<Guid>> ObtenerIdsClientesDesdeVentasCompletadasAsync(Guid idSponsor, CancellationToken cancellationToken)
    {
        return await _ventaRepositorio.ObtenerIdsClientesUnicosVentasCompletadasAsync(
            idSponsor,
            VentaConsultaHelper.IdsCatEstadoCompletado,
            cancellationToken);
    }

    /// <summary>
    /// Construye la lista de clientes listado aplicando filtros.
    /// Agrupa por identificador (misma persona en varios sponsors) y devuelve un solo registro por cliente,
    /// usando el último IdSponsor y NombreSponsor encontrados en el grupo.
    /// </summary>
    /// <param name="mapaCiudades">Mapa código/GUID ciudad -> nombre, cargado una vez para evitar N+1 al resolver ubicaciones.</param>
    /// <param name="rolPorCliente">Rol (Titular/Contratante/Sin rol) por IdCliente.</param>
    private async Task<List<ClienteListadoDto>> ConstruirClientesListadoAsync(
        List<Cliente.Dominio.Entidades.Cliente> clientes,
        Dictionary<Guid, Interviniente> intervinientesDict,
        Dictionary<Guid, string> rolPorCliente,
        Dictionary<Guid, string> nombresSponsorsDict,
        IReadOnlyDictionary<string, string> mapaCiudades,
        ConsultarClientesListadoRequest request,
        CancellationToken cancellationToken)
    {
        var clientesActivos = clientes.Where(c => c.Activo).ToList();
        var tareasDto = clientesActivos.Select(cliente =>
            ConstruirClienteListadoDtoAsync(
                cliente,
                intervinientesDict,
                rolPorCliente,
                nombresSponsorsDict,
                mapaCiudades,
                request,
                cancellationToken));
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
        ConsultarClientesListadoRequest request,
        CancellationToken cancellationToken)
    {
        var interviniente = intervinientesDict.GetValueOrDefault(cliente.IdIntervinientes);
        if (interviniente == null)
        {
            return Task.FromResult<ClienteListadoDto?>(null);
        }
        var rol = rolPorCliente.GetValueOrDefault(cliente.IdClientes, "Sin rol");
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

        var sw = Stopwatch.StartNew();
        var minimos = await _ventaRepositorio.ObtenerVentasRolMinimoParaClientesAsync(
            idsClientes,
            idCompania,
            VentaConsultaHelper.IdsCatEstadoCompletado,
            cancellationToken);
        Console.WriteLine($"[FichaCliente/Clientes]   -> ObtenerVentasRolMinimoParaClientesAsync: {sw.ElapsedMilliseconds} ms (registros={minimos?.Count ?? 0})");

        if (minimos == null || minimos.Count == 0)
        {
            foreach (var id in idsClientes)
            {
                rolPorCliente[id] = "Sin rol";
            }
            return (rolPorCliente, idsCompaniasUnicos);
        }

        idsCompaniasUnicos = minimos.Select(m => m.IdCompania).Distinct().ToList();

        foreach (var g in minimos.GroupBy(m => m.IdCliente))
        {
            var esTitular = g.Any(m => m.EsTitular);
            var esContratante = g.Any(m => m.EsContratante);
            var rol = esTitular ? "Titular" : (esContratante ? "Contratante" : "Sin rol");
            rolPorCliente[g.Key] = rol;
        }

        foreach (var id in idsClientes.Where(id => !rolPorCliente.ContainsKey(id)))
        {
            rolPorCliente[id] = "Sin rol";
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
        var sw = Stopwatch.StartNew();
        var tareas = idsCompanias.Select(async idCompania =>
        {
            var nombre = await ObtenerNombreSponsorPorCompaniaAsync(idCompania, cancellationToken);
            return (idCompania, nombre);
        });
        var resultados = await Task.WhenAll(tareas);
        Console.WriteLine($"[FichaCliente/Clientes]   -> ObtenerNombresSponsorsAsync ({idsCompanias.Count} compañías): {sw.ElapsedMilliseconds} ms");
        return resultados.ToDictionary(r => r.idCompania, r => r.nombre);
    }

    /// <summary>
    /// Carga el catálogo de ciudades una vez (con cache 10 min) y devuelve un mapa código/GUID -> nombre para evitar N+1 en el listado.
    /// </summary>
    private async Task<IReadOnlyDictionary<string, string>> ObtenerMapaCiudadesAsync(CancellationToken cancellationToken)
    {
        var sw = Stopwatch.StartNew();
        var result = await _cache.GetOrCreateAsync(ClaveCacheMapaCiudades, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TtlMapaCiudades;
            try
            {
                var t0 = Stopwatch.StartNew();
                var catalogo = await _servicioCatalogos.ObtenerCatalogoCompletoAsync("ciudades", cancellationToken);
                Console.WriteLine($"[FichaCliente/Clientes]   -> ObtenerCatalogoCompletoAsync(ciudades): {t0.ElapsedMilliseconds} ms (cache miss)");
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
        }) ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        Console.WriteLine($"[FichaCliente/Clientes]   -> ObtenerMapaCiudadesAsync (total, puede ser cache): {sw.ElapsedMilliseconds} ms");
        return result;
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
