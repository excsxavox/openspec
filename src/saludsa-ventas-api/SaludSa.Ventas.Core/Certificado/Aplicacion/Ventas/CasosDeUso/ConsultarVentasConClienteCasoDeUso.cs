using System.Linq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using EntidadesVenta = SaludSa.Ventas.Core.Certificado.Entidades;
using EntidadesCliente = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para consultar ventas con información de clientes
/// </summary>
public class ConsultarVentasConClienteCasoDeUso
{
    private const string LogKeyIdCompania = "IdCompania";
    
    // ID de compañía mockeada desde el frontend para obtener nombres de zonas y lugares
    private static readonly Guid IdCompaniaMockVentas = Guid.Parse("6A5D024C-D82A-4286-97BF-09D1EE0EE1D8");

    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly IServicioUsuarios _servicioUsuarios;
    private readonly ILoggerPort _loggerEventGrid;

    public ConsultarVentasConClienteCasoDeUso(
        IVentaRepositorio ventaRepositorio,
        IClienteRepositorio clienteRepositorio,
        IServicioCatalogos servicioCatalogos,
        IServicioUsuarios servicioUsuarios,
        ILoggerPort loggerEventGrid)
    {
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _servicioUsuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta de ventas con información de clientes
    /// </summary>
    public async Task<RespuestaConsultaRepositorio<VentaConClienteDto>> EjecutarAsync(
        ConsultarVentasRequest request,
        Guid? idCompania,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Determinar el estado a filtrar
            // Si se consulta por cliente (IdCliente o IdsClientes) y no se especifica un estado,
            // automáticamente filtrar por estado COMPLETADO
            var idCatEstadoFiltro = request.IdCatEstado;
            var consultaPorCliente = request.IdCliente.HasValue || 
                                     (request.IdsClientes != null && request.IdsClientes.Any());
            
            if (consultaPorCliente && string.IsNullOrWhiteSpace(idCatEstadoFiltro))
            {
                idCatEstadoFiltro = "COMPLETADO";
            }

            // Convertir request a filtros del repositorio
            // NOTA: Si idCompania viene del token (IdTenant de CompaniaNegocio), se filtrará por este valor
            var filtros = new ConsultarVentasFiltros(
                IdCompania: idCompania, // IdTenant del token - si tiene valor, filtra las ventas por esta compañía
                IdVentas: request.IdVentas,
                IdCliente: request.IdCliente,
                IdsClientes: request.IdsClientes,
                IdInterviniente: request.IdInterviniente,
                IdCatEtapa: request.IdCatEtapa,
                IdCatEstado: idCatEstadoFiltro,
                IdCatTipoVenta: request.IdCatTipoVenta,
                IdVendedor: request.IdVendedor,
                IdGrupoProducto: request.IdGrupoProducto,
                IdProducto: request.IdProducto,
                IdPlan: request.IdPlan,
                MontoMinimo: request.MontoMinimo,
                MontoMaximo: request.MontoMaximo,
                FechaCreacionDesde: request.FechaCreacionDesde,
                FechaCreacionHasta: request.FechaCreacionHasta,
                FechaVentaDesde: request.FechaVentaDesde,
                FechaVentaHasta: request.FechaVentaHasta);

            // Logging detallado de filtros aplicados
            _loggerEventGrid.Info("Filtros aplicados para consulta de ventas", new Dictionary<string, string>
            {
                { LogKeyIdCompania, idCompania?.ToString() ?? "null" },
                { "IdCompaniaFiltro", idCompania.HasValue ? "SÍ (filtrará por este idCompania)" : "NO (no filtrará por compañía)" },
                { "IdCatEstado", idCatEstadoFiltro ?? "null" },
                { "IdCatEstadoOriginal", request.IdCatEstado ?? "null" },
                { "FiltroAutomaticoCompletado", consultaPorCliente && string.IsNullOrWhiteSpace(request.IdCatEstado) ? "SÍ (aplicado automáticamente)" : "NO" },
                { "ConsultaPorCliente", consultaPorCliente ? "SÍ" : "NO" },
                { "IdVentas", request.IdVentas?.ToString() ?? "null" },
                { "IdCliente", request.IdCliente?.ToString() ?? "null" },
                { "IdsClientes", request.IdsClientes != null && request.IdsClientes.Any() ? string.Join(", ", request.IdsClientes.Select(id => id.ToString())) : "null" },
                { "IdVendedor", request.IdVendedor?.ToString() ?? "null" },
                { "FechaVentaDesde", request.FechaVentaDesde?.ToString("yyyy-MM-dd") ?? "null" },
                { "FechaVentaHasta", request.FechaVentaHasta?.ToString("yyyy-MM-dd") ?? "null" },
                { "Pagina", pagina?.ToString() ?? "null" },
                { "TamanoPagina", tamanoPagina?.ToString() ?? "null" }
            });

            List<EntidadesVenta.Venta> ventas;
            int totalRegistros = 0;

            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                // Consulta paginada
                var resultado = await _ventaRepositorio.ConsultarAsync(
                    filtros,
                    pagina.Value,
                    tamanoPagina.Value,
                    cancellationToken);
                ventas = resultado.Datos;
                totalRegistros = resultado.TotalRegistros;
            }
            else
            {
                // Consulta sin paginación
                ventas = await _ventaRepositorio.ConsultarTodosAsync(
                    filtros,
                    cancellationToken);
                totalRegistros = ventas.Count;
            }

            // Logging de resultados obtenidos
            _loggerEventGrid.Info("Resultados de consulta de ventas", new Dictionary<string, string>
            {
                { "TotalVentasObtenidas", ventas.Count.ToString() },
                { "TotalRegistros", totalRegistros.ToString() },
                { "IdsVentas", string.Join(", ", ventas.Select(v => v.IdVentas.ToString()).Take(10)) }
            });

            // Obtener información de clientes para todas las ventas (optimizado)
            _loggerEventGrid.Info("Iniciando mapeo de ventas con información de clientes, vendedores y lugares", new Dictionary<string, string>
            {
                { "TotalVentas", ventas.Count.ToString() }
            });
            
            var ventasConCliente = await MapearVentasConClienteAsync(ventas, cancellationToken);
            
            _loggerEventGrid.Info("Mapeo de ventas completado", new Dictionary<string, string>
            {
                { "TotalVentasMapeadas", ventasConCliente.Count.ToString() }
            });

            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                return RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                    datos: ventasConCliente,
                    totalRegistros: totalRegistros,
                    pagina: pagina.Value,
                    tamanoPagina: tamanoPagina.Value);
            }
            else
            {
                return RespuestaConsultaRepositorio<VentaConClienteDto>.SinPaginacion(ventasConCliente);
            }
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar ventas con cliente",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    /// <summary>
    /// Mapea las ventas agregando información de clientes y catálogos
    /// Optimizado para evitar consultas N+1 usando Include
    /// Obtiene el IdAffinity (idSponsor) usando los idCompania únicos de las ventas consultadas
    /// NOTA: El idCompania en la tabla Ventas es en realidad IdTenant de CompaniaNegocio
    /// </summary>
    private async Task<List<VentaConClienteDto>> MapearVentasConClienteAsync(
        List<EntidadesVenta.Venta> ventas,
        CancellationToken cancellationToken)
    {
        _loggerEventGrid.Info("=== INICIANDO MAPEO DE VENTAS CON CLIENTE ===", new Dictionary<string, string>
        {
            { "TotalVentas", ventas.Count.ToString() }
        });
        
        if (ventas.Count == 0)
        {
            return new List<VentaConClienteDto>();
        }

        const long sponsorIdDefault = 9L;

        // Obtener los idCompania únicos de las ventas consultadas (desde la tabla de ventas)
        // NOTA: Estos idCompania son en realidad IdTenant de CompaniaNegocio
        var idsCompaniasUnicos = ventas
            .Select(v => v.IdCompania)
            .Distinct()
            .ToList();

        _loggerEventGrid.Info("Iniciando obtención de IdAffinity para compañías únicas desde ventas", new Dictionary<string, string>
        {
            { "TotalVentas", ventas.Count.ToString() },
            { "TotalCompaniasUnicas", idsCompaniasUnicos.Count.ToString() },
            { "IdsCompanias", string.Join(", ", idsCompaniasUnicos.Select(c => c.ToString())) },
            { "Nota", "Estos idCompania son IdTenant de CompaniaNegocio" },
            { "SponsorIdDefault", sponsorIdDefault.ToString() }
        });

        // Obtener IdAffinity (idSponsor) para cada idCompania único mediante gRPC
        // El método gRPC busca por IdTenant de CompaniaNegocio (que es el idCompania de las ventas)
        var companiaSponsorDict = new Dictionary<Guid, long>();
        var tareasObtenerAffinity = idsCompaniasUnicos.Select(async idCompaniaVenta =>
        {
            try
            {
                _loggerEventGrid.Info("Consultando IdAffinity por IdTenant (idCompania de venta) mediante gRPC", new Dictionary<string, string>
                {
                    { LogKeyIdCompania, idCompaniaVenta.ToString() },
                    { "Nota", "Este idCompania es IdTenant de CompaniaNegocio" }
                });

                var (idAffinity, encontrado) = await _servicioUsuarios.ObtenerIdAffinityPorCompaniaAsync(
                    idCompaniaVenta,
                    cancellationToken);

                var sponsorId = encontrado && idAffinity.HasValue 
                    ? idAffinity.Value 
                    : sponsorIdDefault;

                var logData = new Dictionary<string, string>
                {
                    { LogKeyIdCompania, idCompaniaVenta.ToString() },
                    { "IdAffinityObtenido", idAffinity?.ToString() ?? "null" },
                    { "Encontrado", encontrado.ToString() },
                    { "SponsorIdFinal", sponsorId.ToString() },
                    { "UsandoDefault", (sponsorId == sponsorIdDefault && (!encontrado || !idAffinity.HasValue)).ToString() }
                };

                if (encontrado && idAffinity.HasValue)
                {
                    _loggerEventGrid.Info("IdAffinity obtenido correctamente", logData);
                }
                else if (encontrado && !idAffinity.HasValue)
                {
                    _loggerEventGrid.Warning("Compañía encontrada pero sin IdAffinity, usando valor por defecto", logData);
                }
                else
                {
                    _loggerEventGrid.Warning("Compañía no encontrada, usando valor por defecto", logData);
                }

                return (idCompaniaVenta, sponsorId);
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Error(
                    "Error al obtener IdAffinity por compañía, usando valor por defecto",
                    ex,
                    new Dictionary<string, string>
                    {
                        { LogKeyIdCompania, idCompaniaVenta.ToString() },
                        { "SponsorIdDefault", sponsorIdDefault.ToString() },
                        { "TipoExcepcion", ex.GetType().Name },
                        { "Mensaje", ex.Message }
                    });
                return (idCompaniaVenta, sponsorIdDefault);
            }
        });

        var resultadosAffinity = await Task.WhenAll(tareasObtenerAffinity);
        foreach (var (idCompaniaVenta, sponsorId) in resultadosAffinity)
        {
            companiaSponsorDict[idCompaniaVenta] = sponsorId;
        }

        // Obtener los sponsorId únicos para consultar catálogos
        var sponsorIdsUnicos = companiaSponsorDict.Values.Distinct().ToList();

        _loggerEventGrid.Info("Resumen de mapeo IdCompania -> SponsorId", new Dictionary<string, string>
        {
            { "TotalMapeos", companiaSponsorDict.Count.ToString() },
            { "SponsorIdsUnicos", string.Join(", ", sponsorIdsUnicos.Select(s => s.ToString())) },
            { "MapeosDetallados", string.Join("; ", companiaSponsorDict.Select(kvp => $"{kvp.Key}={kvp.Value}")) }
        });

        // Cargar datos necesarios en paralelo
        var clientesDict = await ObtenerClientesAsync(ventas, cancellationToken);
        
        // Obtener información de vendedores únicos
        var idsVendedores = ventas
            .Where(v => v.IdVendedor != Guid.Empty)
            .Select(v => v.IdVendedor)
            .Distinct()
            .ToList();
        
        var idCompaniaParaUsuarios = idsCompaniasUnicos.FirstOrDefault();
        
        _loggerEventGrid.Info("Obteniendo información de vendedores", new Dictionary<string, string>
        {
            { "TotalVendedores", idsVendedores.Count.ToString() },
            { "IdCompaniaParaUsuarios", idCompaniaParaUsuarios.ToString() },
            { "IdsVendedores", string.Join(", ", idsVendedores.Take(5).Select(v => v.ToString())) }
        });
        
        var vendedoresDict = await _servicioUsuarios.ObtenerInformacionUsuariosAsync(
            idsVendedores,
            idCompaniaParaUsuarios,
            cancellationToken);
        
        _loggerEventGrid.Info("Información de vendedores obtenida", new Dictionary<string, string>
        {
            { "TotalVendedoresObtenidos", vendedoresDict.Count.ToString() },
            { "VendedoresConNombre", vendedoresDict.Count(kvp => !string.IsNullOrWhiteSpace(kvp.Value.Item1)).ToString() }
        });
        
        // Consultar catálogos para cada sponsorId único
        var catalogosPorSponsor = new Dictionary<long, (Dictionary<int, string> ProductosDict, Dictionary<int, string> GruposProductoDict, Dictionary<int, PlanCompletoInfo> PlanesCompletosDict)>();
        var tareasCatalogos = sponsorIdsUnicos.Select(async sponsorId =>
        {
            _loggerEventGrid.Info("Consultando catálogos mediante gRPC usando sponsorId", new Dictionary<string, string>
            {
                { "SponsorId", sponsorId.ToString() }
            });

            var catalogos = await ObtenerInformacionCatalogosAsync(sponsorId, cancellationToken);

            _loggerEventGrid.Info("Catálogos obtenidos para sponsorId", new Dictionary<string, string>
            {
                { "SponsorId", sponsorId.ToString() },
                { "TotalPlanes", catalogos.PlanesCompletosDict.Count.ToString() },
                { "TotalProductos", catalogos.ProductosDict.Count.ToString() },
                { "TotalGruposProducto", catalogos.GruposProductoDict.Count.ToString() }
            });

            return (sponsorId, catalogos);
        });

        var resultadosCatalogos = await Task.WhenAll(tareasCatalogos);
        foreach (var (sponsorId, catalogos) in resultadosCatalogos)
        {
            catalogosPorSponsor[sponsorId] = catalogos;
        }

        // Crear diccionario inverso: sponsorId -> primer idCompania (para fallback HTTP si es necesario)
        var sponsorIdCompaniaDict = companiaSponsorDict
            .GroupBy(kvp => kvp.Value)
            .ToDictionary(g => g.Key, g => g.First().Key);

        // Consultar zonificación para cada sponsorId único
        var zonificacionPorSponsor = new Dictionary<long, (Dictionary<Guid, string> NombresZonasDict, Dictionary<Guid, string> NombresLugaresDict)>();
        var tareasZonificacion = sponsorIdsUnicos.Select(async sponsorId =>
        {
            // Usar la compañía mockeada desde el frontend para obtener nombres de zonas y lugares
            // Esto asegura que se obtengan los datos de la compañía correcta que tiene zonas y lugares registrados
            var idCompaniaParaZonificacion = IdCompaniaMockVentas;
            var zonificacion = await ObtenerNombresZonificacionAsync(ventas, idCompaniaParaZonificacion, sponsorId, cancellationToken);
            return (sponsorId, zonificacion);
        });

        var resultadosZonificacion = await Task.WhenAll(tareasZonificacion);
        foreach (var (sponsorId, zonificacion) in resultadosZonificacion)
        {
            zonificacionPorSponsor[sponsorId] = zonificacion;
        }

        // Mapear cada venta usando los catálogos correspondientes a su sponsorId
        var ventasMapeadas = ventas.Select(venta =>
        {
            var sponsorIdVenta = companiaSponsorDict[venta.IdCompania];
            var (productosDict, gruposProductoDict, planesCompletosDict) = catalogosPorSponsor[sponsorIdVenta];
            var (nombresZonasDict, nombresLugaresDict) = zonificacionPorSponsor[sponsorIdVenta];

            _loggerEventGrid.Info("Mapeando venta con sponsorId obtenido", new Dictionary<string, string>
            {
                { "IdVentas", venta.IdVentas.ToString() },
                { LogKeyIdCompania, venta.IdCompania.ToString() },
                { "SponsorIdUsado", sponsorIdVenta.ToString() },
                { "IdProducto", venta.IdProducto.ToString() },
                { "IdGrupoProducto", venta.IdGrupoProducto.ToString() },
                { "IdPlan", venta.IdPlan.ToString() }
            });

            return MapearVentaIndividual(
                venta,
                clientesDict,
                vendedoresDict,
                productosDict,
                gruposProductoDict,
                planesCompletosDict,
                nombresZonasDict,
                nombresLugaresDict);
        }).ToList();

        _loggerEventGrid.Info("Mapeo de ventas completado", new Dictionary<string, string>
        {
            { "TotalVentasMapeadas", ventasMapeadas.Count.ToString() },
            { "TotalSponsorIdsUsados", sponsorIdsUnicos.Count.ToString() }
        });

        return ventasMapeadas;
    }

    /// <summary>
    /// Obtiene los clientes únicos de las ventas
    /// </summary>
    private async Task<Dictionary<Guid, EntidadesCliente.Cliente>> ObtenerClientesAsync(
        List<EntidadesVenta.Venta> ventas,
        CancellationToken cancellationToken)
    {
        var idsClientes = ventas
            .Select(v => v.IdClienteTipoTitular)
            .Distinct()
            .ToList();

        var clientesConInterviniente = await _clienteRepositorio.ObtenerPorIdsConIntervinienteAsync(
            idsClientes,
            cancellationToken);

        return clientesConInterviniente.ToDictionary(c => c.IdClientes, c => c);
    }

    /// <summary>
    /// Obtiene información de catálogos (planes, productos y grupos de productos) mediante gRPC usando el sponsorId
    /// </summary>
    private async Task<(Dictionary<int, string> ProductosDict, Dictionary<int, string> GruposProductoDict, Dictionary<int, PlanCompletoInfo> PlanesCompletosDict)> ObtenerInformacionCatalogosAsync(
        long sponsorId,
        CancellationToken cancellationToken)
    {
        // Consultar planes mediante gRPC de catálogos usando el sponsorId obtenido del gRPC de usuarios
        var planesCompletosDict = await _servicioCatalogos.ObtenerPlanesCompletosAsync(
            sponsorId,
            cancellationToken);

        var productosDict = planesCompletosDict.Values
            .Where(p => p.ProductoId > 0)
            .GroupBy(p => p.ProductoId)
            .ToDictionary(g => g.Key, g => g.First().ProductoNombre ?? string.Empty);

        var gruposProductoDict = planesCompletosDict.Values
            .Where(p => p.GrupoProductoId.HasValue && p.GrupoProductoId.Value > 0)
            .GroupBy(p => p.GrupoProductoId!.Value)
            .ToDictionary(g => g.Key, g => g.First().GrupoProductoNombre ?? string.Empty);

        return (productosDict, gruposProductoDict, planesCompletosDict);
    }

    /// <summary>
    /// Obtiene los nombres de zonas y lugares desde catálogos o servicio de usuarios mediante gRPC usando el sponsorId
    /// </summary>
    private async Task<(Dictionary<Guid, string> NombresZonasDict, Dictionary<Guid, string> NombresLugaresDict)> ObtenerNombresZonificacionAsync(
        List<EntidadesVenta.Venta> ventas,
        Guid? idCompania,
        long sponsorId,
        CancellationToken cancellationToken)
    {
        var idsZonas = ventas
            .Where(v => v.IdJerarquiaZona != Guid.Empty)
            .Select(v => v.IdJerarquiaZona)
            .Distinct()
            .ToList();

        var idsLugares = ventas
            .Where(v => v.IdLugar != Guid.Empty)
            .Select(v => v.IdLugar)
            .Distinct()
            .ToList();

        _loggerEventGrid.Info("Obteniendo nombres de zonificación", new Dictionary<string, string>
        {
            { "SponsorId", sponsorId.ToString() },
            { "IdCompania", idCompania?.ToString() ?? "null" },
            { "TotalZonas", idsZonas.Count.ToString() },
            { "TotalLugares", idsLugares.Count.ToString() }
        });
        
        _loggerEventGrid.Info("Intentando obtener nombres de zonificación desde catálogos", new Dictionary<string, string>
        {
            { "SponsorId", sponsorId.ToString() },
            { "TotalZonas", idsZonas.Count.ToString() },
            { "TotalLugares", idsLugares.Count.ToString() }
        });
        
        var (nombresZonasDictCatalogo, nombresLugaresDictCatalogo) = await _servicioCatalogos.ObtenerNombresZonificacionAsync(
            idsZonas,
            idsLugares,
            sponsorId,
            cancellationToken);

        _loggerEventGrid.Info("Nombres de zonificación desde catálogos", new Dictionary<string, string>
        {
            { "TotalZonasCatalogo", nombresZonasDictCatalogo.Count.ToString() },
            { "TotalLugaresCatalogo", nombresLugaresDictCatalogo.Count.ToString() },
            { "UsandoFallbackUsuarios", (nombresZonasDictCatalogo.Count == 0 || nombresLugaresDictCatalogo.Count == 0).ToString() }
        });

        // Si el servicio de catálogos no devolvió datos (porque gRPC falló), usar el servicio de usuarios como fallback
        Dictionary<Guid, string> nombresZonasDict;
        Dictionary<Guid, string> nombresLugaresDict;
        
        if (nombresZonasDictCatalogo.Count > 0)
        {
            nombresZonasDict = nombresZonasDictCatalogo;
            _loggerEventGrid.Info("Usando nombres de zonas desde catálogos", new Dictionary<string, string>
            {
                { "TotalZonas", nombresZonasDict.Count.ToString() }
            });
        }
        else
        {
            _loggerEventGrid.Info("Catálogos no devolvió zonas, usando servicio de usuarios como fallback", new Dictionary<string, string>());
            nombresZonasDict = await _servicioUsuarios.ObtenerNombresZonasAsync(idsZonas, idCompania, cancellationToken);
        }

        if (nombresLugaresDictCatalogo.Count > 0)
        {
            nombresLugaresDict = nombresLugaresDictCatalogo;
            _loggerEventGrid.Info("Usando nombres de lugares desde catálogos", new Dictionary<string, string>
            {
                { "TotalLugares", nombresLugaresDict.Count.ToString() }
            });
        }
        else
        {
            _loggerEventGrid.Info("Catálogos no devolvió lugares, usando servicio de usuarios como fallback", new Dictionary<string, string>());
            nombresLugaresDict = await _servicioUsuarios.ObtenerNombresLugaresAsync(idsLugares, idCompania, cancellationToken);
        }

        _loggerEventGrid.Info("Nombres de zonificación finales", new Dictionary<string, string>
        {
            { "TotalZonasFinal", nombresZonasDict.Count.ToString() },
            { "TotalLugaresFinal", nombresLugaresDict.Count.ToString() }
        });

        return (nombresZonasDict, nombresLugaresDict);
    }

    /// <summary>
    /// Mapea una venta individual agregando información de clientes, vendedores, catálogos, zonas y lugares
    /// </summary>
    private static VentaConClienteDto MapearVentaIndividual(
        EntidadesVenta.Venta venta,
        Dictionary<Guid, EntidadesCliente.Cliente> clientesDict,
        Dictionary<Guid, (string? NombreCompleto, string? NumeroIdentificacion)> vendedoresDict,
        Dictionary<int, string> productosDict,
        Dictionary<int, string> gruposProductoDict,
        Dictionary<int, PlanCompletoInfo> planesCompletosDict,
        Dictionary<Guid, string> nombresZonasDict,
        Dictionary<Guid, string> nombresLugaresDict)
    {
        var cliente = clientesDict.GetValueOrDefault(venta.IdClienteTipoTitular);
        var nombreCliente = ObtenerNombreCliente(cliente);
        var numeroIdentificacionCliente = cliente?.Interviniente?.NumeroIdentificacion;

        var nombreProducto = ObtenerNombreProducto(venta.IdProducto, productosDict);
        var nombreGrupoProducto = ObtenerNombreGrupoProducto(venta.IdGrupoProducto, gruposProductoDict);
        var nombrePlan = ObtenerNombrePlan(venta.IdPlan, planesCompletosDict);
        var nombreZona = ObtenerNombreZona(venta.IdJerarquiaZona, nombresZonasDict);
        var nombreLugar = ObtenerNombreLugar(venta.IdLugar, nombresLugaresDict);

        // Obtener información del vendedor desde el diccionario
        var (nombreVendedorCompleto, numeroIdentificacionVendedor) = vendedoresDict.GetValueOrDefault(venta.IdVendedor);
        // Usar el nombre completo del servicio de usuarios si está disponible
        // NOTA: Si nombreVendedorCompleto es null o vacío, significa que el servicio de usuarios no devolvió datos
        // En ese caso, dejamos el nombre como null (no usamos UsuarioCreacion porque ese es el usuario que creó la venta, no el vendedor)
        var nombreVendedorFinal = nombreVendedorCompleto; // Puede ser null si el vendedor no existe o no se pudo obtener

        // Crear objeto completo del cliente
        var clienteDto = cliente != null
            ? new ClienteVentaDto(
                IdCliente: venta.IdClienteTipoTitular,
                NombreCliente: nombreCliente,
                NumeroIdentificacion: numeroIdentificacionCliente)
            : null;

        // Crear objeto completo del vendedor con información del servicio de usuarios
        // Siempre crear el objeto si IdVendedor no es Empty, incluso si no hay nombre disponible
        var vendedorDto = venta.IdVendedor != Guid.Empty
            ? new VendedorVentaDto(
                IdVendedor: venta.IdVendedor,
                NombreVendedor: nombreVendedorFinal, // Puede ser null si el servicio no devolvió datos
                NumeroIdentificacion: numeroIdentificacionVendedor) // Puede ser null si el servicio no devolvió datos
            : null;

        // Crear objeto completo del lugar con nombre obtenido del servicio
        // Siempre crear el objeto si IdLugar no es Empty, incluso si no hay nombre disponible
        var lugarDto = venta.IdLugar != Guid.Empty
            ? new LugarVentaDto(
                IdLugar: venta.IdLugar,
                NombreLugar: nombreLugar, // Puede ser null si el servicio no devolvió datos
                IdJerarquiaZona: venta.IdJerarquiaZona,
                NombreJerarquiaZona: nombreZona) // Puede ser null si el servicio no devolvió datos
            : null;

        return new VentaConClienteDto(
            IdVentas: venta.IdVentas,
            IdProducto: venta.IdProducto,
            NombreProducto: nombreProducto,
            FechaVenta: venta.FechaVenta,
            FechaCreacion: venta.FechaCreacion,
            IdGrupoProducto: venta.IdGrupoProducto,
            NombreGrupoProducto: nombreGrupoProducto,
            IdPlan: venta.IdPlan,
            NombrePlan: nombrePlan,
            IdVendedor: venta.IdVendedor,
            NombreVendedor: nombreVendedorFinal,
            Vendedor: vendedorDto,
            IdCliente: venta.IdClienteTipoTitular,
            NombreCliente: nombreCliente,
            Cliente: clienteDto,
            IdCatEstado: venta.IdCatEstado,
            IdJerarquiaZona: venta.IdJerarquiaZona,
            NombreJerarquiaZona: nombreZona,
            IdLugar: venta.IdLugar,
            NombreLugar: nombreLugar,
            Lugar: lugarDto,
            Sucursal: nombreLugar); // Alias de NombreLugar para compatibilidad con el frontend
    }

    /// <summary>
    /// Obtiene el nombre del producto desde el diccionario
    /// </summary>
    private static string? ObtenerNombreProducto(int idProducto, Dictionary<int, string> productosDict)
    {
        return idProducto > 0 && productosDict.TryGetValue(idProducto, out var nombre) ? nombre : null;
    }

    /// <summary>
    /// Obtiene el nombre del grupo de producto desde el diccionario
    /// </summary>
    private static string? ObtenerNombreGrupoProducto(int idGrupoProducto, Dictionary<int, string> gruposProductoDict)
    {
        return idGrupoProducto > 0 && gruposProductoDict.TryGetValue(idGrupoProducto, out var nombre) ? nombre : null;
    }

    /// <summary>
    /// Obtiene el nombre del plan desde el diccionario
    /// </summary>
    private static string? ObtenerNombrePlan(int idPlan, Dictionary<int, PlanCompletoInfo> planesCompletosDict)
    {
        return idPlan > 0 && planesCompletosDict.TryGetValue(idPlan, out var planInfo) ? planInfo.PlanNombre : null;
    }

    /// <summary>
    /// Obtiene el nombre de la zona desde el diccionario
    /// </summary>
    private static string? ObtenerNombreZona(Guid idJerarquiaZona, Dictionary<Guid, string> nombresZonasDict)
    {
        return idJerarquiaZona != Guid.Empty && nombresZonasDict.TryGetValue(idJerarquiaZona, out var nombre) ? nombre : null;
    }

    /// <summary>
    /// Obtiene el nombre del lugar desde el diccionario
    /// </summary>
    private static string? ObtenerNombreLugar(Guid idLugar, Dictionary<Guid, string> nombresLugaresDict)
    {
        return idLugar != Guid.Empty && nombresLugaresDict.TryGetValue(idLugar, out var nombre) ? nombre : null;
    }

    /// <summary>
    /// Obtiene el nombre del cliente desde el interviniente
    /// </summary>
    private static string? ObtenerNombreCliente(EntidadesCliente.Cliente? cliente)
    {
        if (cliente?.Interviniente == null)
        {
            return null;
        }

        var interviniente = cliente.Interviniente;

        // Si es persona natural, usar nombres y apellidos
        if (!string.IsNullOrWhiteSpace(interviniente.Nombres) || 
            !string.IsNullOrWhiteSpace(interviniente.Apellidos))
        {
            return $"{interviniente.Nombres} {interviniente.Apellidos}".Trim();
        }

        // Si es empresa, usar razón social
        if (!string.IsNullOrWhiteSpace(interviniente.RazonSocial))
        {
            return interviniente.RazonSocial;
        }

        return null;
    }
}
