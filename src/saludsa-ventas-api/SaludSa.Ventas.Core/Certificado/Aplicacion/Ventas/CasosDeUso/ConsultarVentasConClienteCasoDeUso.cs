using System.Linq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;
using EntidadesVenta = SaludSa.Ventas.Core.Certificado.Entidades;
using EntidadesCliente = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para consultar ventas con información de clientes
/// </summary>
public class ConsultarVentasConClienteCasoDeUso : IConsultarVentasConClienteCasoDeUso
{
    private const string LogKeyIdCompania = "IdCompania";

    /// <summary>
    /// Código del catálogo tipo de venta para resolver IdCatalogoDetalles (GUID) a descripción.
    /// </summary>
    private const string CodigoCatalogoTipoVenta = "CLASIFICACION_TIPO_VENTA";

    /// <summary>
    /// Código del catálogo estado de venta para resolver IdCatEstado (GUID o código) a descripción.
    /// Corresponde a [Sistema].[Catalogo].Codigo = 'ESTADO'.
    /// </summary>
    private const string CodigoCatalogoEstadoVenta = "ESTADO";

    /// <summary>
    /// Catálogo estático fallback para estados de venta cuando el catálogo no está disponible.
    /// Solo códigos; los GUIDs se resuelven exclusivamente desde el catálogo.
    /// </summary>
    private static readonly Dictionary<string, string> CatalogoEstadoVentaFallback = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        { "PENDIENTE", "Pendiente" },
        { "COMPLETADO", "Completado" },
        { "COMPLETADA", "Completada" },
        { "CANCELADO", "Cancelado" },
        { "ANULADO", "Anulado" },
        { "EN_PROCESO", "En proceso" },
        { "APROBADA", "Aprobada" },
        { "RECHAZADA", "Rechazada" }
    };

    /// <summary>
    /// Catálogo estático código IdCatTipoMetodoPago -> descripción (merge para Tipo de Cuenta).
    /// </summary>
    private static readonly Dictionary<string, string> CatalogoTipoMetodoPago = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        { "TARJETA_CREDITO", "Tarjeta de Crédito" },
        { "TARJETA_DE_CREDITO", "Tarjeta de Crédito" },
        { "TRANSFERENCIA_BANCARIA", "Transferencia Bancaria" },
        { "TRANSFERENCIA", "Transferencia Bancaria" },
        { "EFECTIVO", "Efectivo" },
        { "CHEQUE", "Cheque" },
        { "OTRO", "Otro" }
    };

    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly IMetodoPagoClienteRepositorio _metodoPagoClienteRepositorio;
    private readonly IConsultaVentasConClienteServiciosExternos _serviciosExternos;
    private readonly IParametrizacionIncentivoRepositorio _parametrizacionIncentivoRepositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public ConsultarVentasConClienteCasoDeUso(
        IVentaRepositorio ventaRepositorio,
        IClienteRepositorio clienteRepositorio,
        IIntervinienteRepositorio intervinienteRepositorio,
        IMetodoPagoClienteRepositorio metodoPagoClienteRepositorio,
        IConsultaVentasConClienteServiciosExternos serviciosExternos,
        IParametrizacionIncentivoRepositorio parametrizacionIncentivoRepositorio,
        ILoggerPort loggerEventGrid)
    {
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _intervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        _metodoPagoClienteRepositorio = metodoPagoClienteRepositorio ?? throw new ArgumentNullException(nameof(metodoPagoClienteRepositorio));
        _serviciosExternos = serviciosExternos ?? throw new ArgumentNullException(nameof(serviciosExternos));
        ArgumentNullException.ThrowIfNull(serviciosExternos.Catalogos, nameof(IConsultaVentasConClienteServiciosExternos.Catalogos));
        ArgumentNullException.ThrowIfNull(serviciosExternos.Usuarios, nameof(IConsultaVentasConClienteServiciosExternos.Usuarios));
        _parametrizacionIncentivoRepositorio = parametrizacionIncentivoRepositorio
            ?? throw new ArgumentNullException(nameof(parametrizacionIncentivoRepositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta de ventas con información de clientes y filtros opcionales
    /// Implementa IConsultarVentasConClienteCasoDeUso
    /// </summary>
    public async Task<RespuestaConsultaRepositorio<VentaConClienteDto>> EjecutarAsync(
        ConsultarVentasConFiltrosClienteRequest request,
        CancellationToken cancellationToken = default)
    {
        // Buscar IDs de clientes si se proporcionan filtros de cliente
        List<Guid>? idsClientes = null;
        if (!string.IsNullOrWhiteSpace(request.NumeroIdentificacion) || !string.IsNullOrWhiteSpace(request.NombreCliente))
        {
            idsClientes = await BuscarIdsClientesPorFiltrosAsync(
                request.IdCompania,
                request.NumeroIdentificacion,
                request.NombreCliente,
                cancellationToken);
            
            // Si no se encuentran clientes, retornar lista vacía (no error)
            if (idsClientes == null || idsClientes.Count == 0)
            {
                return CrearRespuesta(new List<VentaConClienteDto>(), 0, request.Pagina, request.TamanoPagina);
            }
        }

        // Construir ConsultarVentasRequest desde el request con filtros de cliente
        var consultarVentasRequest = new ConsultarVentasRequest(
            IdCompania: request.IdsCompaniaVentasJerarquia != null ? null : request.IdCompania,
            IdsCompania: request.IdsCompaniaVentasJerarquia,
            IdCatEstado: request.IdCatEstado,
            FechaVentaDesde: request.FechaVentaDesde,
            FechaVentaHasta: request.FechaVentaHasta,
            IdVendedor: request.IdVendedor,
            IdCliente: request.IdCliente,
            IdsClientes: idsClientes,
            IdPlan: request.IdPlan,
            IdsJerarquiaZona: request.IdsJerarquiaZona,
            IdLugar: request.IdLugar,
            IdsLugares: request.IdsLugares);

        return await EjecutarConVentasRequestAsync(
            consultarVentasRequest,
            request.IdCompania,
            request.Pagina,
            request.TamanoPagina,
            request.IgnorarEnriquecimientoZonificacion,
            cancellationToken);
    }

    /// <summary>
    /// Ejecuta la consulta de ventas con información de clientes (método interno)
    /// </summary>
    public async Task<RespuestaConsultaRepositorio<VentaConClienteDto>> EjecutarAsync(
        ConsultarVentasRequest request,
        Guid? idCompania,
        int? pagina,
        int? tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        return await EjecutarConVentasRequestAsync(
            request,
            idCompania,
            pagina,
            tamanoPagina,
            ignorarEnriquecimientoZonificacion: false,
            cancellationToken);
    }

    /// <summary>
    /// Núcleo de la consulta: repositorio + mapeo con opción de omitir enriquecimiento de zonificación (rendimiento).
    /// </summary>
    private async Task<RespuestaConsultaRepositorio<VentaConClienteDto>> EjecutarConVentasRequestAsync(
        ConsultarVentasRequest request,
        Guid? idCompania,
        int? pagina,
        int? tamanoPagina,
        bool ignorarEnriquecimientoZonificacion,
        CancellationToken cancellationToken)
    {
        try
        {
            var idCatEstadoFiltro = DeterminarEstadoFiltro(request);
            var filtros = CrearFiltros(request, idCompania, idCatEstadoFiltro);

            LogConsultaInicio(idCompania, idCatEstadoFiltro, request);

            var (ventas, totalRegistros) = await ConsultarVentasAsync(
                filtros,
                pagina,
                tamanoPagina,
                cancellationToken);

            var ventasConCliente = await MapearVentasConClienteAsync(
                ventas,
                request,
                idCompania,
                ignorarEnriquecimientoZonificacion,
                cancellationToken);

            LogConsultaCompletada(ventasConCliente.Count, totalRegistros);

            return CrearRespuesta(ventasConCliente, totalRegistros, pagina, tamanoPagina);
        }
        catch (Exception ex)
        {
            LoggingHelper.LogError(_loggerEventGrid,
                "Error al consultar ventas con cliente",
                ex,
                ("Mensaje", ex.Message));
            throw;
        }
    }

    /// <summary>
    /// Busca los IDs de clientes por número de identificación o nombre
    /// </summary>
    private async Task<List<Guid>> BuscarIdsClientesPorFiltrosAsync(
        Guid idCompania,
        string? numeroIdentificacion,
        string? nombreCliente,
        CancellationToken cancellationToken)
    {
        var filtrosCliente = new ConsultarClientesFiltros(
            IdCompania: idCompania,
            NumeroIdentificacion: numeroIdentificacion,
            NombresApellidos: nombreCliente);

        var clientes = await _clienteRepositorio.ConsultarTodosAsync(filtrosCliente, cancellationToken);
        
        return clientes.Select(c => c.IdClientes).Distinct().ToList();
    }

    /// <summary>
    /// Determina el estado a filtrar según la consulta
    /// </summary>
    private static string? DeterminarEstadoFiltro(ConsultarVentasRequest request)
    {
        var idCatEstadoFiltro = request.IdCatEstado;
        var consultaPorCliente = EsConsultaPorCliente(request);
        
        if (consultaPorCliente && string.IsNullOrWhiteSpace(idCatEstadoFiltro) && !request.NoForzarEstadoCompletadoPorDefecto)
        {
            return "COMPLETADO";
        }

        return idCatEstadoFiltro;
    }

    /// <summary>
    /// Verifica si la consulta es por cliente
    /// </summary>
    private static bool EsConsultaPorCliente(ConsultarVentasRequest request)
    {
        return request.IdCliente.HasValue || 
               (request.IdsClientes != null && request.IdsClientes.Any());
    }

    /// <summary>
    /// Crea los filtros del repositorio a partir del request
    /// </summary>
    private static ConsultarVentasFiltros CrearFiltros(
        ConsultarVentasRequest request,
        Guid? idCompania,
        string? idCatEstadoFiltro,
        IEnumerable<string>? idsCatEstadoFiltro = null)
    {
        return new ConsultarVentasFiltros(
            IdCompania: request.IdsCompania != null ? null : idCompania,
            IdsCompania: request.IdsCompania,
            IdVentas: request.IdVentas,
            IdCliente: request.IdCliente,
            IdsClientes: request.IdsClientes,
            IdInterviniente: request.IdInterviniente,
            IdCatEtapa: request.IdCatEtapa,
            IdCatEstado: idCatEstadoFiltro,
            IdsCatEstado: idsCatEstadoFiltro ?? request.IdsCatEstado,
            EstadosAffinity: request.EstadosAffinity,
            SoloVentasConDocumentoConNumeroCertificado: request.SoloVentasConDocumentoConNumeroCertificado,
            SoloVentasPendientesDigitalizacion: request.SoloVentasPendientesDigitalizacion,
            SoloVentasDigitalizadas: request.SoloVentasDigitalizadas,
            IdCatTipoVenta: request.IdCatTipoVenta,
            IdVendedor: request.IdVendedor,
            IdsVendedores: request.IdsVendedores,
            IdGrupoProducto: request.IdGrupoProducto,
            IdProducto: request.IdProducto,
            IdPlan: request.IdPlan,
            IdsGrupoProducto: request.IdsGrupoProducto,
            IdsProducto: request.IdsProducto,
            IdsPlan: request.IdsPlan,
            IdJerarquiaZona: request.IdJerarquiaZona,
            IdsJerarquiaZona: request.IdsJerarquiaZona,
            IdLugar: request.IdLugar,
            IdsLugares: request.IdsLugares,
            MontoMinimo: request.MontoMinimo,
            MontoMaximo: request.MontoMaximo,
            FechaCreacionDesde: request.FechaCreacionDesde,
            FechaCreacionHasta: request.FechaCreacionHasta,
            FechaVentaDesde: request.FechaVentaDesde,
            FechaVentaHasta: request.FechaVentaHasta);
    }

    /// <summary>
    /// Calcula el total de clientes para logging
    /// </summary>
    private static string CalcularTotalClientes(ConsultarVentasRequest request)
    {
        if (request.IdsClientes != null)
        {
            return request.IdsClientes.Count().ToString();
        }

        return request.IdCliente.HasValue ? "1" : "0";
    }

    /// <summary>
    /// Registra el inicio de la consulta
    /// </summary>
    private void LogConsultaInicio(
        Guid? idCompania,
        string? idCatEstadoFiltro,
        ConsultarVentasRequest request)
    {
        var consultaPorCliente = EsConsultaPorCliente(request);
        var totalClientes = consultaPorCliente 
            ? CalcularTotalClientes(request) 
            : "0";

        LoggingHelper.LogInfo(_loggerEventGrid, "Consultando ventas",
            (LogKeyIdCompania, idCompania?.ToString() ?? "null"),
            ("IdCatEstado", idCatEstadoFiltro ?? "null"),
            ("TotalClientes", totalClientes));
    }

    /// <summary>
    /// Consulta las ventas (paginada o sin paginación)
    /// </summary>
    private async Task<(List<EntidadesVenta.Venta> Ventas, int TotalRegistros)> ConsultarVentasAsync(
        ConsultarVentasFiltros filtros,
        int? pagina,
        int? tamanoPagina,
        CancellationToken cancellationToken)
    {
        if (pagina.HasValue && tamanoPagina.HasValue)
        {
            var resultado = await _ventaRepositorio.ConsultarAsync(
                filtros,
                pagina.Value,
                tamanoPagina.Value,
                cancellationToken);
            return (resultado.Datos, resultado.TotalRegistros);
        }

        var ventas = await _ventaRepositorio.ConsultarTodosAsync(filtros, cancellationToken);
        return (ventas, ventas.Count);
    }

    /// <summary>
    /// Registra la finalización de la consulta
    /// </summary>
    private void LogConsultaCompletada(int totalVentas, int totalRegistros)
    {
        LoggingHelper.LogInfo(_loggerEventGrid, "Consulta de ventas completada",
            ("TotalVentas", totalVentas.ToString()),
            ("TotalRegistros", totalRegistros.ToString()));
    }

    /// <summary>
    /// Crea la respuesta con o sin paginación
    /// </summary>
    private static RespuestaConsultaRepositorio<VentaConClienteDto> CrearRespuesta(
        List<VentaConClienteDto> ventasConCliente,
        int totalRegistros,
        int? pagina,
        int? tamanoPagina)
    {
        if (pagina.HasValue && tamanoPagina.HasValue)
        {
            return RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                datos: ventasConCliente,
                totalRegistros: totalRegistros,
                pagina: pagina.Value,
                tamanoPagina: tamanoPagina.Value);
        }

        return RespuestaConsultaRepositorio<VentaConClienteDto>.SinPaginacion(ventasConCliente);
    }

    /// <summary>
    /// Mapea las ventas agregando información de clientes y catálogos
    /// Optimizado para evitar consultas N+1 usando Include
    /// Obtiene el IdAffinity (idSponsor) usando los idCompania únicos de las ventas consultadas
    /// NOTA: El idCompania en la tabla Ventas es en realidad IdTenant de CompaniaNegocio
    /// </summary>
    private async Task<List<VentaConClienteDto>> MapearVentasConClienteAsync(
        List<EntidadesVenta.Venta> ventas,
        ConsultarVentasRequest requestConsulta,
        Guid? idCompaniaUsuario,
        bool ignorarEnriquecimientoZonificacion,
        CancellationToken cancellationToken)
    {
        if (ventas.Count == 0)
        {
            return new List<VentaConClienteDto>();
        }

        var idsCompaniasUnicos = ventas.Select(v => v.IdCompania).Distinct().ToList();
        var companiaSponsorDict = await ObtenerCompaniaSponsorDictAsync(idsCompaniasUnicos, cancellationToken);
        var sponsorIdsUnicos = companiaSponsorDict.Values.Distinct().ToList();

        var clientesDict = await ObtenerClientesAsync(ventas, cancellationToken);
        var intervinientesEmpresaDict = await ObtenerIntervinientesEmpresaAsync(ventas, cancellationToken);
        var idCompaniaParaUsuarios = ResolverIdCompaniaParaUsuarios(idCompaniaUsuario, idsCompaniasUnicos);
        var vendedoresDict = await ObtenerVendedoresDictAsync(ventas, idCompaniaParaUsuarios, idCompaniaUsuario, cancellationToken);

        var catalogosPorSponsor = await ObtenerCatalogosPorSponsorAsync(sponsorIdsUnicos, cancellationToken);
        var sponsorIdCompaniaDict = companiaSponsorDict
            .GroupBy(kvp => kvp.Value)
            .ToDictionary(g => g.Key, g => g.First().Key);
        var zonificacionPorSponsor = ignorarEnriquecimientoZonificacion
            ? CrearZonificacionVaciaPorSponsor(sponsorIdsUnicos)
            : await ObtenerZonificacionPorSponsorAsync(
                ventas, sponsorIdsUnicos, sponsorIdCompaniaDict, idsCompaniasUnicos, cancellationToken);

        var tipoCuentaPorVenta = await ObtenerTipoCuentaPorVentaAsync(ventas, cancellationToken);
        var tipoVentaPorIdCatalogo = await ObtenerDiccionarioTipoVentaAsync(cancellationToken);
        var (estadoPorIdCatalogo, estadoPorCodigo, estadoPorIdValorPadre, estadoPorCodigoAffinity) = await ObtenerDiccionariosEstadoVentaAsync(cancellationToken);
        var estadoPorIdDetalleDirecto = await ObtenerEstadoPorIdDetalleDirectoAsync(ventas, cancellationToken);

        var resolucion = new DiccionariosResolucion(
            tipoCuentaPorVenta, tipoVentaPorIdCatalogo, estadoPorIdCatalogo, estadoPorCodigo, estadoPorIdValorPadre, estadoPorCodigoAffinity, estadoPorIdDetalleDirecto);

        var datosCliente = new DatosClienteMapeo(clientesDict, intervinientesEmpresaDict);
        var incluirDetallePuntosSinFiltroAgencia = ConsultaSinFiltroAgencia(requestConsulta);
        DetallePuntosVentasRealizadasContext? contextoDetallePuntos = null;
        if (incluirDetallePuntosSinFiltroAgencia)
        {
            var periodo = ResolverPeriodoFechaVentaExclusivo(requestConsulta);
            if (periodo.HasValue)
            {
                contextoDetallePuntos = await ConstruirContextoDetallePuntosSinFiltroAgenciaAsync(
                    ventas,
                    periodo.Value.FechaInicio,
                    periodo.Value.FechaFinExclusivo,
                    cancellationToken).ConfigureAwait(false);
            }
        }

        return MapearVentasIndividuales(
            ventas,
            new ContextoMapeoVentasIndividuales(
                companiaSponsorDict,
                catalogosPorSponsor,
                zonificacionPorSponsor,
                datosCliente,
                vendedoresDict,
                resolucion,
                incluirDetallePuntosSinFiltroAgencia,
                contextoDetallePuntos));
    }

    /// <summary>
    /// Obtiene el diccionario idCompania -> sponsorId (IdAffinity) mediante gRPC.
    /// </summary>
    private async Task<Dictionary<Guid, long>> ObtenerCompaniaSponsorDictAsync(
        List<Guid> idsCompaniasUnicos,
        CancellationToken cancellationToken)
    {
        const long sponsorIdDefault = 9L;
        var tareasObtenerAffinity = idsCompaniasUnicos.Select(async idCompaniaVenta =>
        {
            try
            {
                var (idAffinity, encontrado, _) = await _serviciosExternos.Usuarios.ObtenerIdAffinityPorCompaniaAsync(
                    idCompaniaVenta, cancellationToken);

                var sponsorId = encontrado && idAffinity.HasValue ? idAffinity.Value : sponsorIdDefault;

                if (!encontrado || !idAffinity.HasValue)
                {
                    LoggingHelper.LogWarning(_loggerEventGrid, "Compañía sin IdAffinity, usando valor por defecto",
                        (LogKeyIdCompania, idCompaniaVenta.ToString()),
                        ("SponsorIdDefault", sponsorIdDefault.ToString()));
                }

                return (idCompaniaVenta, sponsorId);
            }
            catch (Exception ex)
            {
                LoggingHelper.LogError(_loggerEventGrid,
                    "Error al obtener IdAffinity por compañía, usando valor por defecto",
                    ex,
                    (LogKeyIdCompania, idCompaniaVenta.ToString()),
                    ("SponsorIdDefault", sponsorIdDefault.ToString()));
                return (idCompaniaVenta, sponsorIdDefault);
            }
        });

        var resultadosAffinity = await Task.WhenAll(tareasObtenerAffinity);
        return resultadosAffinity.ToDictionary(r => r.Item1, r => r.Item2);
    }

    private static Guid? ResolverIdCompaniaParaUsuarios(Guid? idCompaniaUsuario, List<Guid> idsCompaniasUnicos)
    {
        if (idCompaniaUsuario.HasValue)
        {
            return idCompaniaUsuario;
        }

        var idCompaniaFallback = idsCompaniasUnicos.FirstOrDefault();
        return idCompaniaFallback != Guid.Empty ? idCompaniaFallback : null;
    }

    private async Task<Dictionary<Guid, (string? NombreCompleto, string? NumeroIdentificacion, string? Usuario)>> ObtenerVendedoresDictAsync(
        List<EntidadesVenta.Venta> ventas,
        Guid? idCompaniaParaUsuarios,
        Guid? idCompaniaUsuario,
        CancellationToken cancellationToken)
    {
        var idsVendedores = ventas
            .Where(v => v.IdVendedor != Guid.Empty)
            .Select(v => v.IdVendedor)
            .Distinct()
            .ToList();

        LoggingHelper.LogInfo(_loggerEventGrid, "Obteniendo información de vendedores",
            ("TotalVendedores", idsVendedores.Count.ToString()),
            ("IdCompaniaUsuario", idCompaniaUsuario?.ToString() ?? "null"),
            ("IdCompaniaParaUsuarios", idCompaniaParaUsuarios?.ToString() ?? "null"),
            ("IdsVendedores", string.Join(", ", idsVendedores.Take(5).Select(id => id.ToString()))));

        var vendedoresDict = await _serviciosExternos.Usuarios.ObtenerInformacionUsuariosAsync(
            idsVendedores, idCompaniaParaUsuarios, cancellationToken);

        LoggingHelper.LogInfo(_loggerEventGrid, "Información de vendedores obtenida",
            ("TotalVendedoresSolicitados", idsVendedores.Count.ToString()),
            ("TotalVendedoresObtenidos", vendedoresDict.Count.ToString()),
            ("VendedoresConNombre", vendedoresDict.Count(kvp => !string.IsNullOrWhiteSpace(kvp.Value.NombreCompleto)).ToString()));

        return vendedoresDict;
    }

    private async Task<Dictionary<long, (Dictionary<int, string> ProductosDict, Dictionary<int, string> GruposProductoDict, Dictionary<int, PlanCompletoInfo> PlanesCompletosDict)>> ObtenerCatalogosPorSponsorAsync(
        List<long> sponsorIdsUnicos,
        CancellationToken cancellationToken)
    {
        var tareasCatalogos = sponsorIdsUnicos.Select(async sponsorId =>
        {
            var catalogos = await ObtenerInformacionCatalogosAsync(sponsorId, cancellationToken);
            return (sponsorId, catalogos);
        });

        var resultadosCatalogos = await Task.WhenAll(tareasCatalogos);
        var catalogosPorSponsor = new Dictionary<long, (Dictionary<int, string>, Dictionary<int, string>, Dictionary<int, PlanCompletoInfo>)>();

        foreach (var (sponsorId, catalogos) in resultadosCatalogos)
        {
            catalogosPorSponsor[sponsorId] = catalogos;
            LoggingHelper.LogInfo(_loggerEventGrid, "Catálogos obtenidos para sponsor",
                ("SponsorId", sponsorId.ToString()),
                ("TotalPlanes", catalogos.PlanesCompletosDict.Count.ToString()),
                ("TotalProductos", catalogos.ProductosDict.Count.ToString()),
                ("TotalGruposProducto", catalogos.GruposProductoDict.Count.ToString()),
                ("IdsPlanes", string.Join(", ", catalogos.PlanesCompletosDict.Keys.Take(20).Select(k => k.ToString()))));
        }

        return catalogosPorSponsor;
    }

    private async Task<Dictionary<long, (Dictionary<Guid, string> NombresZonasDict, Dictionary<Guid, string> RutasZonasDict, Dictionary<Guid, string> NombresLugaresDict)>> ObtenerZonificacionPorSponsorAsync(
        List<EntidadesVenta.Venta> ventas,
        List<long> sponsorIdsUnicos,
        Dictionary<long, Guid> sponsorIdCompaniaDict,
        List<Guid> idsCompaniasUnicos,
        CancellationToken cancellationToken)
    {
        var tareasZonificacion = sponsorIdsUnicos.Select(async sponsorId =>
        {
            var idCompaniaParaZonificacion = sponsorIdCompaniaDict.TryGetValue(sponsorId, out var idCompania)
                ? idCompania
                : idsCompaniasUnicos.FirstOrDefault();
            var zonificacion = await ObtenerNombresZonificacionAsync(ventas, idCompaniaParaZonificacion, sponsorId, cancellationToken);
            return (sponsorId, zonificacion);
        });

        var resultadosZonificacion = await Task.WhenAll(tareasZonificacion);
        return resultadosZonificacion.ToDictionary(r => r.Item1, r => r.Item2);
    }

    /// <summary>
    /// Diccionarios vacíos por sponsor cuando se omite el enriquecimiento de zonificación (misma forma que <see cref="ObtenerZonificacionPorSponsorAsync"/>).
    /// </summary>
    private static Dictionary<long, (Dictionary<Guid, string> NombresZonasDict, Dictionary<Guid, string> RutasZonasDict, Dictionary<Guid, string> NombresLugaresDict)> CrearZonificacionVaciaPorSponsor(
        IEnumerable<long> sponsorIdsUnicos)
    {
        return sponsorIdsUnicos
            .Distinct()
            .ToDictionary(
                s => s,
                _ => (new Dictionary<Guid, string>(), new Dictionary<Guid, string>(), new Dictionary<Guid, string>()));
    }

    /// <summary>
    /// Proyecta cada venta a DTO usando catálogos, zonificación y resoluciones precargadas.
    /// </summary>
    private List<VentaConClienteDto> MapearVentasIndividuales(
        List<EntidadesVenta.Venta> ventas,
        ContextoMapeoVentasIndividuales contexto)
    {
        return ventas.Select(venta =>
        {
            var sponsorIdVenta = contexto.CompaniaSponsorDict[venta.IdCompania];
            var (productosDict, gruposProductoDict, planesCompletosDict) = contexto.CatalogosPorSponsor[sponsorIdVenta];
            var (nombresZonasDict, rutasZonasDict, nombresLugaresDict) = contexto.ZonificacionPorSponsor[sponsorIdVenta];

            var catalogosContext = new CatalogosContext(productosDict, gruposProductoDict, planesCompletosDict);
            var zonificacionContext = new ZonificacionContext(nombresZonasDict, rutasZonasDict, nombresLugaresDict);

            var resolucion = contexto.Resolucion;
            var (idCatTipoMetodoPago, tipoDeCuenta) = resolucion.TipoCuentaPorVenta.TryGetValue(venta.IdVentas, out var tc) ? tc : (null, null);
            var (idCatTipoVenta, tipoDeVenta) = ResolverTipoVenta(venta.IdCatTipoVenta, resolucion.TipoVentaPorIdCatalogo);
            // Estado solo desde EstadoAffinity (detalle directo + catálogo). Sin fallback a IdCatEstado.
            var estadoResueltoAffinity = ResolverEstado(venta.EstadoAffinity, resolucion.EstadoPorIdDetalleDirecto, resolucion.EstadoPorIdCatalogo, resolucion.EstadoPorCodigo, resolucion.EstadoPorIdValorPadre, resolucion.EstadoPorCodigoAffinity);
            var estado = estadoResueltoAffinity ?? venta.EstadoAffinity;

            var datosCatalogo = new DatosCatalogoVenta(
                idCatTipoMetodoPago, tipoDeCuenta, idCatTipoVenta, tipoDeVenta, estado);

            var datosCliente = contexto.DatosCliente;
            return MapearVentaIndividual(
                venta,
                new ContextoMapearVentaIndividual(
                    datosCliente.ClientesDict,
                    datosCliente.IntervinientesEmpresaDict,
                    contexto.VendedoresDict,
                    catalogosContext,
                    zonificacionContext,
                    datosCatalogo,
                    contexto.IncluirDetallePuntosSinFiltroAgencia,
                    contexto.ContextoDetallePuntos));
        }).ToList();
    }

    /// <summary>
    /// Obtiene IdCatTipoMetodoPago y descripción (Tipo de Cuenta) por venta, usando IdMetodosPago para merge con MetodosPago.
    /// </summary>
    private async Task<Dictionary<Guid, (string? IdCatTipoMetodoPago, string? TipoDeCuenta)>> ObtenerTipoCuentaPorVentaAsync(
        List<EntidadesVenta.Venta> ventas,
        CancellationToken cancellationToken)
    {
        var idsMetodosPago = ventas
            .Select(v => VentaMapperHelper.ParsearIdMetodosPago(v.IdMetodosPago))
            .Where(x => x != null && x.Count > 0)
            .SelectMany(x => x!)
            .Distinct()
            .ToList();

        if (idsMetodosPago.Count == 0)
        {
            return new Dictionary<Guid, (string?, string?)>();
        }

        var idCatPorIdMetodoPago = await _metodoPagoClienteRepositorio.ObtenerIdCatTipoMetodoPagoPorIdsAsync(
            idsMetodosPago,
            cancellationToken);

        var resultado = new Dictionary<Guid, (string? IdCatTipoMetodoPago, string? TipoDeCuenta)>();

        foreach (var venta in ventas)
        {
            var ids = VentaMapperHelper.ParsearIdMetodosPago(venta.IdMetodosPago);
            string? idCatTipoMetodoPago = null;
            var idPrimero = ids?.FirstOrDefault(id => idCatPorIdMetodoPago.ContainsKey(id));
            if (idPrimero is { } guidValor && idCatPorIdMetodoPago.TryGetValue(guidValor, out var idCat))
            {
                idCatTipoMetodoPago = idCat;
            }

            var tipoDeCuenta = !string.IsNullOrWhiteSpace(idCatTipoMetodoPago) && CatalogoTipoMetodoPago.TryGetValue(idCatTipoMetodoPago, out var desc)
                ? desc
                : null;

            resultado[venta.IdVentas] = (idCatTipoMetodoPago, tipoDeCuenta);
        }

        return resultado;
    }

    /// <summary>
    /// Obtiene el diccionario IdCatalogoDetalles (GUID) -> Descripción desde el catálogo tipo de venta.
    /// </summary>
    private async Task<IReadOnlyDictionary<Guid, string>> ObtenerDiccionarioTipoVentaAsync(
        CancellationToken cancellationToken)
    {
        var catalogo = await _serviciosExternos.Catalogos.ObtenerCatalogoCompletoAsync(
            CodigoCatalogoTipoVenta,
            cancellationToken);

        if (catalogo?.Variables == null || catalogo.Variables.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        return catalogo.Variables
            .Where(v => v.IdCatalogoDetalles.HasValue && v.EstaActiva)
            .ToDictionary(v => v.IdCatalogoDetalles!.Value, v => v.Descripcion);
    }

    /// <summary>
    /// Resuelve IdCatTipoVenta (GUID string) a (idCatTipoVenta, tipoDeVenta) usando el diccionario de catálogo.
    /// </summary>
    private static (string? IdCatTipoVenta, string? TipoDeVenta) ResolverTipoVenta(
        string? idCatTipoVenta,
        IReadOnlyDictionary<Guid, string> tipoVentaPorIdCatalogo)
    {
        if (string.IsNullOrWhiteSpace(idCatTipoVenta))
        {
            return (null, null);
        }

        if (!Guid.TryParse(idCatTipoVenta.Trim(), out var guid))
        {
            return (idCatTipoVenta.Trim(), null);
        }

        var descripcion = tipoVentaPorIdCatalogo.TryGetValue(guid, out var desc) ? desc : null;
        return (idCatTipoVenta.Trim(), descripcion);
    }

    /// <summary>
    /// Obtiene los diccionarios para resolver estado de venta desde el catálogo (por GUID, por código, por valor del padre y por CodigoAffinity).
    /// PorCodigoAffinity permite resolver el GUID de Affinity cuando no coincide con IdCatalogoDetalles en BD.
    /// </summary>
    private async Task<(IReadOnlyDictionary<Guid, string> PorIdCatalogo, IReadOnlyDictionary<string, string> PorCodigo, IReadOnlyDictionary<Guid, string> PorIdValorPadre, IReadOnlyDictionary<Guid, string> PorCodigoAffinity)> ObtenerDiccionariosEstadoVentaAsync(
        CancellationToken cancellationToken)
    {
        var catalogo = await _serviciosExternos.Catalogos.ObtenerCatalogoCompletoAsync(
            CodigoCatalogoEstadoVenta,
            cancellationToken);

        if (catalogo?.Variables == null || catalogo.Variables.Count == 0)
        {
            LoggingHelper.LogWarning(_loggerEventGrid,
                "Estado: catálogo ESTADO no disponible o sin variables; no se resolverá EstadoAffinity",
                ("CodigoCatalogo", CodigoCatalogoEstadoVenta),
                ("VariablesCount", (catalogo?.Variables?.Count ?? 0).ToString()));
            return (new Dictionary<Guid, string>(), new Dictionary<string, string>(), new Dictionary<Guid, string>(), new Dictionary<Guid, string>());
        }

        var porId = catalogo.Variables
            .Where(v => v.IdCatalogoDetalles.HasValue && v.EstaActiva)
            .ToDictionary(v => v.IdCatalogoDetalles!.Value, v => v.Descripcion);

        var porCodigo = catalogo.Variables
            .Where(v => v.EstaActiva && !string.IsNullOrWhiteSpace(v.CodigoVariable))
            .ToDictionary(v => v.CodigoVariable.Trim().ToUpperInvariant(), v => v.Descripcion, StringComparer.OrdinalIgnoreCase);

        var porIdValorPadre = new Dictionary<Guid, string>();
        var porCodigoAffinity = new Dictionary<Guid, string>();
        var variablesActivas = catalogo.Variables.Where(v => v.EstaActiva && v.IdCatalogoDetalles.HasValue).ToList();
        foreach (var v in variablesActivas.Where(v => v.IdCatalogoDetallePadre.HasValue))
        {
            var padre = variablesActivas.FirstOrDefault(p => p.IdCatalogoDetalles == v.IdCatalogoDetallePadre);
            if (padre != null && !string.IsNullOrEmpty(padre.Descripcion))
            {
                porIdValorPadre[v.IdCatalogoDetalles!.Value] = padre.Descripcion;
            }
        }
        foreach (var v in variablesActivas.Where(v => !string.IsNullOrWhiteSpace(v.CodigoAffinity) && Guid.TryParse(v.CodigoAffinity!.Trim(), out _)))
        {
            var guidAffinity = Guid.Parse(v.CodigoAffinity!.Trim());
            var descripcion = v.IdCatalogoDetallePadre.HasValue
                ? (variablesActivas.FirstOrDefault(p => p.IdCatalogoDetalles == v.IdCatalogoDetallePadre)?.Descripcion ?? v.Descripcion)
                : v.Descripcion;
            if (!string.IsNullOrEmpty(descripcion))
            {
                porCodigoAffinity[guidAffinity] = descripcion;
            }
        }

        var muestraPadre = string.Join("; ", porIdValorPadre.Take(5).Select(kv => $"{kv.Key:N}={kv.Value}"));
        var muestraAffinity = string.Join("; ", porCodigoAffinity.Take(5).Select(kv => $"{kv.Key:N}={kv.Value}"));
        LoggingHelper.LogInfo(_loggerEventGrid,
            "Estado: catálogo ESTADO cargado para resolución de EstadoAffinity",
            ("PorIdCatalogo", porId.Count.ToString()),
            ("PorCodigo", porCodigo.Count.ToString()),
            ("PorIdValorPadre", porIdValorPadre.Count.ToString()),
            ("PorCodigoAffinity", porCodigoAffinity.Count.ToString()),
            ("MuestraPorIdValorPadre", muestraPadre),
            ("MuestraPorCodigoAffinity", muestraAffinity));

        return (porId, porCodigo, porIdValorPadre, porCodigoAffinity);
    }

    /// <summary>
    /// Obtiene el diccionario EstadoAffinity (GUID) → Valor llamando al servicio de detalle dos veces por cada GUID:
    /// primera llamada con el GUID (EstadoAffinity), segunda con IdCatalogoDetallePadre si existe; el Valor mostrado es el del padre.
    /// </summary>
    private async Task<IReadOnlyDictionary<Guid, string>> ObtenerEstadoPorIdDetalleDirectoAsync(
        List<EntidadesVenta.Venta> ventas,
        CancellationToken cancellationToken)
    {
        var guidsUnicos = ventas
            .Select(v => v.EstadoAffinity)
            .Where(s => !string.IsNullOrWhiteSpace(s) && Guid.TryParse(s!.Trim(), out _))
            .Select(s => Guid.Parse(s!.Trim()))
            .Distinct()
            .ToList();

        if (guidsUnicos.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        var tareas = guidsUnicos.Select(async guid =>
        {
            var detalle = await _serviciosExternos.Catalogos.ObtenerDetalleCatalogoPorIdAsync(guid, cancellationToken);
            if (detalle == null)
            {
                return (guid, (string?)null);
            }

            string valorMostrar;
            if (detalle.Value.IdCatalogoDetallePadre is { } idPadre)
            {
                var padre = await _serviciosExternos.Catalogos.ObtenerDetalleCatalogoPorIdAsync(idPadre, cancellationToken);
                valorMostrar = padre?.Valor ?? detalle.Value.Valor;
            }
            else
            {
                valorMostrar = detalle.Value.Valor;
            }

            return (guid, string.IsNullOrEmpty(valorMostrar) ? null : valorMostrar);
        });

        var resultados = await Task.WhenAll(tareas);
        var dict = new Dictionary<Guid, string>();
        foreach (var (guid, valor) in resultados)
        {
            if (!string.IsNullOrEmpty(valor))
            {
                dict[guid] = valor!;
            }
        }

        return dict;
    }

    /// <summary>
    /// Resuelve IdCatEstado o EstadoAffinity (GUID o código) a descripción.
    /// Para GUID: primero detalle directo (dos llamadas), luego valor del padre en catálogo, IdCatalogoDetalles, CodigoAffinity.
    /// </summary>
    private static string? ResolverEstado(
        string? idCatEstado,
        IReadOnlyDictionary<Guid, string> estadoPorIdDetalleDirecto,
        IReadOnlyDictionary<Guid, string> estadoPorIdCatalogo,
        IReadOnlyDictionary<string, string> estadoPorCodigo,
        IReadOnlyDictionary<Guid, string> estadoPorIdValorPadre,
        IReadOnlyDictionary<Guid, string> estadoPorCodigoAffinity)
    {
        if (string.IsNullOrWhiteSpace(idCatEstado))
        {
            return null;
        }

        var valor = idCatEstado.Trim();

        if (Guid.TryParse(valor, out var guid))
        {
            if (estadoPorIdDetalleDirecto.TryGetValue(guid, out var descDetalleDirecto))
            {
                return descDetalleDirecto;
            }

            if (estadoPorIdValorPadre.TryGetValue(guid, out var descPadre))
            {
                return descPadre;
            }

            if (estadoPorIdCatalogo.TryGetValue(guid, out var descPorGuid))
            {
                return descPorGuid;
            }

            if (estadoPorCodigoAffinity.TryGetValue(guid, out var descPorAffinity))
            {
                return descPorAffinity;
            }
        }

        var codigoUpper = valor.ToUpperInvariant();
        if (estadoPorCodigo.TryGetValue(codigoUpper, out var descPorCodigo))
        {
            return descPorCodigo;
        }

        return CatalogoEstadoVentaFallback.TryGetValue(valor, out var fallback) ? fallback : null;
    }

    /// <summary>
    /// Obtiene el diccionario IdIntervinienteEmpresa -> RazonSocial para ventas con empresa como contratante.
    /// </summary>
    private async Task<Dictionary<Guid, string>> ObtenerIntervinientesEmpresaAsync(
        List<EntidadesVenta.Venta> ventas,
        CancellationToken cancellationToken)
    {
        var idsIntervinienteEmpresa = ventas
            .Where(v => v.IdIntervinienteEmpresa.HasValue && v.IdIntervinienteEmpresa.Value != Guid.Empty)
            .Select(v => v.IdIntervinienteEmpresa!.Value)
            .Distinct()
            .ToList();

        if (idsIntervinienteEmpresa.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        var intervinientes = await _intervinienteRepositorio.ObtenerPorIdsAsync(idsIntervinienteEmpresa, cancellationToken);
        return intervinientes
            .Where(i => !string.IsNullOrWhiteSpace(i.RazonSocial))
            .ToDictionary(i => i.IdIntervinientes, i => i.RazonSocial!.Trim());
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
        var planesCompletosDict = await _serviciosExternos.Catalogos.ObtenerPlanesCompletosAsync(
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
    /// Obtiene los nombres de zonas, rutas de jerarquía y lugares desde catálogos o servicio de usuarios mediante gRPC usando el sponsorId
    /// </summary>
    private async Task<(Dictionary<Guid, string> NombresZonasDict, Dictionary<Guid, string> RutasZonasDict, Dictionary<Guid, string> NombresLugaresDict)> ObtenerNombresZonificacionAsync(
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

        var (nombresZonasDictCatalogo, nombresLugaresDictCatalogo) = await _serviciosExternos.Catalogos.ObtenerNombresZonificacionAsync(
            idsZonas,
            idsLugares,
            sponsorId,
            cancellationToken);

        Dictionary<Guid, string> nombresZonasDict;
        var rutasZonasDict = new Dictionary<Guid, string>();

        if (nombresZonasDictCatalogo.Count > 0)
        {
            nombresZonasDict = nombresZonasDictCatalogo;
        }
        else
        {
            LoggingHelper.LogWarning(_loggerEventGrid, "Catálogos no devolvió zonas, usando servicio de usuarios como fallback",
                ("SponsorId", sponsorId.ToString()),
                ("TotalZonas", idsZonas.Count.ToString()));
            var zonasConRuta = await _serviciosExternos.Usuarios.ObtenerZonasConRutaAsync(idsZonas, idCompania, cancellationToken)
                ?? new Dictionary<Guid, (string? Nombre, string? RutaJerarquia)>();
            nombresZonasDict = zonasConRuta.ToDictionary(kvp => kvp.Key, kvp => kvp.Value.Nombre ?? string.Empty);
            foreach (var kvp in zonasConRuta.Where(k => !string.IsNullOrWhiteSpace(k.Value.RutaJerarquia)))
            {
                rutasZonasDict[kvp.Key] = kvp.Value.RutaJerarquia!;
            }
        }

        // Siempre obtener la ruta de jerarquía desde Usuarios (el catálogo no la expone) para que zonificacion llegue en la respuesta
        if (idsZonas.Count > 0)
        {
            var zonasConRuta = await _serviciosExternos.Usuarios.ObtenerZonasConRutaAsync(idsZonas, idCompania, cancellationToken)
                ?? new Dictionary<Guid, (string? Nombre, string? RutaJerarquia)>();
            foreach (var kvp in zonasConRuta.Where(k => !string.IsNullOrWhiteSpace(k.Value.RutaJerarquia)))
            {
                rutasZonasDict[kvp.Key] = kvp.Value.RutaJerarquia!;
            }
        }

        Dictionary<Guid, string> nombresLugaresDict;
        if (nombresLugaresDictCatalogo.Count > 0)
        {
            nombresLugaresDict = nombresLugaresDictCatalogo;
        }
        else
        {
            LoggingHelper.LogWarning(_loggerEventGrid, "Catálogos no devolvió lugares, usando servicio de usuarios como fallback",
                ("SponsorId", sponsorId.ToString()),
                ("TotalLugares", idsLugares.Count.ToString()));
            nombresLugaresDict = await _serviciosExternos.Usuarios.ObtenerNombresLugaresAsync(idsLugares, idCompania, cancellationToken)
                ?? new Dictionary<Guid, string>();
        }

        return (nombresZonasDict, rutasZonasDict, nombresLugaresDict);
    }

    /// <summary>
    /// Contexto de catálogos para mapeo de ventas
    /// </summary>
    private sealed record CatalogosContext(
        Dictionary<int, string> ProductosDict,
        Dictionary<int, string> GruposProductoDict,
        Dictionary<int, PlanCompletoInfo> PlanesCompletosDict);

    /// <summary>
    /// Contexto de zonificación para mapeo de ventas (nombres de zona, ruta de jerarquía y nombres de lugar)
    /// </summary>
    private sealed record ZonificacionContext(
        Dictionary<Guid, string> NombresZonasDict,
        Dictionary<Guid, string> RutasZonasDict,
        Dictionary<Guid, string> NombresLugaresDict);

    /// <summary>
    /// Datos de catálogos resueltos para una venta (tipo método pago, tipo venta, estado).
    /// </summary>
    private sealed record DatosCatalogoVenta(
        string? IdCatTipoMetodoPago,
        string? TipoDeCuenta,
        string? IdCatTipoVenta,
        string? TipoDeVenta,
        string? Estado);

    /// <summary>
    /// Agrupa los diccionarios de clientes e intervinientes usados durante el mapeo de ventas.
    /// </summary>
    private sealed record DatosClienteMapeo(
        Dictionary<Guid, EntidadesCliente.Cliente> ClientesDict,
        Dictionary<Guid, string> IntervinientesEmpresaDict);

    /// <summary>
    /// Agrupa los diccionarios de resolución de catálogos usados durante el mapeo de ventas.
    /// </summary>
    private sealed record DiccionariosResolucion(
        Dictionary<Guid, (string? IdCatTipoMetodoPago, string? TipoDeCuenta)> TipoCuentaPorVenta,
        IReadOnlyDictionary<Guid, string> TipoVentaPorIdCatalogo,
        IReadOnlyDictionary<Guid, string> EstadoPorIdCatalogo,
        IReadOnlyDictionary<string, string> EstadoPorCodigo,
        IReadOnlyDictionary<Guid, string> EstadoPorIdValorPadre,
        IReadOnlyDictionary<Guid, string> EstadoPorCodigoAffinity,
        IReadOnlyDictionary<Guid, string> EstadoPorIdDetalleDirecto);

    /// <summary>
    /// Agrupa diccionarios y banderas para <see cref="MapearVentasIndividuales"/> (límite de parámetros por método).
    /// </summary>
    private sealed record ContextoMapeoVentasIndividuales(
        Dictionary<Guid, long> CompaniaSponsorDict,
        Dictionary<long, (Dictionary<int, string> ProductosDict, Dictionary<int, string> GruposProductoDict, Dictionary<int, PlanCompletoInfo> PlanesCompletosDict)> CatalogosPorSponsor,
        Dictionary<long, (Dictionary<Guid, string> NombresZonasDict, Dictionary<Guid, string> RutasZonasDict, Dictionary<Guid, string> NombresLugaresDict)> ZonificacionPorSponsor,
        DatosClienteMapeo DatosCliente,
        Dictionary<Guid, (string? NombreCompleto, string? NumeroIdentificacion, string? Usuario)> VendedoresDict,
        DiccionariosResolucion Resolucion,
        bool IncluirDetallePuntosSinFiltroAgencia,
        DetallePuntosVentasRealizadasContext? ContextoDetallePuntos);

    /// <summary>
    /// Agrupa diccionarios y contextos para <see cref="MapearVentaIndividual"/> (límite de parámetros por método).
    /// </summary>
    private sealed record ContextoMapearVentaIndividual(
        Dictionary<Guid, EntidadesCliente.Cliente> ClientesDict,
        Dictionary<Guid, string> IntervinientesEmpresaDict,
        Dictionary<Guid, (string? NombreCompleto, string? NumeroIdentificacion, string? Usuario)> VendedoresDict,
        CatalogosContext CatalogosContext,
        ZonificacionContext ZonificacionContext,
        DatosCatalogoVenta DatosCatalogo,
        bool IncluirDetallePuntosSinFiltroAgencia,
        DetallePuntosVentasRealizadasContext? ContextoDetallePuntos);

    /// <summary>
    /// Mapea una venta individual agregando información de clientes, vendedores, catálogos, zonas y lugares.
    /// </summary>
    private VentaConClienteDto MapearVentaIndividual(
        EntidadesVenta.Venta venta,
        ContextoMapearVentaIndividual ctx)
    {
        var cliente = ctx.ClientesDict.GetValueOrDefault(venta.IdClienteTipoTitular);
        var nombreCliente = ObtenerNombreCliente(cliente);
        var numeroIdentificacionCliente = cliente?.Interviniente?.NumeroIdentificacion;

        var catalogosContext = ctx.CatalogosContext;
        var nombreProducto = MappingHelper.ObtenerNombreProducto(venta.IdProducto, catalogosContext.ProductosDict);
        var nombreGrupoProducto = MappingHelper.ObtenerNombreGrupoProducto(venta.IdGrupoProducto, catalogosContext.GruposProductoDict);
        var nombrePlan = MappingHelper.ObtenerNombrePlan(venta.IdPlan, catalogosContext.PlanesCompletosDict);
        
        // Fallback: Si no se encontró el nombre del plan en el catálogo, usar el ID del plan
        // Esto asegura que siempre se muestre algo en lugar de dejar el campo vacío
        var nombrePlanFinal = !string.IsNullOrWhiteSpace(nombrePlan) 
            ? nombrePlan 
            : $"Plan {venta.IdPlan}";
        
        // Logging para diagnosticar planes no encontrados
        if (string.IsNullOrWhiteSpace(nombrePlan))
        {
            LoggingHelper.LogWarning(_loggerEventGrid, 
                "Plan no encontrado en catálogo, usando fallback",
                ("IdVenta", venta.IdVentas.ToString()),
                ("IdPlan", venta.IdPlan.ToString()),
                ("TotalPlanesEnCatalogo", catalogosContext.PlanesCompletosDict.Count.ToString()),
                ("IdsPlanesDisponibles", string.Join(", ", catalogosContext.PlanesCompletosDict.Keys.Take(10).Select(k => k.ToString()))));
        }
        
        var zonificacionContext = ctx.ZonificacionContext;
        var nombreZona = MappingHelper.ObtenerNombreZona(venta.IdJerarquiaZona, zonificacionContext.NombresZonasDict);
        var nombreLugar = MappingHelper.ObtenerNombreLugar(venta.IdLugar, zonificacionContext.NombresLugaresDict);
        var jerarquiaZonificacion = zonificacionContext.RutasZonasDict.TryGetValue(venta.IdJerarquiaZona, out var ruta) ? ruta : null;

        // Obtener información del vendedor desde el diccionario (resuelto vía gRPC de Usuarios)
        var infoVendedor = ctx.VendedoresDict.GetValueOrDefault(venta.IdVendedor);
        var nombreVendedorFinal = infoVendedor.Item1;
        var numeroIdentificacionVendedor = infoVendedor.Item2;
        var usuarioVendedor = infoVendedor.Item3;

        // Crear objeto completo del cliente (RazonSocial para persona jurídica / datos-contratante-juridico-persona)
        var razonSocialCliente = cliente?.Interviniente?.RazonSocial;
        var clienteDto = cliente != null
            ? new ClienteVentaDto(
                IdCliente: venta.IdClienteTipoTitular,
                NombreCliente: nombreCliente,
                RazonSocial: razonSocialCliente,
                NumeroIdentificacion: numeroIdentificacionCliente)
            : null;

        // Crear objeto completo del vendedor con información del servicio de usuarios (nombre, identificación, usuario/correo)
        var vendedorDto = venta.IdVendedor != Guid.Empty
            ? new VendedorVentaDto(
                IdVendedor: venta.IdVendedor,
                NombreVendedor: nombreVendedorFinal,
                NumeroIdentificacion: numeroIdentificacionVendedor,
                Usuario: usuarioVendedor)
            : null;

        // Crear objeto completo del lugar con nombre y jerarquía de zonificación
        // Siempre crear el objeto si IdLugar no es Empty, incluso si no hay nombre disponible
        var lugarDto = venta.IdLugar != Guid.Empty
            ? new LugarVentaDto(
                IdLugar: venta.IdLugar,
                NombreLugar: nombreLugar,
                IdJerarquiaZona: venta.IdJerarquiaZona,
                NombreJerarquiaZona: nombreZona,
                JerarquiaZonificacion: jerarquiaZonificacion)
            : null;

        // Objeto zonificación (parámetro específico para el front: jerarquía por zona)
        var zonificacionDto = venta.IdJerarquiaZona != Guid.Empty
            ? new ZonificacionVentaDto(
                IdJerarquiaZona: venta.IdJerarquiaZona,
                NombreJerarquiaZona: nombreZona,
                JerarquiaZonificacion: jerarquiaZonificacion)
            : null;

        // Convertir DateTime.MinValue (NULL en BD) a null para el DTO nullable
        var fechaCreacion = venta.FechaCreacion != DateTime.MinValue && venta.FechaCreacion != default(DateTime)
            ? venta.FechaCreacion
            : null as DateTime?;

        // Razón social de la empresa contratante cuando IdIntervinienteEmpresa está presente (ventas empresariales)
        var razonSocialEmpresaContratante = venta.IdIntervinienteEmpresa.HasValue && venta.IdIntervinienteEmpresa.Value != Guid.Empty
            && ctx.IntervinientesEmpresaDict.TryGetValue(venta.IdIntervinienteEmpresa.Value, out var rsEmpresa)
            ? rsEmpresa
            : null;

        var datosCatalogo = ctx.DatosCatalogo;
        var detallePuntos = ConstruirDetallePuntosVentaSinFiltroAgencia(
            venta,
            ctx.IncluirDetallePuntosSinFiltroAgencia,
            ctx.ContextoDetallePuntos);

        return new VentaConClienteDto(
            IdVentas: venta.IdVentas,
            IdProducto: venta.IdProducto,
            NombreProducto: nombreProducto,
            FechaVenta: venta.FechaVenta,
            FechaCreacion: fechaCreacion,
            IdGrupoProducto: venta.IdGrupoProducto,
            NombreGrupoProducto: nombreGrupoProducto,
            IdPlan: venta.IdPlan,
            NombrePlan: nombrePlanFinal,
            IdVendedor: venta.IdVendedor,
            NombreVendedor: nombreVendedorFinal,
            Vendedor: vendedorDto,
            IdCliente: venta.IdClienteTipoTitular,
            NombreCliente: nombreCliente,
            Cliente: clienteDto,
            IdCatEstado: venta.IdCatEstado,
            Estado: datosCatalogo.Estado,
            IdCatTipoMetodoPago: datosCatalogo.IdCatTipoMetodoPago,
            TipoDeCuenta: datosCatalogo.TipoDeCuenta,
            IdCatTipoVenta: datosCatalogo.IdCatTipoVenta,
            TipoDeVenta: datosCatalogo.TipoDeVenta,
            MontoPago: venta.Monto,
            IdJerarquiaZona: venta.IdJerarquiaZona,
            NombreJerarquiaZona: nombreZona,
            JerarquiaZonificacion: jerarquiaZonificacion,
            Zonificacion: zonificacionDto,
            IdLugar: venta.IdLugar,
            NombreLugar: nombreLugar,
            Lugar: lugarDto,
            Sucursal: nombreLugar, // Alias de NombreLugar para compatibilidad con el frontend
            NumeroCertificado: null,
            CantidadDocumentos: 0,
            Escaneado: string.Empty,
            RazonSocialEmpresaContratante: razonSocialEmpresaContratante,
            NumeroPoliza: venta.NumeroPoliza,
            FechaCancelacion: venta.FechaCancelacion,
            DetallePuntos: detallePuntos);
    }

    /// <summary>
    /// Indica si la consulta no restringe por agencia (<c>IdLugar</c> / <c>IdsLugares</c> en el request).
    /// </summary>
    private static bool ConsultaSinFiltroAgencia(ConsultarVentasRequest request)
    {
        if (request.IdLugar.HasValue && request.IdLugar.Value != Guid.Empty)
        {
            return false;
        }

        if (request.IdsLugares != null)
        {
            foreach (var idLugar in request.IdsLugares)
            {
                if (idLugar != Guid.Empty)
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>
    /// Flujo 1: detalle de puntos por venta cuando no hay filtro de agencia.
    /// Alineado a CUB primera cuota, parametrización <c>IncentivosPorAgencia</c> y documentos digitalizados.
    /// </summary>
    private static VentaRealizadaPuntosDto? ConstruirDetallePuntosVentaSinFiltroAgencia(
        EntidadesVenta.Venta venta,
        bool incluir,
        DetallePuntosVentasRealizadasContext? contexto)
    {
        ArgumentNullException.ThrowIfNull(venta);
        if (!incluir)
        {
            return null;
        }

        if (contexto == null)
        {
            return new VentaRealizadaPuntosDto(0, 0, 0, 0, 0);
        }

        if (!venta.Activo
            || !VentaConsultaHelper.EsEstadoCompletado(venta.IdCatEstado)
            || !venta.IdContratoAffinity.HasValue
            || venta.IdContratoAffinity.Value <= 0
            || !venta.FechaVenta.HasValue)
        {
            return new VentaRealizadaPuntosDto(0, 0, 0, 0, 0);
        }

        if (!contexto.ParametrosPorCompania.TryGetValue(venta.IdCompania, out var paramComp))
        {
            paramComp = ParametrosPuntosVentaRealizada.Vacio;
        }

        var puntosUnitarios = ObtenerPuntosUnitariosPlan(venta, paramComp);
        var fv = venta.FechaVenta.Value;
        var ventaEnPeriodo = fv >= contexto.FechaInicio && fv < contexto.FechaFinExclusivo;
        var ventaAntesPeriodo = fv < contexto.FechaInicio;

        contexto.CubPorContrato.TryGetValue(venta.IdContratoAffinity.Value, out var cub);
        var enUniversoCub = cub != null && (cub.ExisteFilaPrincipal || cub.ExisteFilaInt);
        var tienePagoRegistrado = cub != null
            && (cub.MaxCmpFechaPagadaPrincipal.HasValue || cub.ExisteFilaInt);
        var fechaPago = ObtenerFechaPagoPrimeraCuotaEfectiva(cub);

        var pagoEnPeriodo = fechaPago.HasValue
            && fechaPago.Value >= contexto.FechaInicio
            && fechaPago.Value < contexto.FechaFinExclusivo;

        decimal pv = 0, pnc = 0, pc = 0, pcma = 0;

        if (ventaAntesPeriodo && tienePagoRegistrado && pagoEnPeriodo)
        {
            pcma = puntosUnitarios;
        }
        else if (ventaEnPeriodo && tienePagoRegistrado && pagoEnPeriodo)
        {
            pc = puntosUnitarios;
        }
        else if (ventaEnPeriodo && enUniversoCub && tienePagoRegistrado && !pagoEnPeriodo)
        {
            pv = puntosUnitarios;
        }
        else if (ventaEnPeriodo && !tienePagoRegistrado)
        {
            pnc = puntosUnitarios;
        }

        var hayMetricaPerimetro = pv + pnc + pc + pcma > 0;
        var digitalizada = contexto.IdsVentasDigitalizadas.Contains(venta.IdVentas);
        var pnd = hayMetricaPerimetro && !digitalizada ? puntosUnitarios : 0;

        return new VentaRealizadaPuntosDto(pv, pnc, pc, pcma, pnd);
    }

    private static DateTime? ObtenerFechaPagoPrimeraCuotaEfectiva(PrimeraCuotaPorContratoAffinityLectura? cub)
    {
        if (cub == null)
        {
            return null;
        }

        DateTime? max = null;
        if (cub.MaxCmpFechaPagadaPrincipal.HasValue)
        {
            max = cub.MaxCmpFechaPagadaPrincipal.Value;
        }

        if (cub.ExisteFilaInt && cub.MaxCmpFechaPagadaInt.HasValue)
        {
            max = max.HasValue
                ? (max.Value >= cub.MaxCmpFechaPagadaInt.Value ? max : cub.MaxCmpFechaPagadaInt)
                : cub.MaxCmpFechaPagadaInt;
        }

        return max;
    }

    private static decimal ObtenerPuntosUnitariosPlan(
        EntidadesVenta.Venta venta,
        ParametrosPuntosVentaRealizada param)
    {
        var esUpgrade = venta.IdVentasPadre.HasValue && venta.IdVentasPadre.Value != Guid.Empty;
        var defectoNueva = param.MetaPuntosNivel1 ?? 1m;
        var defectoUpgrade = param.MetaPuntosNivel1 ?? defectoNueva;
        if (esUpgrade)
        {
            return param.PuntosUpgrade.TryGetValue(venta.IdPlan, out var pu) ? pu : defectoUpgrade;
        }

        return param.PuntosVentaNueva.TryGetValue(venta.IdPlan, out var pv) ? pv : defectoNueva;
    }

    private static (DateTime FechaInicio, DateTime FechaFinExclusivo)? ResolverPeriodoFechaVentaExclusivo(
        ConsultarVentasRequest request)
    {
        if (request.FechaVentaDesde.HasValue && request.FechaVentaHasta.HasValue)
        {
            var inicio = request.FechaVentaDesde.Value.Date;
            var finExcl = request.FechaVentaHasta.Value.Date.AddDays(1);
            if (finExcl <= inicio)
            {
                return null;
            }

            return (inicio, finExcl);
        }

        if (request.FechaVentaDesde.HasValue)
        {
            var inicio = request.FechaVentaDesde.Value.Date;
            return (inicio, inicio.AddMonths(1));
        }

        if (request.FechaVentaHasta.HasValue)
        {
            var d = request.FechaVentaHasta.Value.Date;
            var inicioMes = new DateTime(d.Year, d.Month, 1);
            var finExcl = d.AddDays(1);
            if (finExcl <= inicioMes)
            {
                return null;
            }

            return (inicioMes, finExcl);
        }

        return null;
    }

    private async Task<DetallePuntosVentasRealizadasContext> ConstruirContextoDetallePuntosSinFiltroAgenciaAsync(
        List<EntidadesVenta.Venta> ventas,
        DateTime fechaInicio,
        DateTime fechaFinExclusivo,
        CancellationToken cancellationToken)
    {
        var idsContrato = ventas
            .Where(v => v.IdContratoAffinity.HasValue && v.IdContratoAffinity.Value > 0)
            .Select(v => v.IdContratoAffinity!.Value)
            .Distinct()
            .ToList();
        var idsVentasLista = ventas.Select(v => v.IdVentas).ToList();
        var fechaVigencia = DateOnly.FromDateTime(fechaInicio);
        var idsCompanias = ventas.Select(v => v.IdCompania).Distinct().ToList();

        var tCub = _ventaRepositorio.ObtenerPrimeraCuotaPorContratosAffinityAsync(idsContrato, cancellationToken);
        var tDig = _ventaRepositorio.ObtenerIdsVentasConCodigoDigitalizacionAsync(idsVentasLista, cancellationToken);

        var tareasParams = idsCompanias.Select(idComp =>
            ObtenerParametrosPuntosPorCompaniaAsync(idComp, fechaVigencia, cancellationToken));
        var parametrosArr = await Task.WhenAll(tareasParams).ConfigureAwait(false);
        var parametrosPorCompania = new Dictionary<Guid, ParametrosPuntosVentaRealizada>();
        for (var i = 0; i < idsCompanias.Count; i++)
        {
            parametrosPorCompania[idsCompanias[i]] = parametrosArr[i];
        }

        var cub = await tCub.ConfigureAwait(false);
        var dig = await tDig.ConfigureAwait(false);

        return new DetallePuntosVentasRealizadasContext(
            fechaInicio,
            fechaFinExclusivo,
            parametrosPorCompania,
            cub,
            dig);
    }

    private async Task<ParametrosPuntosVentaRealizada> ObtenerParametrosPuntosPorCompaniaAsync(
        Guid idCompania,
        DateOnly fechaVigencia,
        CancellationToken cancellationToken)
    {
        var lista = await _parametrizacionIncentivoRepositorio
            .ObtenerParametrosPorCodigoIncentivoAsync(
                IncentivosPorAgenciaParametrizacionConstantes.CodigoIncentivo,
                idCompania,
                fechaVigencia,
                cancellationToken)
            .ConfigureAwait(false);

        return CrearParametrosPuntosDesdeLista(lista);
    }

    private static ParametrosPuntosVentaRealizada CrearParametrosPuntosDesdeLista(IReadOnlyList<ParametroIncentivoDto> parametros)
    {
        var (vn, up) = IncentivoParametrosPlanDesdeListaHelper.ConstruirMapasPuntosPorPlanDesdeParametros(parametros);
        var hayMeta = IncentivoParametrosPlanDesdeListaHelper.IntentarObtenerDecimalParametroPresupuesto(
            parametros,
            IncentivosPorAgenciaParametrizacionConstantes.ParametroMetaPuntosGerenteNivel1,
            out var meta);
        return new ParametrosPuntosVentaRealizada(vn, up, hayMeta ? meta : null);
    }

    /// <summary>
    /// Contexto precargado para <see cref="ConstruirDetallePuntosVentaSinFiltroAgencia"/> (un lote de ventas, sin N+1).
    /// </summary>
    private sealed record DetallePuntosVentasRealizadasContext(
        DateTime FechaInicio,
        DateTime FechaFinExclusivo,
        Dictionary<Guid, ParametrosPuntosVentaRealizada> ParametrosPorCompania,
        IReadOnlyDictionary<long, PrimeraCuotaPorContratoAffinityLectura> CubPorContrato,
        HashSet<Guid> IdsVentasDigitalizadas);

    private sealed class ParametrosPuntosVentaRealizada
    {
        public static readonly ParametrosPuntosVentaRealizada Vacio = new(
            new Dictionary<int, decimal>(),
            new Dictionary<int, decimal>(),
            null);

        public ParametrosPuntosVentaRealizada(
            Dictionary<int, decimal> puntosVentaNueva,
            Dictionary<int, decimal> puntosUpgrade,
            decimal? metaPuntosNivel1)
        {
            PuntosVentaNueva = puntosVentaNueva;
            PuntosUpgrade = puntosUpgrade;
            MetaPuntosNivel1 = metaPuntosNivel1;
        }

        public Dictionary<int, decimal> PuntosVentaNueva { get; }

        public Dictionary<int, decimal> PuntosUpgrade { get; }

        public decimal? MetaPuntosNivel1 { get; }
    }

    /// <summary>
    /// Obtiene el nombre del cliente desde el interviniente.
    /// Cuando es empresa (RazonSocial con valor), siempre usa la razón social y no el nombre/apellido.
    /// Para persona natural (sin RazonSocial), usa Nombres + Apellidos.
    /// </summary>
    private static string? ObtenerNombreCliente(EntidadesCliente.Cliente? cliente)
    {
        if (cliente?.Interviniente == null)
        {
            return null;
        }

        var interviniente = cliente.Interviniente;

        // Si es empresa (RazonSocial tiene valor), siempre usar la razón social
        if (!string.IsNullOrWhiteSpace(interviniente.RazonSocial))
        {
            return interviniente.RazonSocial.Trim();
        }

        // Persona natural: usar nombres y apellidos (excluyendo literales "Sin nombre"/"Sin apellido")
        var nombres = interviniente.Nombres?.Trim();
        var apellidos = interviniente.Apellidos?.Trim();
        var nombresSinDefinir = string.IsNullOrWhiteSpace(nombres) || nombres.Equals("Sin nombre", StringComparison.OrdinalIgnoreCase);
        var apellidosSinDefinir = string.IsNullOrWhiteSpace(apellidos) || apellidos.Equals("Sin apellido", StringComparison.OrdinalIgnoreCase);

        if (!nombresSinDefinir || !apellidosSinDefinir)
        {
            var nombreCompleto = $"{interviniente.Nombres} {interviniente.Apellidos}".Trim();
            if (!string.IsNullOrWhiteSpace(nombreCompleto))
            {
                return nombreCompleto;
            }
        }

        return null;
    }
}
