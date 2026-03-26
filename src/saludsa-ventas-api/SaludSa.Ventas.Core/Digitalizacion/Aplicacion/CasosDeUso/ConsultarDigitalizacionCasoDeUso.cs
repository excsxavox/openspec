using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Puertos;

namespace SaludSa.Ventas.Core.Digitalizacion.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que orquesta la consulta de ventas para digitalización.
/// Responsabilidades: (1) Buscar IDs de clientes por identificación del titular (intervinientes + clientes).
/// (2) Resolver zonificación (zona/region/lugar), grupos/productos/planes y estados contra catálogos.
/// (3) Construir <see cref="ParametrosConsultaDigitalizacion"/> y llamar a <see cref="IConsultarVentasConClienteCasoDeUso"/>.
/// (4) Enriquecer cada venta con NumeroCertificado y CantidadDocumentos usando <see cref="IDocumentoRepositorio"/>.
/// Toda esta lógica se movió desde el controlador (API) para respetar arquitectura hexagonal.
/// </summary>
public class ConsultarDigitalizacionCasoDeUso : IConsultarDigitalizacionCasoDeUso
{
    private const string ClaveLogNumeroIdentificacion = "NumeroIdentificacion";
    private const string ClaveLogCantidadIntervinientes = "CantidadIntervinientes";
    private const string ClaveLogCantidadClientes = "CantidadClientes";
    private const string EstadoDefault = "-";
    private const string EstadoContrato = "ESTADOS_CONTRATO";
    private const string EstadoContratoResumido = "ESTADOS_CONTRATO_RESUMIDO";

    private readonly IConsultarVentasConClienteCasoDeUso _consultarVentasConClienteCasoDeUso;
    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IDocumentoRepositorio _documentoRepositorio;
    private readonly IConversionCodigosAffinityServicio _conversionCodigosAffinityServicio;
    private readonly IServicioUsuarios _servicioUsuarios;
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly IServicioEstadoContratoResumido _servicioEstadoContratoResumido;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el caso de uso con los puertos de salida necesarios (repositorios, servicios de catálogo, caso de uso de ventas).
    /// </summary>
    /// <param name="consultarVentasConClienteCasoDeUso">Puerto para consultar ventas con información de cliente</param>
    /// <param name="intervinienteRepositorio">Repositorio de intervinientes (búsqueda por número de identificación)</param>
    /// <param name="clienteRepositorio">Repositorio de clientes (por interviniente)</param>
    /// <param name="documentoRepositorio">Repositorio de documentos (enriquecimiento por venta)</param>
    /// <param name="conversionCodigosAffinityServicio">Servicio para resolver códigos Affinity / GUIDs a IDs numéricos (grupos, productos, planes)</param>
    /// <param name="servicioUsuarios">Servicio para llamar gRPC Usuarios (expandir lugares con hijos → IdsLugares para filtro por lugar)</param>
    /// <param name="servicioCatalogos">Servicio de catálogos (expandir IDs ESTADOS_CONTRATO_RESUMIDO a IDs ESTADOS_CONTRATO vía gRPC)</param>
    /// <param name="servicioEstadoContratoResumido">Servicio para resolver IdCatEstado de venta a descripción ESTADOS_CONTRATO_RESUMIDO</param>
    /// <param name="loggerEventGrid">Logger para eventos e errores</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "S107:Methods should not have too many parameters", Justification = "Dependencias del caso de uso; Necesario para la funcionalidad.")]
    public ConsultarDigitalizacionCasoDeUso(
        IConsultarVentasConClienteCasoDeUso consultarVentasConClienteCasoDeUso,
        IIntervinienteRepositorio intervinienteRepositorio,
        IClienteRepositorio clienteRepositorio,
        IDocumentoRepositorio documentoRepositorio,
        IConversionCodigosAffinityServicio conversionCodigosAffinityServicio,
        IServicioUsuarios servicioUsuarios,
        IServicioCatalogos servicioCatalogos,
        IServicioEstadoContratoResumido servicioEstadoContratoResumido,
        ILoggerPort loggerEventGrid)
    {
        _consultarVentasConClienteCasoDeUso = consultarVentasConClienteCasoDeUso ?? throw new ArgumentNullException(nameof(consultarVentasConClienteCasoDeUso));
        _intervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _documentoRepositorio = documentoRepositorio ?? throw new ArgumentNullException(nameof(documentoRepositorio));
        _conversionCodigosAffinityServicio = conversionCodigosAffinityServicio ?? throw new ArgumentNullException(nameof(conversionCodigosAffinityServicio));
        _servicioUsuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _servicioEstadoContratoResumido = servicioEstadoContratoResumido ?? throw new ArgumentNullException(nameof(servicioEstadoContratoResumido));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">Cuando no se resuelve ningún estado desde el catálogo para los códigos enviados</exception>
    public async Task<RespuestaConsultaRepositorio<VentaConClienteDto>> EjecutarAsync(
        ConsultarDigitalizacionSolicitud solicitud,
        Guid? idCompania,
        int? pagina,
        int? tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        var idsClientes = await ResolverIdsClientesAsync(solicitud.IdentificacionTitular, cancellationToken);
        if (idsClientes?.Count == 0)
            return RespuestaVacia(pagina, tamanoPagina);
        var idLugares = ExtraerIdsLugares(solicitud);

        var (idsVendedores, idLugar, idsLugares, respuestaVacia) = await ResolverVendedoresYLugarAsync(
            solicitud, idCompania, idLugares, cancellationToken);
        if (respuestaVacia)
        {
            if (pagina.HasValue && tamanoPagina.HasValue)
                return RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(new List<VentaConClienteDto>(), 0, pagina.Value, tamanoPagina.Value);
            return RespuestaConsultaRepositorio<VentaConClienteDto>.SinPaginacion(new List<VentaConClienteDto>());
        }

        var (idsGrupoProducto, idsProducto, idsPlan) = await ResolverIdsProductosAsync(solicitud, cancellationToken);
        var estadosAffinity = await ResolverEstadosParaDigitalizacionAsync(solicitud, cancellationToken);
        var (soloVentasConDocumentoConNumeroCertificado, soloVentasPendientesDigitalizacion, soloVentasDigitalizadas) =
            ResolverFiltrosDocumentos(solicitud);

        var parametros = new ParametrosConsultaDigitalizacion(
            IdCatEstado: null,
            IdsCatEstado: null,
            EstadosAffinity: estadosAffinity,
            SoloVentasConDocumentoConNumeroCertificado: soloVentasConDocumentoConNumeroCertificado,
            SoloVentasPendientesDigitalizacion: soloVentasPendientesDigitalizacion,
            SoloVentasDigitalizadas: soloVentasDigitalizadas,
            IdsGrupoProducto: idsGrupoProducto?.Count > 0 ? idsGrupoProducto : null,
            IdsProducto: idsProducto?.Count > 0 ? idsProducto : null,
            IdsPlan: idsPlan?.Count > 0 ? idsPlan : null,
            IdJerarquiaZona: null,
            IdLugar: idLugar,
            IdsLugares: idsLugares,
            FechaVentaDesde: solicitud.FechaDesde,
            FechaVentaHasta: solicitud.FechaHasta,
            IdsClientes: idsClientes,
            IdsVendedores: idsVendedores,
            IdVendedor: null);
        var consultarVentasRequest = ConsultarVentasRequestMapper.ConstruirDesdeParametrosDigitalizacion(parametros);

        var resultado = await _consultarVentasConClienteCasoDeUso.EjecutarAsync(
            consultarVentasRequest,
            idCompania,
            pagina,
            tamanoPagina,
            cancellationToken);

        var ventasEnriquecidas = await EnriquecerVentasConNumeroCertificadoAsync(
            resultado.Datos ?? new List<VentaConClienteDto>(),
            cancellationToken);
        // Agrupar por IdVentas para evitar duplicados en la respuesta (no modificar TotalRegistros: es el total de la consulta, no el count de la página)
        resultado.Datos = ventasEnriquecidas
            .GroupBy(v => v.IdVentas)
            .Select(g => g.First())
            .ToList();

        // Resolver campo Estado del DTO con el catálogo ESTADOS_CONTRATO_RESUMIDO (mismo que usa el filtro de entrada)
        resultado.Datos = await AplicarEstadoDesdeCatalogoResumidoAsync(resultado.Datos, cancellationToken);

        return resultado;
    }

    private static RespuestaConsultaRepositorio<VentaConClienteDto> RespuestaVacia(int? pagina, int? tamanoPagina)
    {
        if (pagina.HasValue && tamanoPagina.HasValue)
            return RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto>(), 0, pagina.Value, tamanoPagina.Value);

        return RespuestaConsultaRepositorio<VentaConClienteDto>.SinPaginacion(
            new List<VentaConClienteDto>());
    }

    /// <summary>Resuelve IDs de clientes por identificación del titular; devuelve null si no hay filtro.</summary>
    private async Task<List<Guid>?> ResolverIdsClientesAsync(string? identificacionTitular, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(identificacionTitular))
            return null;
        return await BuscarClientesPorIdentificacionTitularAsync(identificacionTitular, cancellationToken);
    }

    /// <summary>Resuelve filtro por asesor (IdVendedor) o por lugares (IdLugar/IdsLugares). Si hay asesor se filtra solo por IdVendedor; si hay lugares se filtra solo por IdLugar/IdsLugares. RespuestaVacia=true indica retorno vacío inmediato.</summary>
    private async Task<(List<Guid>? IdsVendedores, Guid? IdLugar, List<Guid>? IdsLugares, bool RespuestaVacia)> ResolverVendedoresYLugarAsync(
        ConsultarDigitalizacionSolicitud solicitud,
        Guid? idCompania,
        List<Guid> idLugares,
        CancellationToken cancellationToken)
    {
        var idsAsesores = ExtraerIdsAsesores(solicitud);
        if (idsAsesores.Count > 0)
            return (idsAsesores, null, null, false);

        if (idLugares.Count > 0 && idCompania.HasValue && idCompania.Value != Guid.Empty)
        {
            var idsLugaresExpandidos = (await _servicioUsuarios.ObtenerIdsLugaresExpandidosConHijosAsync(
                idCompania.Value, idLugares, cancellationToken)).ToList();
            if (idsLugaresExpandidos.Count == 0)
                return (null, null, null, true);
            return (null, null, idsLugaresExpandidos, false);
        }

        return (null, ExtraerIdLugar(solicitud), null, false);
    }

    /// <summary>Resuelve IDs de grupo de producto, producto y plan desde la solicitud contra el catálogo Affinity.</summary>
    private async Task<(List<int>? IdsGrupoProducto, List<int>? IdsProducto, List<int>? IdsPlan)> ResolverIdsProductosAsync(
        ConsultarDigitalizacionSolicitud solicitud,
        CancellationToken cancellationToken)
    {
        var valoresGrupos = (solicitud.GruposProducto?.Where(g => !string.IsNullOrWhiteSpace(g)).Cast<object?>().ToList()) ?? new List<object?>();
        var valoresProductos = (solicitud.Productos?.Where(p => !string.IsNullOrWhiteSpace(p)).Cast<object?>().ToList()) ?? new List<object?>();
        var valoresPlanes = (solicitud.Planes?.Where(pl => !string.IsNullOrWhiteSpace(pl)).Cast<object?>().ToList()) ?? new List<object?>();

        var idsGrupoProducto = valoresGrupos.Count > 0
            ? await ResolverFiltrosProductosDigitalizacionHelper.ResolverIdsGrupoProductoAsync(valoresGrupos, _conversionCodigosAffinityServicio, cancellationToken)
            : null;
        var idsProducto = valoresProductos.Count > 0
            ? await ResolverFiltrosProductosDigitalizacionHelper.ResolverIdsProductoAsync(valoresProductos, _conversionCodigosAffinityServicio, cancellationToken)
            : null;
        var idsPlan = valoresPlanes.Count > 0
            ? await ResolverFiltrosProductosDigitalizacionHelper.ResolverIdsPlanAsync(valoresPlanes, _conversionCodigosAffinityServicio, cancellationToken)
            : null;
        return (idsGrupoProducto, idsProducto, idsPlan);
    }

    /// <summary>
    /// Resuelve el filtro de estados: si los valores son GUIDs de ESTADOS_CONTRATO_RESUMIDO,
    /// los expande a IdsCatEstado del catálogo ESTADOS_CONTRATO vía gRPC; si no, usa EstadosAffinity (códigos).
    /// </summary>
    private async Task<List<string>> ResolverEstadosParaDigitalizacionAsync(
        ConsultarDigitalizacionSolicitud solicitud,
        CancellationToken cancellationToken)
    {
        var codigosEstado = ObtenerCodigosEstado(solicitud);
        if (codigosEstado.Count == 0)
            return new List<string>();

        var estadoContratos = await _servicioCatalogos.ObtenerDetallesEstadosContratoConPadreAsync(EstadoContrato, cancellationToken);

        var estadoResumidos = await _servicioCatalogos.ObtenerDetallesEstadosContratoConPadreAsync(
                EstadoContratoResumido,
                cancellationToken);

        var idEstadoContrato = estadoResumidos.Where(ec => codigosEstado.Contains(ec.Codigo, StringComparer.OrdinalIgnoreCase))
            .Select(ec => ec.IdCatalogoDetalles)
            .ToList();

        if (idEstadoContrato == null || estadoContratos == null)
            return new List<string>();

        var estadosCodigos = estadoContratos.Where(er => idEstadoContrato.Any(ec => ec == er.IdCatalogoDetallePadre))
            .Select(fes => fes.IdCatalogoDetalles.ToString())
            .ToList();
        return estadosCodigos;
    }

    /// <summary>
    /// Resuelve los filtros de documentos según el query param Documentos.
    /// null/vacío = solo ventas con al menos un certificado; <see cref="FiltroDocumentosDigitalizacion.Pendientes"/> o <see cref="FiltroDocumentosDigitalizacion.Digitalizados"/> según el valor.
    /// </summary>
    private static (bool? SoloVentasConDocumentoConNumeroCertificado, bool? SoloVentasPendientesDigitalizacion, bool? SoloVentasDigitalizadas) ResolverFiltrosDocumentos(ConsultarDigitalizacionSolicitud solicitud)
    {
        if (string.IsNullOrWhiteSpace(solicitud.Documentos))
            return (true, null, null); // Sin filtro: todas las ventas con al menos un número certificado
        if (!Enum.TryParse<FiltroDocumentosDigitalizacion>(solicitud.Documentos.Trim(), ignoreCase: true, out var filtro))
            return (true, null, null); // Valor no reconocido: comportamiento por defecto
        return filtro switch
        {
            FiltroDocumentosDigitalizacion.Pendientes => (null, true, null),
            FiltroDocumentosDigitalizacion.Digitalizados => (true, null, true), // certificado + al menos uno digitalizado
            _ => (true, null, null)
        };
    }

    /// <summary>Extrae IdLugar desde el campo Lugar de la solicitud (un solo valor).</summary>
    private static Guid? ExtraerIdLugar(ConsultarDigitalizacionSolicitud solicitud)
    {
        if (!string.IsNullOrWhiteSpace(solicitud.Lugar) && Guid.TryParse(solicitud.Lugar, out var lugarGuid) && lugarGuid != Guid.Empty)
            return lugarGuid;
        return null;
    }

    /// <summary>Extrae la lista de IdLugar desde Lugar (single) y Lugares (list) de la solicitud.</summary>
    private static List<Guid> ExtraerIdsLugares(ConsultarDigitalizacionSolicitud solicitud)
    {
        var resultado = new HashSet<Guid>();
        if (!string.IsNullOrWhiteSpace(solicitud.Lugar) && Guid.TryParse(solicitud.Lugar, out var g) && g != Guid.Empty)
            resultado.Add(g);
        if (solicitud.Lugares != null)
        {
            foreach (var s in solicitud.Lugares.Where(x => !string.IsNullOrWhiteSpace(x)))
            {
                if (Guid.TryParse(s, out var guid) && guid != Guid.Empty)
                    resultado.Add(guid);
            }
        }
        return resultado.ToList();
    }

    /// <summary>Extrae la lista de IdVendedor (asesores) desde Asesor de la solicitud.</summary>
    private static List<Guid> ExtraerIdsAsesores(ConsultarDigitalizacionSolicitud solicitud)
    {
        if (solicitud.Asesor == null)
            return new List<Guid>();
        var resultado = new HashSet<Guid>();
        foreach (var s in solicitud.Asesor.Where(x => !string.IsNullOrWhiteSpace(x)))
        {
            if (Guid.TryParse(s.Trim(), out var guid) && guid != Guid.Empty)
                resultado.Add(guid);
        }
        return resultado.ToList();
    }

    /// <summary>Obtiene la lista de códigos de estado desde la solicitud (lista normalizada, sin nulos ni vacíos).</summary>
    private static List<string> ObtenerCodigosEstado(ConsultarDigitalizacionSolicitud solicitud)
    {
        if (solicitud.Estados != null && solicitud.Estados.Any())
        {
            return solicitud.Estados
                .Where(e => !string.IsNullOrWhiteSpace(e))
                .Select(e => e!.Trim())
                .Distinct()
                .ToList();
        }
        return new List<string>();
    }

    /// <summary>
    /// Enriquece cada venta con NumeroCertificado y CantidadDocumentos.
    /// NumeroCertificado se toma de la tabla Documentos (relación por IdVentas): solo se asigna cuando
    /// existe un documento con NumeroCertificado no null ni vacío (prioridad: tipo DIGITALIZACION, luego CERTIFICADO).
    /// </summary>
    private async Task<List<VentaConClienteDto>> EnriquecerVentasConNumeroCertificadoAsync(
        List<VentaConClienteDto> ventas,
        CancellationToken cancellationToken)
    {
        if (ventas.Count == 0)
            return ventas;

        var idsVentas = ventas.Select(v => v.IdVentas).Distinct().ToList();
        var documentosPorVenta = await _documentoRepositorio.ObtenerPorIdsVentasAsync(idsVentas, cancellationToken);

        return ventas.Select(venta =>
        {
            var documentos = documentosPorVenta.GetValueOrDefault(venta.IdVentas) ?? new List<Documento>();
            // Solo considerar documentos con NumeroCertificado no null ni vacío (equivalente a LEFT JOIN + filtro)
            var documentosConNumero = documentos
                .Where(d => !string.IsNullOrWhiteSpace(d.NumeroCertificado))
                .ToList();
            var docPrincipal = documentosConNumero
                .FirstOrDefault(d => string.Equals(d.IdCatTipoDocumento, ValoresConstantes.IdCatTipoDocumentoDigitalizacion, StringComparison.OrdinalIgnoreCase))
                ?? documentosConNumero.FirstOrDefault(d => string.Equals(d.IdCatTipoDocumento, ValoresConstantes.IdCatTipoDocumentoCertificado, StringComparison.OrdinalIgnoreCase))
                ?? documentosConNumero.FirstOrDefault();

            var numeroCertificado = docPrincipal?.NumeroCertificado;
            var escaneado = string.Join(",", documentos
                .Where(d => !string.IsNullOrWhiteSpace(d.CodigoDigitalizacion))
                .Select(d => d.CodigoDigitalizacion!.Trim()));
            var escaneadoFinal = string.IsNullOrWhiteSpace(escaneado) ? string.Empty : escaneado;
            var cantidadDocumentosDigitalizados = documentos.Count(d => !string.IsNullOrWhiteSpace(d.CodigoDigitalizacion));
            return venta with { NumeroCertificado = numeroCertificado, CantidadDocumentos = cantidadDocumentosDigitalizados, Escaneado = escaneadoFinal };
        }).ToList();
    }

    /// <summary>
    /// Aplica al campo Estado del DTO la descripción de ESTADOS_CONTRATO_RESUMIDO: busca IdCatEstado en ESTADOS_CONTRATO,
    /// toma IdCatalogoDetallePadre y lo resuelve contra IdCatalogoDetalles de ESTADOS_CONTRATO_RESUMIDO.
    /// </summary>
    private async Task<List<VentaConClienteDto>> AplicarEstadoDesdeCatalogoResumidoAsync(
        List<VentaConClienteDto> datos,
        CancellationToken cancellationToken)
    {
        if (datos.Count == 0)
            return datos;

        var idsEstado = datos
            .Select(d => d.Estado)
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s!)
            .Distinct()
            .ToList();
        if (idsEstado.Count == 0)
            return datos;

        var estadosResumidoPorId = await _servicioEstadoContratoResumido.ObtenerEstadosResumidoPorIdsEstadoContratoAsync(idsEstado, cancellationToken);

        return datos.Select(dto =>
        {
            var estado = dto.Estado?.Trim();
            if (!string.IsNullOrEmpty(estado) && EstadosNoTransformar.Contains(estado))
                return dto;

            string idCatEstado = EstadoDefault;
            string estadoFinal = EstadoDefault;

            if (!string.IsNullOrEmpty(estado) &&
                estadosResumidoPorId.TryGetValue(estado, out var info))
            {
                idCatEstado = string.IsNullOrWhiteSpace(info.Codigo) ? EstadoDefault : info.Codigo;
                estadoFinal = string.IsNullOrWhiteSpace(info.Descripcion) ? EstadoDefault : info.Descripcion;
            }

            return dto with { IdCatEstado = idCatEstado, Estado = estadoFinal };
        }).ToList();
    }

    private static readonly HashSet<string> EstadosNoTransformar =
    new(StringComparer.OrdinalIgnoreCase) { "ANULADA" };

    /// <summary>Busca todos los clientes activos asociados a intervinientes con el número de identificación dado.</summary>
    private async Task<List<Guid>> BuscarClientesPorIdentificacionTitularAsync(
        string numeroIdentificacion,
        CancellationToken cancellationToken)
    {
        try
        {
            var filtrosInterviniente = new ConsultarIntervinientesFiltros(
                IdCompania: null,
                NumeroIdentificacion: numeroIdentificacion);

            var intervinientes = await _intervinienteRepositorio.ConsultarTodosAsync(filtrosInterviniente, cancellationToken);

            var idsIntervinientes = intervinientes
                .Where(p => p.Activo)
                .Select(p => p.IdIntervinientes)
                .ToList();

            if (idsIntervinientes.Count == 0)
            {
                _loggerEventGrid.Info("No se encontraron intervinientes con el número de identificación proporcionado",
                    new Dictionary<string, string> { { ClaveLogNumeroIdentificacion, numeroIdentificacion } });
                return new List<Guid>();
            }

            _loggerEventGrid.Info("Búsqueda de intervinientes por número de identificación completada",
                new Dictionary<string, string>
                {
                    { ClaveLogNumeroIdentificacion, numeroIdentificacion },
                    { ClaveLogCantidadIntervinientes, idsIntervinientes.Count.ToString() }
                });

            var idsClientes = new List<Guid>();
            foreach (var idInterviniente in idsIntervinientes)
            {
                var filtrosCliente = new ConsultarClientesFiltros(IdInterviniente: idInterviniente);
                var clientes = await _clienteRepositorio.ConsultarTodosAsync(filtrosCliente, cancellationToken);
                idsClientes.AddRange(VentaConsultaHelper.ObtenerIdsClientesActivos(clientes));
            }

            idsClientes = idsClientes.Distinct().ToList();

            _loggerEventGrid.Info("Búsqueda de clientes asociados completada",
                new Dictionary<string, string>
                {
                    { ClaveLogNumeroIdentificacion, numeroIdentificacion },
                    { ClaveLogCantidadClientes, idsClientes.Count.ToString() }
                });

            return idsClientes;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al buscar clientes por número de identificación del titular", ex,
                new Dictionary<string, string> { { ClaveLogNumeroIdentificacion, numeroIdentificacion } });
            return new List<Guid>();
        }
    }
}
