using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using Microsoft.Extensions.Caching.Memory;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Dependencias;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Entidades;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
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
    private readonly IServicioCompania _servicioCompania;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IMemoryCache _cache;

    // Tiempos de expiración del cache
    private static readonly TimeSpan TiempoExpiracionProductos = TimeSpan.FromMinutes(5);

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
        IServicioCompania servicioCompania,
        ILoggerPort loggerEventGrid,
        IMemoryCache cache)
    {
        _repositorios = repositorios ?? throw new ArgumentNullException(nameof(repositorios));
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _servicioUsuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
        _servicioDependientes = servicioDependientes ?? throw new ArgumentNullException(nameof(servicioDependientes));
        _servicioCompania = servicioCompania ?? throw new ArgumentNullException(nameof(servicioCompania));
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

                return await CalcularProductosYGuardarEnCacheAsync(claveCache, request, cancellationToken);
            }
            finally
            {
                // Liberar el semáforo
                semaforo.Release();
            }
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar productos del cliente", ex);
            throw new ErrorOperacionException("Error al consultar productos del cliente", ex);
        }
    }

    /// <summary>
    /// Calcula los productos del cliente desde repositorios, mapea a DTOs y guarda el resultado en cache.
    /// </summary>
    private async Task<ConsultarProductosClienteResponse> CalcularProductosYGuardarEnCacheAsync(
        string claveCache,
        ConsultarProductosClienteRequest request,
        CancellationToken cancellationToken)
    {
        var sw = Stopwatch.StartNew();

        // Obtener productos desde los repositorios (ventas del cliente, luego se filtran solo COMPLETADO en memoria)
        var productosDominio = await ObtenerProductosAsync(
            request.NumeroIdentificacion,
            request.IdCliente,
            request.SoloActivos,
            cancellationToken);

        _loggerEventGrid.Info(
            "ProductosCliente [tiempo] ObtenerProductosAsync",
            new Dictionary<string, string> { { "ms", sw.ElapsedMilliseconds.ToString() } });

        var listaProductos = productosDominio.ToList();

        if (request.IdSponsor is { } idSponsorFiltro && idSponsorFiltro != Guid.Empty)
        {
            listaProductos = listaProductos.Where(p => p.IdCompania == idSponsorFiltro).ToList();
        }

        // Catálogos de planes y dependientes (solo por IdContratoAffinity; si no hay contrato no se hace petición).
        // Dependientes se obtienen por el mismo canal que fichacliente-callcenter: Ventas API (Bearer) → IConexionExternaGrpcClient → Conexión Externa → Affinity GET api/dependents/{contract_id}.
        var tCatalogos = sw.ElapsedMilliseconds;
        var tareaCatalogos = ObtenerCatalogosPlanesPorCompaniaAsync(listaProductos, cancellationToken);
        var idsContratoDistintos = listaProductos
            .Where(p => p.IdContratoAffinity.HasValue && p.IdContratoAffinity.Value > 0)
            .Select(p => p.IdContratoAffinity!.Value)
            .Distinct()
            .ToList();

        var tareaDependientesContrato = CargarDependientesPorContratoAsync(idsContratoDistintos, cancellationToken);

        await Task.WhenAll(tareaCatalogos, tareaDependientesContrato);

        _loggerEventGrid.Info(
            "ProductosCliente [tiempo] CatalogosYDependientes",
            new Dictionary<string, string> { { "ms", (sw.ElapsedMilliseconds - tCatalogos).ToString() } });

        var catalogosPorCompania = await tareaCatalogos;
        var dependientesPorContrato = await tareaDependientesContrato;

        // Obtener nombres de sponsors (compañías) para agrupar productos en la UI
        var idsCompaniaDistintos = listaProductos.Select(p => p.IdCompania).Distinct().ToList();
        var tareasNombresSponsor = idsCompaniaDistintos.Select(async idCompania =>
        {
            var resultado = await _servicioCompania.ObtenerNombreCompaniaAsync(idCompania, cancellationToken);
            var nombre = resultado.EsExitoso && !string.IsNullOrWhiteSpace(resultado.Valor)
                ? resultado.Valor!.Trim()
                : $"Sponsor {idCompania.ToString().Substring(0, 8)}";
            return (idCompania, nombre);
        });
        var nombresPorCompania = (await Task.WhenAll(tareasNombresSponsor))
            .ToDictionary(x => x.idCompania, x => x.nombre);

        // Resolver estado desde catálogo ESTADOS_CONTRATO. EstadoAffinity en BD puede ser GUID (IdCatalogoDetalles) o CodigoAffinity (número).
        var detallesPorId = await ObtenerDetallesEstadosContratoPorIdAsync(cancellationToken);
        var codigosAffinityUnicos = listaProductos
            .Select(p => p.EstadoAffinity)
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Distinct()
            .ToList();
        var noSonGuid = codigosAffinityUnicos.Where(c => !Guid.TryParse(c, out _)).ToList();
        var tareasDetalle = noSonGuid.Select(cod =>
            _servicioCatalogos.ObtenerDetalleEstadoContratoPorCodigoAffinityAsync(cod!, cancellationToken));
        var detallesPorCodigo = await Task.WhenAll(tareasDetalle);
        var detallePorCodigoAffinity = noSonGuid
            .Zip(detallesPorCodigo, (cod, det) => (cod: cod!, det))
            .Where(x => x.cod != null && x.det != null)
            .ToDictionary(x => x.cod, x => x.det!, StringComparer.OrdinalIgnoreCase);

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

            var dependientes = ObtenerDependientesParaProducto(producto, dependientesPorContrato);

            var nombreSponsor = nombresPorCompania.GetValueOrDefault(producto.IdCompania)
                ?? $"Sponsor {producto.IdCompania.ToString().Substring(0, 8)}";

            var (estadoTexto, estadoCatalogo) = ObtenerEstadoYCatalogoDesdeAffinity(
                producto.IdCatEstado,
                producto.EstadoAffinity,
                producto.Activo,
                detallesPorId,
                detallePorCodigoAffinity);

            // Respuesta reducida: solo datos de la ficha (id venta, nombre, rol, poliza, certificado, fechas, tarifa, dependientes). Pagos se consultan por separado vía ficha-cliente/pagos.
            // IdPoliza en UI = NumeroPoliza en BD; si no hay valor se envía "" para que el front muestre "No registrado". IdContratoAffinity sigue aparte para pagos/dependientes.
            var productoDto = new ProductoClienteDto
            {
                Id = producto.IdVenta.ToString(),
                Nombre = nombrePlan,
                IdPoliza = string.IsNullOrWhiteSpace(producto.NumeroPoliza) ? string.Empty : producto.NumeroPoliza.Trim(),
                Certificado = producto.NumeroCertificado ?? string.Empty,
                IdContratoAffinity = producto.IdContratoAffinity.HasValue ? producto.IdContratoAffinity.Value.ToString() : string.Empty,
                Tarifa = FormatearTarifa(producto.Monto),
                FechaCoberturaDesde = fechaCoberturaDesde,
                FechaCoberturaHasta = fechaCoberturaHasta,
                FechaVenta = FormatearFecha(producto.FechaVenta ?? producto.FechaCreacion),
                FechaCancelacion = FormatearFecha(producto.FechaCancelacion),
                Activo = producto.Activo,
                Estado = estadoTexto,
                EstadoCatalogo = estadoCatalogo ?? string.Empty,
                Rol = rol,
                Dependientes = dependientes,
                Pagos = null,
                EstadoAffinity = producto.EstadoAffinity ?? string.Empty,
                IdSponsor = producto.IdCompania.ToString(),
                NombreSponsor = nombreSponsor
            };

            productosDto.Add(productoDto);
        }

        _loggerEventGrid.Info(
            "ProductosCliente [tiempo] MapeoDTOs",
            new Dictionary<string, string> { { "ms", (sw.ElapsedMilliseconds - tMapeo).ToString() } });

        var respuesta = new ConsultarProductosClienteResponse
        {
            Productos = productosDto,
            TotalRegistros = productosDto.Count
        };

        _loggerEventGrid.Info(
            "ProductosCliente [tiempo] Total",
            new Dictionary<string, string> { { "ms", sw.ElapsedMilliseconds.ToString() } });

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

    /// <summary>
    /// Obtiene los productos del cliente desde los repositorios.
    /// Por número de identificación: resuelve todos los IdClientes asociados a esa cédula (vía Intervinientes) y devuelve productos de todos.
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

            var idsClientes = await ResolverIdsClientesConsultaAsync(
                numeroIdentificacion, idCliente, cancellationToken);

            _loggerEventGrid.Info(
                "ProductosCliente [tiempo] ResolverIdsClientes",
                new Dictionary<string, string> { { "ms", sw.ElapsedMilliseconds.ToString() } });

            if (idsClientes == null || idsClientes.Count == 0)
            {
                return Enumerable.Empty<ProductoClienteDominio>();
            }

            var idsClientesSet = idsClientes.ToHashSet();

            // Una sola consulta a BD: ventas de todos los clientes (IdsClientes) + documento principal (Include).
            // Luego se filtran en memoria solo las COMPLETADO (case-insensitive) por si en BD la grafía varía.
            var tVentas = sw.ElapsedMilliseconds;
            var filtros = new ConsultarVentasFiltros(
                IdCliente: null,
                IdsClientes: idsClientes,
                SoloVentasActivas: soloActivos);
            var todasVentasConDoc = await _repositorios.VentaRepositorio.ConsultarVentasConDocumentoPrincipalAsync(
                filtros, cancellationToken);

            var ventasConDoc = todasVentasConDoc
                .Where(v => v.Venta != null && VentaConsultaHelper.EsEstadoCompletado(v.Venta.IdCatEstado))
                .ToList();

            _loggerEventGrid.Info(
                "ProductosCliente [tiempo] ConsultarVentasConDocumentoPrincipal",
                new Dictionary<string, string>
                {
                    { "ms", (sw.ElapsedMilliseconds - tVentas).ToString() },
                    { "cantidad", ventasConDoc.Count.ToString() }
                });

            var productos = ConstruirProductosDesdeVentasConDocumento(ventasConDoc, idsClientesSet);

            return productos.OrderByDescending(p => p.FechaCreacion);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener productos del cliente", ex);
            throw new ErrorOperacionException("Error al obtener productos del cliente", ex);
        }
    }

    /// <summary>
    /// Resuelve todos los IdClientes a consultar: por número de identificación obtiene todos los intervinientes con esa cédula
    /// y los clientes activos asociados; por IdCliente devuelve una lista con ese único id.
    /// </summary>
    private async Task<List<Guid>?> ResolverIdsClientesConsultaAsync(
        string? numeroIdentificacion,
        Guid? idCliente,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(numeroIdentificacion))
        {
            var cedula = numeroIdentificacion.Trim();
            var filtrosIntervinientes = new ConsultarIntervinientesFiltros(NumeroIdentificacion: cedula);
            var intervinientes = await _repositorios.IntervinienteRepositorio.ConsultarTodosAsync(
                filtrosIntervinientes,
                cancellationToken);

            var idsClientes = new List<Guid>();
            foreach (var interviniente in (intervinientes ?? new List<Interviniente>()).Where(i => i != null && i.Activo))
            {
                var filtrosCliente = new ConsultarClientesFiltros(IdInterviniente: interviniente!.IdIntervinientes);
                var clientes = await _repositorios.ClienteRepositorio.ConsultarTodosAsync(
                    filtrosCliente, cancellationToken);
                idsClientes.AddRange(VentaConsultaHelper.ObtenerIdsClientesActivos(clientes));
            }

            return idsClientes.Distinct().ToList();
        }

        if (idCliente.HasValue && idCliente.Value != Guid.Empty)
        {
            return new List<Guid> { idCliente.Value };
        }

        return null;
    }

    /// <summary>
    /// Construye la lista de productos de dominio desde ventas ya cargadas con su documento principal (una sola consulta BD).
    /// Para cada venta, IdClienteConsulta se asigna al cliente de la venta (titular o contratante) que esté en idsClientesSet.
    /// IdContratoAffinity se usa para consultar dependientes por producto (api dependents por contrato).
    /// </summary>
    private List<ProductoClienteDominio> ConstruirProductosDesdeVentasConDocumento(
        IEnumerable<VentaConDocumentoPrincipal> ventasConDoc,
        HashSet<Guid> idsClientesSet)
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

            var idClienteConsulta = idsClientesSet.Contains(venta.IdClienteTipoTitular)
                ? venta.IdClienteTipoTitular
                : venta.IdClienteTipoContratante;

            // Priorizar IdContratoAffinity de la venta (origen del contrato); si no tiene, usar el del documento.
            var idContratoAffinity = (venta.IdContratoAffinity.HasValue && venta.IdContratoAffinity.Value >= 0 && venta.IdContratoAffinity.Value <= int.MaxValue
                    ? (int)venta.IdContratoAffinity.Value
                    : (int?)null)
                ?? documento?.IdContratoAffinity;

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
                IdContratoAffinity = idContratoAffinity,
                NumeroPoliza = venta.NumeroPoliza,
                CoberturaHasta = venta.CoberturaHasta,
                FechaCancelacion = venta.FechaCancelacion,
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
        return resultados.ToDictionary(kv => kv.Key, kv => kv.Value);
    }

    /// <summary>
    /// Carga dependientes para una lista de números de certificado en paralelo (una llamada externa por certificado distinto).
    /// </summary>
    private async Task<IReadOnlyDictionary<string, List<DependienteDto>>> CargarDependientesPorCertificadoAsync(
        List<string> certificados,
        CancellationToken cancellationToken)
    {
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

        return mapa;
    }

    /// <summary>
    /// Carga dependientes para una lista de IdContratoAffinity en paralelo (una llamada externa por contrato distinto).
    /// </summary>
    private async Task<IReadOnlyDictionary<int, List<DependienteDto>>> CargarDependientesPorContratoAsync(
        List<int> idsContrato,
        CancellationToken cancellationToken)
    {
        if (idsContrato == null || idsContrato.Count == 0)
        {
            return new Dictionary<int, List<DependienteDto>>();
        }

        var tareas = idsContrato.Select(id => ObtenerDependientesPorContratoAsync(id, cancellationToken)).ToList();
        var listas = await Task.WhenAll(tareas);
        var mapa = new Dictionary<int, List<DependienteDto>>();
        for (var i = 0; i < idsContrato.Count; i++)
        {
            mapa[idsContrato[i]] = listas[i];
        }

        return mapa;
    }

    /// <summary>
    /// Obtiene la lista de dependientes para un producto solo por IdContratoAffinity.
    /// Si no hay IdContratoAffinity no se hace petición y se devuelve lista vacía.
    /// </summary>
    private static List<DependienteDto> ObtenerDependientesParaProducto(
        ProductoClienteDominio producto,
        IReadOnlyDictionary<int, List<DependienteDto>> dependientesPorContrato)
    {
        if (!producto.IdContratoAffinity.HasValue || producto.IdContratoAffinity.Value <= 0)
        {
            return new List<DependienteDto>();
        }

        var lista = dependientesPorContrato.GetValueOrDefault(
            producto.IdContratoAffinity.Value,
            new List<DependienteDto>());
        return lista;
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
            FechaCancelacion = p.FechaCancelacion,
            Activo = p.Activo,
            Estado = p.Estado,
            EstadoCatalogo = p.EstadoCatalogo,
            Rol = p.Rol,
            EstadoAffinity = p.EstadoAffinity,
            IdSponsor = p.IdSponsor,
            NombreSponsor = p.NombreSponsor,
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

        var idSponsor = request.IdSponsor.HasValue && request.IdSponsor.Value != Guid.Empty
            ? $"_{request.IdSponsor.Value.ToString().ToLowerInvariant()}"
            : string.Empty;

        return $"{PrefijoCacheProductos}{identificador}{soloActivos}{idSponsor}";
    }

    /// <summary>
    /// Genera una clave única de cache para el nombre de un plan
    /// </summary>
    private static string GenerarClaveCacheNombrePlan(int idPlan, Guid idCompania)
    {
        return $"{PrefijoCacheNombrePlan}{idPlan}_{idCompania.ToString().ToLowerInvariant()}";
    }

    /// <summary>
    /// Obtiene los detalles del catálogo ESTADOS_CONTRATO indexados por IdCatalogoDetalles (GUID)
    /// para resolver estado cuando EstadoAffinity en BD es un GUID.
    /// </summary>
    private async Task<IReadOnlyDictionary<Guid, DetalleEstadoContratoConPadre>> ObtenerDetallesEstadosContratoPorIdAsync(
        CancellationToken cancellationToken)
    {
        const string codigoCatalogo = "ESTADOS_CONTRATO";
        var detalles = await _servicioCatalogos.ObtenerDetallesEstadosContratoConPadreAsync(codigoCatalogo, cancellationToken);
        if (detalles == null || detalles.Count == 0)
        {
            return new Dictionary<Guid, DetalleEstadoContratoConPadre>();
        }

        return detalles
            .Where(d => d.IdCatalogoDetalles != Guid.Empty)
            .ToDictionary(d => d.IdCatalogoDetalles, d => d);
    }

    /// <summary>
    /// Obtiene el estado y el valor del catálogo para mostrar en UI a partir del catálogo ESTADOS_CONTRATO.
    /// EstadoAffinity puede ser GUID (IdCatalogoDetalles) o CodigoAffinity (número). Si el detalle incluye "ACTIVO"
    /// el estado es Activo; en caso contrario Inactivo y se devuelve el valor del catálogo para mostrarlo en rojo.
    /// </summary>
    private static (string Estado, string? EstadoCatalogo) ObtenerEstadoYCatalogoDesdeAffinity(
        string idCatEstado,
        string? estadoAffinity,
        bool activo,
        IReadOnlyDictionary<Guid, DetalleEstadoContratoConPadre> detallesPorId,
        Dictionary<string, DetalleEstadoContratoPorCodigoAffinity> detallePorCodigoAffinity)
    {
        string? valorCatalogo = null;

        if (!string.IsNullOrWhiteSpace(estadoAffinity))
        {
            if (Guid.TryParse(estadoAffinity, out var idCatalogo) &&
                detallesPorId.TryGetValue(idCatalogo, out var detallePorId))
            {
                valorCatalogo = (detallePorId.Valor ?? detallePorId.Codigo ?? string.Empty).Trim();
            }
            else if (detallePorCodigoAffinity.TryGetValue(estadoAffinity, out var detallePorCodigo))
            {
                valorCatalogo = (detallePorCodigo.Valor ?? detallePorCodigo.Codigo ?? string.Empty).Trim();
            }
        }

        if (!string.IsNullOrEmpty(valorCatalogo))
        {
            var contieneActivo = valorCatalogo.ToUpperInvariant().Contains("ACTIVO", StringComparison.Ordinal);
            if (contieneActivo)
            {
                return ("Activo", null);
            }

            return ("Inactivo", valorCatalogo);
        }

        var estadoTexto = ObtenerEstadoTexto(idCatEstado, estadoAffinity, activo);
        var estadoCatalogoFallback = estadoTexto is "Cancelado" or "Anulado" ? estadoTexto : null;
        return (estadoTexto, estadoCatalogoFallback);
    }

    /// <summary>
    /// Obtiene el texto del estado del producto para mostrar en UI: Activo, Cancelado, Anulado o Inactivo.
    /// Usa IdCatEstado y EstadoAffinity de la venta para detectar cancelación/anulación.
    /// </summary>
    private static string ObtenerEstadoTexto(string idCatEstado, string? estadoAffinity, bool activo)
    {
        var estadoUpper = (idCatEstado ?? string.Empty).Trim().ToUpperInvariant();
        var affinityUpper = (estadoAffinity ?? string.Empty).Trim().ToUpperInvariant();

        if (estadoUpper.Contains("CANCELAD", StringComparison.Ordinal) || affinityUpper.Contains("CANCELACION", StringComparison.Ordinal) || affinityUpper.Contains("CANCELAD", StringComparison.Ordinal))
        {
            return "Cancelado";
        }

        if (estadoUpper.Contains("ANULAD", StringComparison.Ordinal) || affinityUpper.Contains("ANULAD", StringComparison.Ordinal))
        {
            return "Anulado";
        }

        return activo ? "Activo" : "Inactivo";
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
    /// Obtiene dependientes desde la API externa por ID de contrato Affinity.
    /// </summary>
    private async Task<List<DependienteDto>> ObtenerDependientesPorContratoAsync(
        int idContratoAffinity,
        CancellationToken cancellationToken)
    {
        if (idContratoAffinity <= 0)
        {
            _loggerEventGrid.Warning(
                "No se puede obtener dependientes por contrato: IdContratoAffinity inválido",
                new Dictionary<string, string>
                {
                    { "IdContratoAffinity", idContratoAffinity.ToString() }
                });
            return new List<DependienteDto>();
        }

        try
        {
            var dependientesExternos = await _servicioDependientes.ObtenerDependientesPorContratoAsync(
                idContratoAffinity,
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
                "Error al obtener dependientes por contrato desde API externa",
                ex,
                new Dictionary<string, string>
                {
                    { "IdContratoAffinity", idContratoAffinity.ToString() },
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
