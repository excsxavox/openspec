using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using Microsoft.Extensions.Caching.Memory;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Dependencias;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Entidades;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using System.Text.Json.Serialization;
using SaludSa.Compartido.Utilities.JsonConverters;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para consultar productos (planes/pólizas) de un cliente
/// Incluye cache local para evitar saturación de consultas a BD y servicios externos
/// </summary>
public class ConsultarProductosClienteCasoDeUso : IConsultarProductosClienteCasoDeUso
{
    private const long SPONSOR_ID_DEFAULT = 9L;

    private readonly RepositoriosProductosCliente _repositorios;
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly IServicioUsuarios _servicioUsuarios;
    private readonly IServicioDependientes _servicioDependientes;
    private readonly IConsultarInfoClienteCasoDeUso _consultarInfoClienteCasoDeUso;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IMemoryCache _cache;

    // Tiempos de expiración del cache
    private static readonly TimeSpan TiempoExpiracionProductos = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan TiempoExpiracionNombresPlanes = TimeSpan.FromMinutes(30);

    // Prefijos para las claves de cache
    private const string PrefijoCacheProductos = "productos_cliente_";
    private const string PrefijoCacheNombrePlan = "nombre_plan_";
    private const string PrefijoCacheLock = "lock_productos_";

    // Claves para logging
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogClaveCache = "ClaveCache";
    private const string ClaveLogNumeroIdentificacion = "NumeroIdentificacion";
    private const string ClaveLogIdCliente = "IdCliente";
    private const string ClaveLogIdCompania = "IdCompania";
    private const string ClaveLogNumeroCertificado = "NumeroCertificado";
    private const string ClaveLogIdVenta = "IdVenta";

    // Formato de fecha
    private const string FormatoFechaDdMmYyyy = "dd-MM-yyyy";

    // Semáforos para evitar cache stampede (múltiples consultas simultáneas cuando expira el cache)
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new();

    [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "S107:Methods should not have too many parameters", Justification = "Dependencias del caso de uso; agrupar en contenedor requeriría refactor mayor.")]
    public ConsultarProductosClienteCasoDeUso(
        RepositoriosProductosCliente repositorios,
        IServicioCatalogos servicioCatalogos,
        IServicioUsuarios servicioUsuarios,
        IServicioDependientes servicioDependientes,
        IConsultarInfoClienteCasoDeUso consultarInfoClienteCasoDeUso,
        ILoggerPort loggerEventGrid,
        IMemoryCache cache)
    {
        _repositorios = repositorios ?? throw new ArgumentNullException(nameof(repositorios));
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _servicioUsuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
        _servicioDependientes = servicioDependientes ?? throw new ArgumentNullException(nameof(servicioDependientes));
        _consultarInfoClienteCasoDeUso = consultarInfoClienteCasoDeUso ?? throw new ArgumentNullException(nameof(consultarInfoClienteCasoDeUso));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
    }

    /// <summary>
    /// Ejecuta la consulta de productos del cliente con cache para evitar saturación
    /// </summary>
    public async Task<ConsultarProductosClienteResponse> EjecutarAsync(
        ConsultarProductosClienteRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Generar clave de cache para los productos
            var claveCache = GenerarClaveCacheProductos(request);
            var claveLock = $"{PrefijoCacheLock}{claveCache}";

            // Intentar obtener desde cache (primer intento rápido)
            if (_cache.TryGetValue(claveCache, out ConsultarProductosClienteResponse? respuestaCache) && respuestaCache != null)
            {
                _loggerEventGrid.Info(
                    "Productos obtenidos desde cache",
                    new Dictionary<string, string>
                    {
                        { ClaveLogClaveCache, claveCache },
                        { "TotalProductos", respuestaCache.TotalRegistros.ToString() }
                    });
                // Retornar una copia para evitar problemas de referencias compartidas
                // Aunque los records son inmutables, las listas internas podrían causar problemas
                return CrearCopiaRespuesta(respuestaCache);
            }

            // Obtener o crear semáforo para esta clave (evita cache stampede)
            var semaforo = _locks.GetOrAdd(claveLock, _ => new SemaphoreSlim(1, 1));

            // Esperar para evitar múltiples consultas simultáneas
            await semaforo.WaitAsync(cancellationToken);

            try
            {
                // Verificar nuevamente después de adquirir el lock (double-check pattern)
                if (_cache.TryGetValue(claveCache, out respuestaCache) && respuestaCache != null)
                {
                    _loggerEventGrid.Info(
                        "Productos obtenidos desde cache (después de lock)",
                        new Dictionary<string, string>
                        {
                            { ClaveLogClaveCache, claveCache },
                            { "TotalProductos", respuestaCache.TotalRegistros.ToString() }
                        });
                    // Retornar una copia para evitar problemas de referencias compartidas
                    return CrearCopiaRespuesta(respuestaCache);
                }

                var sw = Stopwatch.StartNew();

                // Obtener productos desde los repositorios (solo ventas en estado COMPLETADO)
                var productosDominio = await ObtenerProductosAsync(
                    request.NumeroIdentificacion,
                    request.IdCliente,
                    request.SoloActivos,
                    cancellationToken);

                var msProductos = sw.ElapsedMilliseconds;
                _loggerEventGrid.Info(
                    "ProductosCliente [tiempo] ObtenerProductosAsync",
                    new Dictionary<string, string> { { "ms", msProductos.ToString() } });
                Console.WriteLine($"[ProductosCliente tiempo] ObtenerProductosAsync: {msProductos} ms");

                var listaProductos = productosDominio.ToList();

                // Catálogos de planes y dependientes en paralelo para reducir tiempo total
                var tCatalogos = sw.ElapsedMilliseconds;
                var tareaCatalogos = ObtenerCatalogosPlanesPorCompaniaAsync(listaProductos, cancellationToken);
                var certificadosDistintos = listaProductos
                    .Where(p => !string.IsNullOrWhiteSpace(p.NumeroCertificado))
                    .Select(p => p.NumeroCertificado!.Trim())
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
                var tareaDependientes = CargarDependientesPorCertificadoAsync(certificadosDistintos, cancellationToken);

                await Task.WhenAll(tareaCatalogos, tareaDependientes);

                var msCatalogosDeps = sw.ElapsedMilliseconds - tCatalogos;
                _loggerEventGrid.Info(
                    "ProductosCliente [tiempo] CatalogosYDependientes",
                    new Dictionary<string, string> { { "ms", msCatalogosDeps.ToString() } });
                Console.WriteLine($"[ProductosCliente tiempo] CatalogosYDependientes: {msCatalogosDeps} ms");

                var catalogosPorCompania = await tareaCatalogos;
                var dependientesPorCertificado = await tareaDependientes;

                // Transformar a DTOs de aplicación
                var tMapeo = sw.ElapsedMilliseconds;
                var productosDto = new List<ProductoClienteDto>();

                foreach (var producto in listaProductos)
                {
                    var planesDict = catalogosPorCompania.GetValueOrDefault(producto.IdCompania)
                        ?? new Dictionary<int, PlanCompletoInfo>();
                    var nombrePlan = MappingHelper.ObtenerNombrePlan(producto.IdPlan, planesDict)
                        ?? $"Plan {producto.IdPlan}";

                    var rol = DeterminarRol(producto);

                    var fechaCoberturaDesde = FormatearFecha(producto.FechaVenta ?? producto.FechaCreacion);
                    var fechaCoberturaHasta = producto.CoberturaHasta.HasValue
                        ? FormatearFecha(producto.CoberturaHasta)
                        : CalcularFechaCoberturaHasta(
                            producto.FechaCreacion,
                            producto.IdCatPeriodicidadPago);

                    var dependientes = string.IsNullOrWhiteSpace(producto.NumeroCertificado)
                        ? new List<DependienteDto>()
                        : dependientesPorCertificado.GetValueOrDefault(producto.NumeroCertificado.Trim(), new List<DependienteDto>());

                    // Respuesta reducida: solo datos de la ficha (id venta, nombre, rol, poliza, certificado, fechas, tarifa, dependientes). Pagos se consultan por separado vía ficha-cliente/pagos.
                    var productoDto = new ProductoClienteDto
                    {
                        Id = producto.IdVenta.ToString(),
                        Nombre = nombrePlan,
                        IdPoliza = GenerarIdPoliza(producto.IdVenta),
                        Certificado = producto.NumeroCertificado ?? string.Empty,
                        IdContratoAffinity = producto.IdContratoAffinity,
                        Tarifa = FormatearTarifa(producto.Monto),
                        FechaCoberturaDesde = fechaCoberturaDesde,
                        FechaCoberturaHasta = fechaCoberturaHasta,
                        FechaVenta = FormatearFecha(producto.FechaVenta ?? producto.FechaCreacion),
                        Activo = producto.Activo,
                        Rol = rol,
                        Dependientes = dependientes,
                        Pagos = null,
                        EstadoAffinity = producto.EstadoAffinity
                    };

                    productosDto.Add(productoDto);
                }

                var msMapeo = sw.ElapsedMilliseconds - tMapeo;
                _loggerEventGrid.Info(
                    "ProductosCliente [tiempo] MapeoDTOs",
                    new Dictionary<string, string> { { "ms", msMapeo.ToString() } });
                Console.WriteLine($"[ProductosCliente tiempo] MapeoDTOs: {msMapeo} ms");

                var respuesta = new ConsultarProductosClienteResponse
                {
                    Productos = productosDto,
                    TotalRegistros = productosDto.Count
                };

                var msTotal = sw.ElapsedMilliseconds;
                _loggerEventGrid.Info(
                    "ProductosCliente [tiempo] Total",
                    new Dictionary<string, string> { { "ms", msTotal.ToString() } });
                Console.WriteLine($"[ProductosCliente tiempo] Total: {msTotal} ms");

                // Guardar en cache con tiempo de expiración
                var opcionesCache = new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TiempoExpiracionProductos,
                    SlidingExpiration = TimeSpan.FromMinutes(2), // Renovar si se accede dentro de 2 minutos
                    Priority = CacheItemPriority.Normal
                };

                _cache.Set(claveCache, respuesta, opcionesCache);

                _loggerEventGrid.Info(
                    "Productos guardados en cache",
                    new Dictionary<string, string>
                    {
                        { ClaveLogClaveCache, claveCache },
                        { "TotalProductos", respuesta.TotalRegistros.ToString() },
                        { "TiempoExpiracion", TiempoExpiracionProductos.ToString() }
                    });

                return respuesta;
            }
            finally
            {
                // Liberar el semáforo
                semaforo.Release();
            }
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar productos del cliente",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogNumeroIdentificacion, request.NumeroIdentificacion ?? "null" },
                    { ClaveLogIdCliente, request.IdCliente?.ToString() ?? "null" },
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    /// <summary>
    /// Obtiene los productos del cliente desde los repositorios
    /// </summary>
    private async Task<IEnumerable<ProductoClienteDominio>> ObtenerProductosAsync(
        string? numeroIdentificacion,
        Guid? idCliente,
        bool soloActivos,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var sw = Stopwatch.StartNew();

            var idClienteConsulta = await ResolverIdClienteConsultaAsync(
                numeroIdentificacion, idCliente, cancellationToken);

            var msResolver = sw.ElapsedMilliseconds;
            _loggerEventGrid.Info(
                "ProductosCliente [tiempo] ResolverIdCliente",
                new Dictionary<string, string> { { "ms", msResolver.ToString() } });
            Console.WriteLine($"[ProductosCliente tiempo] ResolverIdCliente: {msResolver} ms");

            if (!idClienteConsulta.HasValue)
            {
                return Enumerable.Empty<ProductoClienteDominio>();
            }

            // Una sola consulta a BD: ventas COMPLETADO + documento principal (Include).
            var tVentas = sw.ElapsedMilliseconds;
            var filtros = new ConsultarVentasFiltros(
                IdCliente: idClienteConsulta.Value,
                SoloVentasActivas: soloActivos,
                IdCatEstado: "COMPLETADO");
            var ventasConDoc = await _repositorios.VentaRepositorio.ConsultarVentasConDocumentoPrincipalAsync(
                filtros, cancellationToken);

            var msVentas = sw.ElapsedMilliseconds - tVentas;
            _loggerEventGrid.Info(
                "ProductosCliente [tiempo] ConsultarVentasConDocumentoPrincipal",
                new Dictionary<string, string>
                {
                    { "ms", msVentas.ToString() },
                    { "cantidad", ventasConDoc.Count.ToString() }
                });
            Console.WriteLine($"[ProductosCliente tiempo] ConsultarVentasConDocumentoPrincipal: {msVentas} ms (cantidad: {ventasConDoc.Count})");

            var productos = ConstruirProductosDesdeVentasConDocumento(ventasConDoc, idClienteConsulta.Value);

            return productos.OrderByDescending(p => p.FechaCreacion);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener productos del cliente",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogNumeroIdentificacion, numeroIdentificacion ?? "null" },
                    { ClaveLogIdCliente, idCliente?.ToString() ?? "null" },
                    { "SoloActivos", soloActivos.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    /// <summary>
    /// Resuelve el identificador de cliente a consultar a partir del número de identificación o del id de cliente.
    /// </summary>
    private async Task<Guid?> ResolverIdClienteConsultaAsync(
        string? numeroIdentificacion,
        Guid? idCliente,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(numeroIdentificacion))
        {
            var interviniente = await _repositorios.IntervinienteRepositorio.ObtenerPorNumeroIdentificacionAsync(
                numeroIdentificacion.Trim(), cancellationToken);

            if (interviniente != null && interviniente.Activo)
            {
                var cliente = await _repositorios.ClienteRepositorio.ObtenerPorIdIntervinienteAsync(
                    interviniente.IdIntervinientes, cancellationToken);

                if (cliente != null && cliente.Activo)
                {
                    return cliente.IdClientes;
                }
            }

            return null;
        }

        return idCliente;
    }

    /// <summary>
    /// Construye la lista de productos de dominio desde ventas ya cargadas con su documento principal (una sola consulta BD).
    /// </summary>
    private List<ProductoClienteDominio> ConstruirProductosDesdeVentasConDocumento(
        IEnumerable<VentaConDocumentoPrincipal> ventasConDoc,
        Guid idClienteConsulta)
    {
        var productos = new List<ProductoClienteDominio>();

        foreach (var (venta, documento) in ventasConDoc)
        {
            var totalDocumentos = venta.Documentos?.Count ?? 0;
            if (documento == null && venta.Documentos != null)
            {
                totalDocumentos = venta.Documentos.Count(d => d.Activo);
            }

            RegistrarWarningDocumentoSiAplica(venta, documento, totalDocumentos);

            productos.Add(new ProductoClienteDominio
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
                IdClienteConsulta = idClienteConsulta,
                NumeroCertificado = documento?.NumeroCertificado,
                IdContratoAffinity = documento?.IdContratoAffinity,
                CoberturaHasta = venta.CoberturaHasta,
                EstadoAffinity = venta.EstadoAffinity
            });
        }

        return productos;
    }

    /// <summary>
    /// Registra un warning en log si no hay documento activo o si el documento no tiene número de certificado.
    /// </summary>
    private void RegistrarWarningDocumentoSiAplica(
        Certificado.Entidades.Venta venta,
        Certificado.Entidades.Documento? documento,
        int totalDocumentos)
    {
        if (documento == null)
        {
            _loggerEventGrid.Warning(
                "No se encontró documento activo para la venta",
                new Dictionary<string, string>
                {
                    { ClaveLogIdVenta, venta.IdVentas.ToString() },
                    { "TotalDocumentos", totalDocumentos.ToString() }
                });
            return;
        }

        if (string.IsNullOrWhiteSpace(documento.NumeroCertificado))
        {
            _loggerEventGrid.Warning(
                "Documento encontrado pero sin número de certificado",
                new Dictionary<string, string>
                {
                    { ClaveLogIdVenta, venta.IdVentas.ToString() },
                    { "IdDocumento", documento.IdDocumentos.ToString() },
                    { ClaveLogNumeroCertificado, documento.NumeroCertificado ?? "null" }
                });
        }
    }

    /// <summary>
    /// Obtiene el nombre de la provincia desde el catálogo usando el código
    /// </summary>
    private async Task<string?> ObtenerNombreProvinciaAsync(
        string? codigoProvincia,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(codigoProvincia))
        {
            return null;
        }

        try
        {
            var catalogo = await _servicioCatalogos.ObtenerCatalogoCompletoAsync("provincias", cancellationToken);
            if (catalogo?.Variables == null || catalogo.Variables.Count == 0)
            {
                return null;
            }

            // Normalizar el código de búsqueda
            var codigoNormalizado = codigoProvincia.Trim().ToUpperInvariant();
            
            // Buscar la variable que coincida con el código
            // El código puede venir como GUID o como código de catálogo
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
                "Error al obtener nombre de provincia desde catálogo",
                new Dictionary<string, string>
                {
                    { "CodigoProvincia", codigoProvincia ?? "null" },
                    { ClaveLogMensaje, ex.Message }
                });
            return null;
        }
    }

    /// <summary>
    /// Obtiene el nombre de la ciudad desde el catálogo usando el código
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

            // Normalizar el código de búsqueda
            var codigoNormalizado = codigoCiudad.Trim().ToUpperInvariant();
            
            // Buscar la variable que coincida con el código
            // El código puede venir como GUID o como código de catálogo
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
                    { ClaveLogMensaje, ex.Message }
                });
            return null;
        }
    }

    /// <summary>
    /// Obtiene los catálogos de planes por compañía en paralelo (mismo criterio que listado de ventas).
    /// Usa IdAffinity (sponsorId) del servicio de usuarios por IdCompania.
    /// </summary>
    /// <param name="productos">Productos del cliente para extraer IdCompania distintos</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Diccionario IdCompania -> diccionario IdPlan -> PlanCompletoInfo</returns>
    private async Task<Dictionary<Guid, Dictionary<int, PlanCompletoInfo>>> ObtenerCatalogosPlanesPorCompaniaAsync(
        IEnumerable<ProductoClienteDominio> productos,
        CancellationToken cancellationToken)
    {
        var swCatalogos = Stopwatch.StartNew();
        var idsCompaniaDistintos = productos.Select(p => p.IdCompania).Distinct().ToList();
        if (idsCompaniaDistintos.Count == 0)
        {
            return new Dictionary<Guid, Dictionary<int, PlanCompletoInfo>>();
        }

        async Task<KeyValuePair<Guid, Dictionary<int, PlanCompletoInfo>>> CargarPorCompaniaAsync(Guid idCompania)
        {
            try
            {
                var (idAffinity, encontrado) = await _servicioUsuarios.ObtenerIdAffinityPorCompaniaAsync(
                    idCompania, cancellationToken);
                var sponsorId = encontrado && idAffinity.HasValue ? (long)idAffinity.Value : SPONSOR_ID_DEFAULT;
                var planesDict = await _servicioCatalogos.ObtenerPlanesCompletosAsync(sponsorId, cancellationToken);
                return new KeyValuePair<Guid, Dictionary<int, PlanCompletoInfo>>(idCompania, planesDict);
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Warning(
                    "Error al obtener planes completos por compañía para productos del cliente",
                    new Dictionary<string, string>
                    {
                        { ClaveLogIdCompania, idCompania.ToString() },
                        { ClaveLogMensaje, ex.Message }
                    });
                return new KeyValuePair<Guid, Dictionary<int, PlanCompletoInfo>>(idCompania, new Dictionary<int, PlanCompletoInfo>());
            }
        }

        var tareas = idsCompaniaDistintos.Select(id => CargarPorCompaniaAsync(id)).ToList();
        var resultados = await Task.WhenAll(tareas);
        swCatalogos.Stop();
        Console.WriteLine($"[ProductosCliente tiempo] CatalogosPlanes (por compañía): {swCatalogos.ElapsedMilliseconds} ms (compañías: {idsCompaniaDistintos.Count})");
        return resultados.ToDictionary(kv => kv.Key, kv => kv.Value);
    }

    /// <summary>
    /// Carga dependientes para una lista de números de certificado en paralelo (una llamada externa por certificado distinto).
    /// </summary>
    private async Task<IReadOnlyDictionary<string, List<DependienteDto>>> CargarDependientesPorCertificadoAsync(
        IReadOnlyList<string> certificados,
        CancellationToken cancellationToken)
    {
        var swDeps = Stopwatch.StartNew();
        if (certificados == null || certificados.Count == 0)
        {
            return new Dictionary<string, List<DependienteDto>>(StringComparer.OrdinalIgnoreCase);
        }

        var tareas = certificados.Select(c => ObtenerDependientesAsync(c, cancellationToken)).ToList();
        var listas = await Task.WhenAll(tareas);
        var mapa = new Dictionary<string, List<DependienteDto>>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < certificados.Count; i++)
        {
            mapa[certificados[i]] = listas[i];
        }

        swDeps.Stop();
        Console.WriteLine($"[ProductosCliente tiempo] Dependientes (API externa): {swDeps.ElapsedMilliseconds} ms (certificados: {certificados.Count})");
        return mapa;
    }

    /// <summary>
    /// Invalida el cache de productos para un cliente específico
    /// Útil cuando se actualiza una venta o se crea una nueva
    /// </summary>
    /// <param name="numeroIdentificacion">Número de identificación del cliente (opcional)</param>
    /// <param name="idCliente">ID del cliente (opcional, alternativa a numeroIdentificacion)</param>
    public void InvalidarCacheProductos(string? numeroIdentificacion = null, Guid? idCliente = null)
    {
        try
        {
            // Invalidar ambas variantes (activos y todos)
            var clavesParaInvalidar = new List<string>();

            if (!string.IsNullOrWhiteSpace(numeroIdentificacion))
            {
                var numNormalizado = numeroIdentificacion.Trim().ToLowerInvariant();
                clavesParaInvalidar.Add($"{PrefijoCacheProductos}num_{numNormalizado}_activos");
                clavesParaInvalidar.Add($"{PrefijoCacheProductos}num_{numNormalizado}_todos");
            }

            if (idCliente.HasValue)
            {
                var idNormalizado = idCliente.Value.ToString().ToLowerInvariant();
                clavesParaInvalidar.Add($"{PrefijoCacheProductos}id_{idNormalizado}_activos");
                clavesParaInvalidar.Add($"{PrefijoCacheProductos}id_{idNormalizado}_todos");
            }

            foreach (var clave in clavesParaInvalidar)
            {
                _cache.Remove(clave);
                _loggerEventGrid.Info(
                    "Cache de productos invalidado",
                    new Dictionary<string, string>
                    {
                        { ClaveLogClaveCache, clave },
                        { ClaveLogNumeroIdentificacion, numeroIdentificacion ?? "null" },
                        { ClaveLogIdCliente, idCliente?.ToString() ?? "null" }
                    });
            }
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Warning(
                "Error al invalidar cache de productos",
                new Dictionary<string, string>
                {
                    { ClaveLogNumeroIdentificacion, numeroIdentificacion ?? "null" },
                    { ClaveLogIdCliente, idCliente?.ToString() ?? "null" },
                    { ClaveLogMensaje, ex.Message }
                });
        }
    }

    /// <summary>
    /// Invalida el cache del nombre de un plan específico
    /// Útil cuando se actualiza información del plan en el catálogo
    /// </summary>
    /// <param name="idPlan">ID del plan</param>
    /// <param name="idCompania">ID de la compañía</param>
    public void InvalidarCacheNombrePlan(int idPlan, Guid idCompania)
    {
        try
        {
            var claveCache = GenerarClaveCacheNombrePlan(idPlan, idCompania);
            _cache.Remove(claveCache);

            _loggerEventGrid.Info(
                "Cache de nombre de plan invalidado",
                new Dictionary<string, string>
                {
                    { ClaveLogClaveCache, claveCache },
                    { "IdPlan", idPlan.ToString() },
                    { ClaveLogIdCompania, idCompania.ToString() }
                });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Warning(
                "Error al invalidar cache de nombre de plan",
                new Dictionary<string, string>
                {
                    { "IdPlan", idPlan.ToString() },
                    { ClaveLogIdCompania, idCompania.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
        }
    }

    /// <summary>
    /// Invalida el cache de productos (útil para mantenimiento o actualizaciones masivas)
    /// </summary>
    public void InvalidarTodoCacheProductos()
    {
        try
        {
            // Nota: IMemoryCache no tiene un método para limpiar por prefijo
            // En producción, considera usar un servicio de cache distribuido (Redis) para esto
            // Por ahora, este método es principalmente para logging/documentación
            _loggerEventGrid.Info(
                "Solicitud de invalidación completa de cache de productos",
                new Dictionary<string, string>
                {
                    { "Nota", "IMemoryCache no soporta limpieza por prefijo. Considera usar Redis para cache distribuido." }
                });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Warning(
                "Error al invalidar todo el cache de productos",
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
        }
    }

    /// <summary>
    /// Crea una copia de la respuesta para evitar problemas de referencias compartidas desde el cache
    /// Esto asegura que cada request reciba su propia instancia y no pueda afectar a otros
    /// </summary>
    private static ConsultarProductosClienteResponse CrearCopiaRespuesta(ConsultarProductosClienteResponse original)
    {
        // Crear nuevas listas para cada producto, sus dependientes y pagos
        var productosCopiados = original.Productos.Select(p => new ProductoClienteDto
        {
            Id = p.Id,
            Nombre = p.Nombre,
            IdPoliza = p.IdPoliza,
            Certificado = p.Certificado,
            IdContratoAffinity = p.IdContratoAffinity,
            Tarifa = p.Tarifa,
            FechaCoberturaDesde = p.FechaCoberturaDesde,
            FechaCoberturaHasta = p.FechaCoberturaHasta,
            FechaVenta = p.FechaVenta,
            Activo = p.Activo,
            Rol = p.Rol,
            EstadoAffinity = p.EstadoAffinity,
            Dependientes = p.Dependientes.Select(d => new DependienteDto
            {
                Dependent_id = d.Dependent_id,
                Identification = d.Identification,
                Identification_type = d.Identification_type,
                Names = d.Names,
                Surnames = d.Surnames,
                Birthdate = d.Birthdate,
                Relationship = d.Relationship,
                Gender = d.Gender,
                Age = d.Age
            }).ToList(),
            Pagos = p.Pagos != null ? new PagosInstalmentosDto
            {
                Total = p.Pagos.Total,
                TotalPaid = p.Pagos.TotalPaid,
                TotalCreditNote = p.Pagos.TotalCreditNote,
                Installments = p.Pagos.Installments.Select(i => new InstalmentoDto
                {
                    PaymentInstallmentId = i.PaymentInstallmentId,
                    ContractId = i.ContractId,
                    PaymentInstallmentNumber = i.PaymentInstallmentNumber,
                    DateToPay = i.DateToPay,
                    CreatedDate = i.CreatedDate,
                    DatePaid = i.DatePaid,
                    InstallmentAmount = i.InstallmentAmount,
                    InstallmentStatusName = i.InstallmentStatusName
                }).ToList()
            } : null
        }).ToList();

        return new ConsultarProductosClienteResponse
        {
            Productos = productosCopiados,
            TotalRegistros = original.TotalRegistros
        };
    }

    /// <summary>
    /// Genera una clave única de cache para los productos del cliente
    /// </summary>
    private static string GenerarClaveCacheProductos(ConsultarProductosClienteRequest request)
    {
        var identificador = request.NumeroIdentificacion != null
            ? $"num_{request.NumeroIdentificacion.Trim().ToLowerInvariant()}"
            : $"id_{request.IdCliente?.ToString().ToLowerInvariant()}";

        var soloActivos = request.SoloActivos ? "_activos" : "_todos";

        return $"{PrefijoCacheProductos}{identificador}{soloActivos}";
    }

    /// <summary>
    /// Genera una clave única de cache para el nombre de un plan
    /// </summary>
    private static string GenerarClaveCacheNombrePlan(int idPlan, Guid idCompania)
    {
        return $"{PrefijoCacheNombrePlan}{idPlan}_{idCompania.ToString().ToLowerInvariant()}";
    }

    /// <summary>
    /// Convierte un Guid a long (aproximación para compatibilidad con el servicio de catálogos)
    /// </summary>
    private static long ConvertirGuidALong(Guid guid)
    {
        // Tomar los primeros 8 bytes del GUID y convertirlos a long
        var bytes = guid.ToByteArray();
        return BitConverter.ToInt64(bytes, 0);
    }

    /// <summary>
    /// Determina el rol del cliente en la venta
    /// </summary>
    private static string DeterminarRol(ProductoClienteDominio producto)
    {
        // Si el cliente consultado es el titular, retornar "Titular"
        if (producto.IdClienteConsulta.HasValue && producto.IdClienteConsulta.Value == producto.IdClienteTipoTitular)
        {
            return "Titular";
        }

        // Si el cliente consultado es el contratante, retornar "Contratante"
        if (producto.IdClienteConsulta.HasValue && producto.IdClienteConsulta.Value == producto.IdClienteTipoContratante)
        {
            return "Contratante";
        }

        // Por defecto, si no se puede determinar, usar "Titular"
        return "Titular";
    }

    /// <summary>
    /// Genera un ID de póliza a partir del ID de venta
    /// </summary>
    private static string GenerarIdPoliza(Guid idVenta)
    {
        // Formatear como POL-YYYY-XXX usando los primeros caracteres del GUID
        var año = DateTime.UtcNow.Year;
        var guidString = idVenta.ToString("N").Substring(0, 6).ToUpperInvariant();
        return $"POL-{año}-{guidString}";
    }

    /// <summary>
    /// Formatea el monto como tarifa con 2 decimales (ej: 12.50, 12.00). Sin símbolo de moneda.
    /// </summary>
    private static string FormatearTarifa(decimal monto)
    {
        return monto.ToString("0.00", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Formatea una fecha como string "dd-MM-yyyy"
    /// </summary>
    private static string FormatearFecha(DateTime? fecha)
    {
        if (!fecha.HasValue)
        {
            return string.Empty;
        }

        return fecha.Value.ToString(FormatoFechaDdMmYyyy, CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Calcula la fecha de cobertura hasta basándose en la periodicidad de pago
    /// </summary>
    private static string CalcularFechaCoberturaHasta(DateTime? fechaCreacion, string idCatPeriodicidadPago)
    {
        // Si no hay fecha de creación, retornar string vacío
        if (!fechaCreacion.HasValue)
        {
            return string.Empty;
        }

        DateTime fechaHasta;
        var fechaBase = fechaCreacion.Value;

        if (string.IsNullOrWhiteSpace(idCatPeriodicidadPago))
        {
            // Por defecto, 1 año desde la fecha de creación
            fechaHasta = fechaBase.AddYears(1);
        }
        else
        {
            var periodicidadUpper = idCatPeriodicidadPago.ToUpperInvariant();

            fechaHasta = periodicidadUpper switch
            {
                var p when p.Contains("MENSUAL") => fechaBase.AddMonths(1),
                var p when p.Contains("TRIMESTRAL") => fechaBase.AddMonths(3),
                var p when p.Contains("SEMESTRAL") => fechaBase.AddMonths(6),
                var p when p.Contains("ANUAL") => fechaBase.AddYears(1),
                _ => fechaBase.AddYears(1) // Por defecto, 1 año
            };
        }

        return fechaHasta.ToString(FormatoFechaDdMmYyyy, CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Obtiene los dependientes desde la API externa y los mapea al DTO
    /// </summary>
    /// <summary>
    /// Obtiene dependientes desde la API externa por número de certificado.
    /// </summary>
    private async Task<List<DependienteDto>> ObtenerDependientesAsync(
        string numeroCertificado,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(numeroCertificado))
        {
            _loggerEventGrid.Warning(
                "No se puede obtener dependientes: número de certificado vacío",
                new Dictionary<string, string>
                {
                    { ClaveLogNumeroCertificado, "null o vacío" }
                });
            return new List<DependienteDto>();
        }

        try
        {
            var dependientesExternos = await _servicioDependientes.ObtenerDependientesAsync(
                numeroCertificado,
                cancellationToken);

            return dependientesExternos.Select(d => new DependienteDto
            {
                Dependent_id = d.Dependent_id,
                Identification = d.Identification ?? string.Empty,
                Identification_type = d.Identification_type ?? string.Empty,
                Names = d.Names ?? string.Empty,
                Surnames = d.Surnames ?? string.Empty,
                Birthdate = ParsearFechaNacimiento(d.Birthdate),
                Relationship = d.Relationship ?? string.Empty,
                Gender = d.Gender ?? string.Empty,
                Age = d.Age
            }).ToList();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener dependientes desde API externa",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogNumeroCertificado, numeroCertificado ?? "null" },
                    { ClaveLogMensaje, ex.Message }
                });
            return new List<DependienteDto>();
        }
    }

    /// <summary>
    /// Parsea la fecha de nacimiento desde string a DateTime?
    /// Acepta formato ISO 8601 o "dd-MM-yyyy"
    /// </summary>
    private static DateTime? ParsearFechaNacimiento(string? fechaString)
    {
        if (string.IsNullOrWhiteSpace(fechaString))
        {
            return null;
        }

        // Intentar parsear como ISO 8601 primero
        if (DateTime.TryParse(fechaString, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var isoDate))
        {
            return isoDate;
        }

        // Intentar parsear como "dd-MM-yyyy"
        if (DateTime.TryParseExact(fechaString, FormatoFechaDdMmYyyy, CultureInfo.InvariantCulture, DateTimeStyles.None, out var formattedDate))
        {
            return formattedDate;
        }

        // Intentar parsear como "dd/MM/yyyy" (formato alternativo)
        if (DateTime.TryParseExact(fechaString, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var formattedDate2))
        {
            return formattedDate2;
        }

        return null;
    }

}
