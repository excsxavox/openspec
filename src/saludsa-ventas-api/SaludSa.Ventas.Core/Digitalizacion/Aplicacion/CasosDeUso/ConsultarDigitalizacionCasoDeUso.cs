using System.Linq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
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

    private readonly IConsultarVentasConClienteCasoDeUso _consultarVentasConClienteCasoDeUso;
    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IDocumentoRepositorio _documentoRepositorio;
    private readonly IConversionCodigosAffinityServicio _conversionCodigosAffinityServicio;
    private readonly IServicioUsuarios _servicioUsuarios;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el caso de uso con los puertos de salida necesarios (repositorios, servicios de catálogo, caso de uso de ventas).
    /// </summary>
    /// <param name="consultarVentasConClienteCasoDeUso">Puerto para consultar ventas con información de cliente</param>
    /// <param name="intervinienteRepositorio">Repositorio de intervinientes (búsqueda por número de identificación)</param>
    /// <param name="clienteRepositorio">Repositorio de clientes (por interviniente)</param>
    /// <param name="documentoRepositorio">Repositorio de documentos (enriquecimiento por venta)</param>
    /// <param name="conversionCodigosAffinityServicio">Servicio para resolver códigos Affinity / GUIDs a IDs numéricos (grupos, productos, planes)</param>
    /// <param name="servicioUsuarios">Servicio para llamar gRPC Usuarios (filtrar usuarios por compañía y lugares → IdsVendedores)</param>
    /// <param name="loggerEventGrid">Logger para eventos e errores</param>
    public ConsultarDigitalizacionCasoDeUso(
        IConsultarVentasConClienteCasoDeUso consultarVentasConClienteCasoDeUso,
        IIntervinienteRepositorio intervinienteRepositorio,
        IClienteRepositorio clienteRepositorio,
        IDocumentoRepositorio documentoRepositorio,
        IConversionCodigosAffinityServicio conversionCodigosAffinityServicio,
        IServicioUsuarios servicioUsuarios,
        ILoggerPort loggerEventGrid)
    {
        _consultarVentasConClienteCasoDeUso = consultarVentasConClienteCasoDeUso ?? throw new ArgumentNullException(nameof(consultarVentasConClienteCasoDeUso));
        _intervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _documentoRepositorio = documentoRepositorio ?? throw new ArgumentNullException(nameof(documentoRepositorio));
        _conversionCodigosAffinityServicio = conversionCodigosAffinityServicio ?? throw new ArgumentNullException(nameof(conversionCodigosAffinityServicio));
        _servicioUsuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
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
        List<Guid>? idsClientes = null;
        if (!string.IsNullOrWhiteSpace(solicitud.IdentificacionTitular))
        {
            idsClientes = await BuscarClientesPorIdentificacionTitularAsync(solicitud.IdentificacionTitular, cancellationToken);
        }

        var idJerarquiaZona = ExtraerIdJerarquiaZona(solicitud);
        var idLugares = ExtraerIdsLugares(solicitud);
        List<Guid>? idsVendedores = null;
        Guid? idLugar = null;

        var idsAsesores = ExtraerIdsAsesores(solicitud);

        if (idsAsesores.Count > 0)
        {
            idLugar = ExtraerIdLugar(solicitud);
            idsVendedores = idsAsesores;
        }
        else if (idLugares.Count > 0 && idCompania.HasValue && idCompania.Value != Guid.Empty)
        {
            idsVendedores = (await _servicioUsuarios.FiltrarUsuariosPorCompaniaYLugaresAsync(
                idCompania.Value,
                idLugares,
                cancellationToken)).ToList();
            if (idsVendedores.Count == 0)
            {
                return RespuestaConsultaRepositorio<VentaConClienteDto>.SinPaginacion(new List<VentaConClienteDto>());
            }
        }
        else
        {
            idLugar = ExtraerIdLugar(solicitud);
        }

        var valoresGrupos = (solicitud.GruposProducto?.Where(g => !string.IsNullOrWhiteSpace(g)).Cast<object?>().ToList()) ?? new List<object?>();
        var valoresProductos = (solicitud.Productos?.Where(p => !string.IsNullOrWhiteSpace(p)).Cast<object?>().ToList()) ?? new List<object?>();
        var valoresPlanes = (solicitud.Planes?.Where(pl => !string.IsNullOrWhiteSpace(pl)).Cast<object?>().ToList()) ?? new List<object?>();

        List<int>? idsGrupoProducto = valoresGrupos.Count > 0
            ? await ResolverFiltrosProductosDigitalizacionHelper.ResolverIdsGrupoProductoAsync(valoresGrupos, _conversionCodigosAffinityServicio, cancellationToken)
            : null;
        List<int>? idsProducto = valoresProductos.Count > 0
            ? await ResolverFiltrosProductosDigitalizacionHelper.ResolverIdsProductoAsync(valoresProductos, _conversionCodigosAffinityServicio, cancellationToken)
            : null;
        List<int>? idsPlan = valoresPlanes.Count > 0
            ? await ResolverFiltrosProductosDigitalizacionHelper.ResolverIdsPlanAsync(valoresPlanes, _conversionCodigosAffinityServicio, cancellationToken)
            : null;

        // Estados: si llega null o vacío no se aplica filtro; si hay valores se filtra por WHERE IN EstadoAffinity
        IEnumerable<string>? estadosAffinity = null;
        var codigosEstado = ObtenerCodigosEstado(solicitud);
        if (codigosEstado.Count > 0)
        {
            estadosAffinity = codigosEstado;
            _loggerEventGrid.Info("Filtro por EstadoAffinity (digitalización)",
                new Dictionary<string, string>
                {
                    { "EstadosAffinity", string.Join(", ", codigosEstado) }
                });
        }

        // Documentos: DIGITALIZADOS = solo ventas con documento con NumeroCertificado; Pendiente o null = no filtro
        bool? soloVentasConDocumentoConNumeroCertificado = null;
        if (!string.IsNullOrWhiteSpace(solicitud.Documentos) &&
            string.Equals(solicitud.Documentos.Trim(), "DIGITALIZADOS", StringComparison.OrdinalIgnoreCase))
        {
            soloVentasConDocumentoConNumeroCertificado = true;
        }

        var parametros = new ParametrosConsultaDigitalizacion(
            IdCatEstado: null,
            IdsCatEstado: null,
            EstadosAffinity: estadosAffinity,
            SoloVentasConDocumentoConNumeroCertificado: soloVentasConDocumentoConNumeroCertificado,
            IdsGrupoProducto: idsGrupoProducto?.Count > 0 ? idsGrupoProducto : null,
            IdsProducto: idsProducto?.Count > 0 ? idsProducto : null,
            IdsPlan: idsPlan?.Count > 0 ? idsPlan : null,
            IdJerarquiaZona: idJerarquiaZona,
            IdLugar: idLugar,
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
        // Agrupar por IdVentas para evitar duplicados en la respuesta
        resultado.Datos = ventasEnriquecidas
            .GroupBy(v => v.IdVentas)
            .Select(g => g.First())
            .ToList();
        if (resultado.TotalRegistros.HasValue && resultado.Datos.Count != resultado.TotalRegistros.Value)
        {
            resultado.TotalRegistros = resultado.Datos.Count;
        }

        return resultado;
    }

    /// <summary>Extrae IdJerarquiaZona; en digitalización no se usa zona/región desde solicitud.</summary>
    private static Guid? ExtraerIdJerarquiaZona(ConsultarDigitalizacionSolicitud _) => null;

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
            return venta with { NumeroCertificado = numeroCertificado, CantidadDocumentos = documentos.Count, Escaneado = escaneadoFinal };
        }).ToList();
    }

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
