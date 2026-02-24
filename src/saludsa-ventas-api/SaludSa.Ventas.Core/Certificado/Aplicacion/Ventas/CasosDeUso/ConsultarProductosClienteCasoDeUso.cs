using System.Collections.Concurrent;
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
    private readonly IServicioPagosInstalmentos _servicioPagosInstalmentos;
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
    private const string ClaveLogNumeroCertificado = "NumeroCertificado";
    private const string ClaveLogIdVenta = "IdVenta";

    // Formato de fecha
    private const string FormatoFechaDdMmYyyy = "dd-MM-yyyy";

    // Semáforos para evitar cache stampede (múltiples consultas simultáneas cuando expira el cache)
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new();

    public ConsultarProductosClienteCasoDeUso(
        RepositoriosProductosCliente repositorios,
        IServicioCatalogos servicioCatalogos,
        IServicioUsuarios servicioUsuarios,
        IServicioDependientes servicioDependientes,
        IServicioPagosInstalmentos servicioPagosInstalmentos,
        IConsultarInfoClienteCasoDeUso consultarInfoClienteCasoDeUso,
        ILoggerPort loggerEventGrid,
        IMemoryCache cache)
    {
        _repositorios = repositorios ?? throw new ArgumentNullException(nameof(repositorios));
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _servicioUsuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
        _servicioDependientes = servicioDependientes ?? throw new ArgumentNullException(nameof(servicioDependientes));
        _servicioPagosInstalmentos = servicioPagosInstalmentos ?? throw new ArgumentNullException(nameof(servicioPagosInstalmentos));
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

                // Obtener productos desde los repositorios
                var productosDominio = await ObtenerProductosAsync(
                    request.NumeroIdentificacion,
                    request.IdCliente,
                    request.SoloActivos,
                    cancellationToken);

                // Obtener información del cliente para provincia y ciudad
                var infoClienteRequest = new ConsultarInfoClienteRequest
                {
                    NumeroIdentificacion = request.NumeroIdentificacion,
                    IdCliente = request.IdCliente,
                    IncluirOpcionesSelects = false
                };
                
                var infoClienteResponse = await _consultarInfoClienteCasoDeUso.EjecutarAsync(
                    infoClienteRequest,
                    cancellationToken);

                // Obtener nombres de provincia y ciudad desde catálogos
                var nombreProvincia = await ObtenerNombreProvinciaAsync(
                    infoClienteResponse.DatosGenerales.IdProvincia,
                    cancellationToken);
                
                var nombreCiudad = await ObtenerNombreCiudadAsync(
                    infoClienteResponse.DatosGenerales.IdCiudad,
                    cancellationToken);

                // Obtener nombres de planes por compañía (mismo criterio que listado de ventas: ObtenerPlanesCompletosAsync + MappingHelper)
                var catalogosPorCompania = await ObtenerCatalogosPlanesPorCompaniaAsync(
                    productosDominio,
                    cancellationToken);

                // Transformar a DTOs de aplicación
                var productosDto = new List<ProductoClienteDto>();

                foreach (var producto in productosDominio)
                {
                    var planesDict = catalogosPorCompania.GetValueOrDefault(producto.IdCompania)
                        ?? new Dictionary<int, PlanCompletoInfo>();
                    var nombrePlan = MappingHelper.ObtenerNombrePlan(producto.IdPlan, planesDict)
                        ?? $"Plan {producto.IdPlan}";

                    // Determinar rol del cliente
                    var rol = DeterminarRol(producto);

                    // Calcular fecha de cobertura hasta
                    var fechaCoberturaHasta = CalcularFechaCoberturaHasta(
                        producto.FechaCreacion,
                        producto.IdCatPeriodicidadPago);

                    // Obtener dependientes desde la API externa si hay número de certificado
                    var dependientes = new List<DependienteDto>();
                    if (!string.IsNullOrWhiteSpace(producto.NumeroCertificado))
                    {
                        _loggerEventGrid.Info(
                            "Obteniendo dependientes para certificado",
                            new Dictionary<string, string>
                            {
                                { ClaveLogNumeroCertificado, producto.NumeroCertificado },
                                { ClaveLogIdVenta, producto.IdVenta.ToString() }
                            });
                        dependientes = await ObtenerDependientesAsync(
                            producto.NumeroCertificado,
                            cancellationToken);
                        
                        _loggerEventGrid.Info(
                            "Dependientes obtenidos",
                            new Dictionary<string, string>
                            {
                                { ClaveLogNumeroCertificado, producto.NumeroCertificado },
                                { "TotalDependientes", dependientes.Count.ToString() }
                            });
                    }
                    else
                    {
                        _loggerEventGrid.Warning(
                            "No se puede obtener dependientes: número de certificado vacío",
                            new Dictionary<string, string>
                            {
                                { ClaveLogIdVenta, producto.IdVenta.ToString() },
                                { ClaveLogNumeroCertificado, producto.NumeroCertificado ?? "null" }
                            });
                    }

                    // Obtener pagos e instalmentos desde la API externa si hay ID de contrato
                    PagosInstalmentosDto? pagos = null;
                    if (producto.IdContratoAffinity.HasValue)
                    {
                        pagos = await ObtenerPagosInstalmentosAsync(
                            producto.IdContratoAffinity.Value.ToString(),
                            cancellationToken);
                    }

                    var productoDto = new ProductoClienteDto
                    {
                        Id = producto.IdVenta.ToString(),
                        Nombre = nombrePlan,
                        IdPoliza = GenerarIdPoliza(producto.IdVenta),
                        Certificado = producto.NumeroCertificado ?? string.Empty,
                        Tarifa = FormatearTarifa(producto.Monto),
                        FechaCoberturaHasta = fechaCoberturaHasta,
                        FechaVenta = FormatearFecha(producto.FechaVenta),
                        FechaCreacion = FormatearFecha(producto.FechaCreacion),
                        Activo = producto.Activo,
                        Rol = rol,
                        Provincia = nombreProvincia ?? string.Empty,
                        Ciudad = nombreCiudad ?? string.Empty,
                        Dependientes = dependientes,
                        Pagos = pagos
                    };

                    productosDto.Add(productoDto);
                }

                var respuesta = new ConsultarProductosClienteResponse
                {
                    Productos = productosDto,
                    TotalRegistros = productosDto.Count
                };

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
            var idClienteConsulta = await ResolverIdClienteConsultaAsync(
                numeroIdentificacion, idCliente, cancellationToken);

            if (!idClienteConsulta.HasValue)
            {
                return Enumerable.Empty<ProductoClienteDominio>();
            }

            var filtros = new ConsultarVentasFiltros(IdCliente: idClienteConsulta.Value);
            var ventas = await _repositorios.VentaRepositorio.ConsultarTodosAsync(filtros, cancellationToken);

            if (soloActivos)
            {
                ventas = ventas.Where(v => v.Activo).ToList();
            }

            var productos = await ConstruirProductosDesdeVentasAsync(
                ventas, idClienteConsulta.Value, cancellationToken);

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
    /// Construye la lista de productos de dominio a partir de las ventas y sus documentos.
    /// </summary>
    private async Task<List<ProductoClienteDominio>> ConstruirProductosDesdeVentasAsync(
        IEnumerable<Certificado.Entidades.Venta> ventas,
        Guid idClienteConsulta,
        CancellationToken cancellationToken)
    {
        var productos = new List<ProductoClienteDominio>();

        foreach (var venta in ventas)
        {
            var documentos = await _repositorios.DocumentoRepositorio.ObtenerPorIdVentasAsync(
                venta.IdVentas, cancellationToken);

            var documento = documentos
                .Where(d => d.Activo)
                .OrderByDescending(d => d.FechaCreacion)
                .FirstOrDefault();

            RegistrarWarningDocumentoSiAplica(venta, documento, documentos.Count);

            var producto = new ProductoClienteDominio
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
                IdContratoAffinity = documento?.IdContratoAffinity
            };

            productos.Add(producto);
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
    /// Obtiene los catálogos de planes por compañía (mismo criterio que listado de ventas).
    /// Usa IdAffinity (sponsorId) del servicio de usuarios por IdCompania, no la conversión Guid->long.
    /// </summary>
    /// <param name="productos">Productos del cliente para extraer IdCompania distintos</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Diccionario IdCompania -> diccionario IdPlan -> PlanCompletoInfo</returns>
    private async Task<Dictionary<Guid, Dictionary<int, PlanCompletoInfo>>> ObtenerCatalogosPlanesPorCompaniaAsync(
        IEnumerable<ProductoClienteDominio> productos,
        CancellationToken cancellationToken)
    {
        var idsCompaniaDistintos = productos.Select(p => p.IdCompania).Distinct().ToList();
        var catalogosPorCompania = new Dictionary<Guid, Dictionary<int, PlanCompletoInfo>>();

        foreach (var idCompania in idsCompaniaDistintos)
        {
            try
            {
                var (idAffinity, encontrado) = await _servicioUsuarios.ObtenerIdAffinityPorCompaniaAsync(
                    idCompania, cancellationToken);
                var sponsorId = encontrado && idAffinity.HasValue ? (long)idAffinity.Value : SPONSOR_ID_DEFAULT;

                var planesDict = await _servicioCatalogos.ObtenerPlanesCompletosAsync(sponsorId, cancellationToken);
                catalogosPorCompania[idCompania] = planesDict;
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Warning(
                    "Error al obtener planes completos por compañía para productos del cliente",
                    new Dictionary<string, string>
                    {
                        { "IdCompania", idCompania.ToString() },
                        { ClaveLogMensaje, ex.Message }
                    });
                catalogosPorCompania[idCompania] = new Dictionary<int, PlanCompletoInfo>();
            }
        }

        return catalogosPorCompania;
    }

    /// <summary>
    /// Obtiene el nombre del plan desde el catálogo (con cache)
    /// </summary>
    private async Task<string> ObtenerNombrePlanAsync(
        int idPlan,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        try
        {
            // Generar clave de cache para el nombre del plan
            var claveCache = GenerarClaveCacheNombrePlan(idPlan, idCompania);

            // Intentar obtener desde cache
            if (_cache.TryGetValue(claveCache, out string? nombrePlanCache) && !string.IsNullOrWhiteSpace(nombrePlanCache))
            {
                return nombrePlanCache;
            }

            // Convertir Guid a long para el servicio de catálogos
            // Nota: Esto es una aproximación, puede necesitar ajuste según cómo se almacene el ID de compañía
            var empresaId = ConvertirGuidALong(idCompania);

            var planDetalle = await _servicioCatalogos.ObtenerPlanPorIdAsync(
                idPlan,
                empresaId,
                idProducto: null,
                idGrupoProducto: null,
                cancellationToken);

            var nombrePlan = planDetalle?.Nombre ?? $"Plan {idPlan}";

            // Guardar en cache con tiempo de expiración más largo (los nombres de planes cambian menos)
            var opcionesCache = new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TiempoExpiracionNombresPlanes,
                SlidingExpiration = TimeSpan.FromMinutes(10), // Renovar si se accede dentro de 10 minutos
                Priority = CacheItemPriority.Normal
            };

            _cache.Set(claveCache, nombrePlan, opcionesCache);

            return nombrePlan;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Warning(
                "Error al obtener nombre del plan desde catálogo",
                new Dictionary<string, string>
                {
                    { "IdPlan", idPlan.ToString() },
                    { "IdCompania", idCompania.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            return $"Plan {idPlan}";
        }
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
                    { "IdCompania", idCompania.ToString() }
                });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Warning(
                "Error al invalidar cache de nombre de plan",
                new Dictionary<string, string>
                {
                    { "IdPlan", idPlan.ToString() },
                    { "IdCompania", idCompania.ToString() },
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
            Tarifa = p.Tarifa,
            FechaCoberturaHasta = p.FechaCoberturaHasta,
            FechaVenta = p.FechaVenta,
            FechaCreacion = p.FechaCreacion,
            Activo = p.Activo,
            Rol = p.Rol,
            Provincia = p.Provincia,
            Ciudad = p.Ciudad,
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
    /// Formatea el monto como tarifa
    /// </summary>
    private static string FormatearTarifa(decimal monto)
    {
        return monto.ToString("C", new CultureInfo("es-EC"));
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
            _loggerEventGrid.Info(
                "Consultando dependientes en API de conexión externa",
                new Dictionary<string, string>
                {
                    { ClaveLogNumeroCertificado, numeroCertificado }
                });

            var dependientesExternos = await _servicioDependientes.ObtenerDependientesAsync(
                numeroCertificado,
                cancellationToken);

            _loggerEventGrid.Info(
                "Respuesta de dependientes recibida desde API de conexión externa",
                new Dictionary<string, string>
                {
                    { ClaveLogNumeroCertificado, numeroCertificado },
                    { "TotalDependientesExternos", dependientesExternos.Count.ToString() }
                });

            var dependientesMapeados = dependientesExternos.Select(d => new DependienteDto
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

            _loggerEventGrid.Info(
                "Dependientes mapeados correctamente",
                new Dictionary<string, string>
                {
                    { ClaveLogNumeroCertificado, numeroCertificado },
                    { "TotalDependientesMapeados", dependientesMapeados.Count.ToString() }
                });

            return dependientesMapeados;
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

    /// <summary>
    /// Obtiene los pagos e instalmentos desde la API externa y los mapea al DTO
    /// </summary>
    private async Task<PagosInstalmentosDto?> ObtenerPagosInstalmentosAsync(
        string idContrato,
        CancellationToken cancellationToken)
    {
        try
        {
            var pagosExternos = await _servicioPagosInstalmentos.ObtenerPagosInstalmentosAsync(
                idContrato,
                cancellationToken);

            if (pagosExternos == null)
            {
                return null;
            }

            return new PagosInstalmentosDto
            {
                Total = pagosExternos.Total,
                TotalPaid = pagosExternos.TotalPaid,
                TotalCreditNote = pagosExternos.TotalCreditNote,
                Installments = pagosExternos.Installments.Select(i => new InstalmentoDto
                {
                    PaymentInstallmentId = i.PaymentInstallmentId,
                    ContractId = i.ContractId,
                    PaymentInstallmentNumber = i.PaymentInstallmentNumber,
                    DateToPay = ParsearFechaNacimiento(i.DateToPay),
                    CreatedDate = ParsearFechaNacimiento(i.CreatedDate),
                    DatePaid = ParsearFechaNacimiento(i.DatePaid),
                    InstallmentAmount = i.InstallmentAmount,
                    InstallmentStatusName = i.InstallmentStatusName ?? string.Empty
                }).ToList()
            };
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Warning(
                "Error al obtener pagos e instalmentos desde API externa",
                new Dictionary<string, string>
                {
                    { "IdContrato", idContrato ?? "null" },
                    { ClaveLogMensaje, ex.Message }
                });
            return null;
        }
    }
}
