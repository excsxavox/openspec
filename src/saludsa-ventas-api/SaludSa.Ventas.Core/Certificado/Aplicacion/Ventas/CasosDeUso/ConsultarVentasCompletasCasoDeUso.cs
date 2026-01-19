using System;
using System.Linq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para consultar ventas completas con todas sus relaciones cargadas
/// Reutiliza casos de uso existentes porque no requiere transacciones
/// </summary>
public class ConsultarVentasCompletasCasoDeUso
{
    private readonly ConsultarVentasCasoDeUso _consultarVentasCasoDeUso;
    private readonly IConsultarMetodosPagoCasoDeUso _consultarMetodosPagoCasoDeUso;
    private readonly ConsultarDocumentosCasoDeUso _consultarDocumentosCasoDeUso;
    private readonly IInmuebleRepositorio _inmuebleRepositorio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public ConsultarVentasCompletasCasoDeUso(
        ConsultarVentasCasoDeUso consultarVentasCasoDeUso,
        IConsultarMetodosPagoCasoDeUso consultarMetodosPagoCasoDeUso,
        ConsultarDocumentosCasoDeUso consultarDocumentosCasoDeUso,
        IInmuebleRepositorio inmuebleRepositorio,
        IClienteRepositorio clienteRepositorio,
        IIntervinienteRepositorio intervinienteRepositorio,
        ILoggerPort loggerEventGrid)
    {
        _consultarVentasCasoDeUso = consultarVentasCasoDeUso ?? throw new ArgumentNullException(nameof(consultarVentasCasoDeUso));
        _consultarMetodosPagoCasoDeUso = consultarMetodosPagoCasoDeUso ?? throw new ArgumentNullException(nameof(consultarMetodosPagoCasoDeUso));
        _consultarDocumentosCasoDeUso = consultarDocumentosCasoDeUso ?? throw new ArgumentNullException(nameof(consultarDocumentosCasoDeUso));
        _inmuebleRepositorio = inmuebleRepositorio ?? throw new ArgumentNullException(nameof(inmuebleRepositorio));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _intervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta de ventas completas con todas sus relaciones
    /// </summary>
    public async Task<RespuestaConsultaRepositorio<VentaCompletaDto>> EjecutarAsync(
        ConsultarVentasCompletasRequest request,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // 1. Resolver IdInterviniente y IdCliente
            var (idInterviniente, idCliente) = await ResolverIntervinienteYClienteAsync(
                request,
                pagina,
                tamanoPagina,
                cancellationToken);

            // Si no se encontró interviniente y se buscaba por número, retornar vacío
            if (!string.IsNullOrWhiteSpace(request.NumeroIdentificacion) && !idInterviniente.HasValue)
            {
                return CrearRespuestaVacia(pagina, tamanoPagina);
            }

            // 2. Reutilizar ConsultarVentasCasoDeUso para obtener ventas base
            var consultarVentasRequest = new ConsultarVentasRequest(
                IdCompania: request.IdCompania,
                IdVentas: request.IdVentas,
                IdCliente: idCliente,
                IdInterviniente: idInterviniente,
                IdCatEtapa: request.IdCatEtapa,
                IdCatEstado: request.IdCatEstado,
                IdCatTipoVenta: request.IdCatTipoVenta,
                IdVendedor: request.IdVendedor,
                IdGrupoProducto: request.IdGrupoProducto,
                IdProducto: request.IdProducto,
                IdPlan: request.IdPlan,
                MontoMinimo: request.MontoMinimo,
                MontoMaximo: request.MontoMaximo,
                FechaCreacionDesde: request.FechaCreacionDesde,
                FechaCreacionHasta: request.FechaCreacionHasta);

            var respuestaVentas = await _consultarVentasCasoDeUso.EjecutarAsync(
                consultarVentasRequest,
                request.IdCompania,
                pagina,
                tamanoPagina,
                cancellationToken);

            // 3. Aplicar filtros adicionales que no están en el repositorio
            List<VentaDto> ventasFiltradas = respuestaVentas.Datos;

            // 3. Para cada venta, cargar relaciones
            var ventasCompletas = new List<VentaCompletaDto>();
            foreach (var ventaDto in ventasFiltradas)
            {
                var ventaCompleta = await ConstruirVentaCompletaAsync(ventaDto, request, cancellationToken);
                if (ventaCompleta != null)
                {
                    ventasCompletas.Add(ventaCompleta);
                }
            }

            // 5. Retornar respuesta con la misma estructura de paginación
            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                return RespuestaConsultaRepositorio<VentaCompletaDto>.ConPaginacion(
                    datos: ventasCompletas,
                    totalRegistros: respuestaVentas.TotalRegistros ?? ventasCompletas.Count,
                    pagina: pagina.Value,
                    tamanoPagina: tamanoPagina.Value);
            }
            else
            {
                return RespuestaConsultaRepositorio<VentaCompletaDto>.SinPaginacion(ventasCompletas);
            }
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar ventas completas",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    /// <summary>
    /// Resuelve el IdInterviniente e IdCliente desde el request
    /// </summary>
    private async Task<(Guid? idInterviniente, Guid? idCliente)> ResolverIntervinienteYClienteAsync(
        ConsultarVentasCompletasRequest request,
        int? pagina,
        int? tamanoPagina,
        CancellationToken cancellationToken)
    {
        Guid? idInterviniente = request.IdInterviniente;
        Guid? idCliente = null;

        // Buscar interviniente por número de identificación si se proporcionó
        if (!string.IsNullOrWhiteSpace(request.NumeroIdentificacion))
        {
            idInterviniente = await BuscarIntervinientePorNumeroAsync(
                request.IdCompania,
                request.NumeroIdentificacion,
                cancellationToken);
        }

        // Buscar cliente por IdInterviniente si se tiene
        if (idInterviniente.HasValue)
        {
            var cliente = await _clienteRepositorio.ObtenerPorIdIntervinienteAsync(
                idInterviniente.Value,
                cancellationToken);

            if (cliente != null)
            {
                idCliente = cliente.IdClientes;
            }
        }

        return (idInterviniente, idCliente);
    }

    /// <summary>
    /// Busca un interviniente por número de identificación
    /// </summary>
    private async Task<Guid?> BuscarIntervinientePorNumeroAsync(
        Guid idCompania,
        string numeroIdentificacion,
        CancellationToken cancellationToken)
    {
        var filtrosInterviniente = new ConsultarIntervinientesFiltros(
            IdCompania: idCompania,
            NumeroIdentificacion: numeroIdentificacion);

        var intervinientes = await _intervinienteRepositorio.ConsultarTodosAsync(
            filtrosInterviniente,
            cancellationToken);

        var interviniente = intervinientes.FirstOrDefault(p => p.Activo);
        return interviniente?.IdIntervinientes;
    }

    /// <summary>
    /// Crea una respuesta vacía
    /// </summary>
    private static RespuestaConsultaRepositorio<VentaCompletaDto> CrearRespuestaVacia(int? pagina, int? tamanoPagina)
    {
        if (pagina.HasValue && tamanoPagina.HasValue)
        {
            return RespuestaConsultaRepositorio<VentaCompletaDto>.ConPaginacion(
                datos: new List<VentaCompletaDto>(),
                totalRegistros: 0,
                pagina: pagina.Value,
                tamanoPagina: tamanoPagina.Value);
        }
        return RespuestaConsultaRepositorio<VentaCompletaDto>.SinPaginacion(new List<VentaCompletaDto>());
    }

    /// <summary>
    /// Construye una venta completa con todas sus relaciones
    /// </summary>
    private async Task<VentaCompletaDto?> ConstruirVentaCompletaAsync(
        VentaDto ventaDto,
        ConsultarVentasCompletasRequest request,
        CancellationToken cancellationToken)
    {
        var metodosPago = await CargarMetodosPagoAsync(ventaDto.IdVentas, request.IdCatTipoMetodoPago, cancellationToken);
        var documentos = await CargarDocumentosAsync(ventaDto.IdVentas, request, cancellationToken);
        var inmuebles = await CargarInmueblesAsync(ventaDto.IdVentas, request, cancellationToken);

        // Validar si la venta debe incluirse según los filtros
        if (!DebeIncluirVenta(request, metodosPago, documentos, inmuebles))
        {
            return null;
        }

        var titular = await CargarTitularAsync(ventaDto.IdClienteTipoTitular, cancellationToken);

        return new VentaCompletaDto(
            Venta: ventaDto,
            Titular: titular,
            MetodosPago: metodosPago,
            Documentos: documentos,
            Inmuebles: inmuebles);
    }

    /// <summary>
    /// Carga los métodos de pago de una venta
    /// </summary>
    private async Task<List<MetodoPagoDto>> CargarMetodosPagoAsync(
        Guid idVentas,
        string? idCatTipoMetodoPago,
        CancellationToken cancellationToken)
    {
        var metodosPagoRequest = new ConsultarMetodosPagoRequest { IdVentas = idVentas };
        var resultadoMetodosPago = await _consultarMetodosPagoCasoDeUso.EjecutarAsync(
            metodosPagoRequest,
            cancellationToken);
        var metodosPago = resultadoMetodosPago.Valor?.MetodosPago ?? new List<MetodoPagoDto>();

        if (!string.IsNullOrWhiteSpace(idCatTipoMetodoPago))
        {
            metodosPago = metodosPago
                .Where(mp => mp.IdCatTipoMetodoPago == idCatTipoMetodoPago)
                .ToList();
        }

        return metodosPago;
    }

    /// <summary>
    /// Carga los documentos de una venta
    /// </summary>
    private async Task<List<DocumentoDto>> CargarDocumentosAsync(
        Guid idVentas,
        ConsultarVentasCompletasRequest request,
        CancellationToken cancellationToken)
    {
        var documentosRequest = new ConsultarDocumentosRequest(
            IdVentas: idVentas,
            IdCatTipoDocumento: request.IdCatTipoDocumento,
            IdCatEstadoDocumento: request.IdCatEstadoDocumento,
            NumeroCertificado: request.NumeroCertificado,
            IdGeneradoPorUsuario: request.IdGeneradoPorUsuario,
            FechaGeneracionDesde: request.FechaGeneracionDesde,
            FechaGeneracionHasta: request.FechaGeneracionHasta);

        var respuestaDocumentos = await _consultarDocumentosCasoDeUso.EjecutarAsync(
            documentosRequest,
            null,
            null,
            cancellationToken);

        return respuestaDocumentos.Datos ?? new List<DocumentoDto>();
    }

    /// <summary>
    /// Carga los inmuebles de una venta
    /// </summary>
    private async Task<List<InmuebleDto>> CargarInmueblesAsync(
        Guid idVentas,
        ConsultarVentasCompletasRequest request,
        CancellationToken cancellationToken)
    {
        var inmueblesEntidades = await _inmuebleRepositorio.ObtenerTodosPorIdVentasAsync(
            idVentas,
            cancellationToken);

        var inmueblesFiltrados = FiltrarInmuebles(inmueblesEntidades, request);

        return inmueblesFiltrados.Select(ConvertirInmuebleADto).ToList();
    }

    /// <summary>
    /// Filtra inmuebles según los criterios del request
    /// </summary>
    private static IEnumerable<SaludSa.Ventas.Core.Certificado.Entidades.Inmueble> FiltrarInmuebles(
        IEnumerable<SaludSa.Ventas.Core.Certificado.Entidades.Inmueble> inmuebles,
        ConsultarVentasCompletasRequest request)
    {
        var resultado = inmuebles;

        if (!string.IsNullOrWhiteSpace(request.IdCatTipoBien))
            resultado = resultado.Where(i => i.IdCatTipoBien == request.IdCatTipoBien);

        if (!string.IsNullOrWhiteSpace(request.IdCatProvincia))
            resultado = resultado.Where(i => i.IdCatProvincia == request.IdCatProvincia);

        if (!string.IsNullOrWhiteSpace(request.IdCatCiudad))
            resultado = resultado.Where(i => i.IdCatCiudad == request.IdCatCiudad);

        if (!string.IsNullOrWhiteSpace(request.Sector))
            resultado = resultado.Where(i => !string.IsNullOrWhiteSpace(i.Sector) &&
                                            i.Sector.Contains(request.Sector, StringComparison.OrdinalIgnoreCase));

        if (request.CumpleValidaciones.HasValue)
            resultado = resultado.Where(i => i.CumpleValidaciones == request.CumpleValidaciones.Value);

        return resultado;
    }

    /// <summary>
    /// Convierte una entidad Inmueble a DTO
    /// </summary>
    private static InmuebleDto ConvertirInmuebleADto(SaludSa.Ventas.Core.Certificado.Entidades.Inmueble inmueble)
    {
        return new InmuebleDto(
            IdInmuebles: inmueble.IdInmuebles,
            IdVentas: inmueble.IdVentas,
            IdCatTipoBien: inmueble.IdCatTipoBien,
            IdCatProvincia: inmueble.IdCatProvincia,
            IdCatCiudad: inmueble.IdCatCiudad,
            CallePrincipal: inmueble.CallePrincipal,
            CalleSecundaria: inmueble.CalleSecundaria,
            Sector: inmueble.Sector,
            NombreConjunto: inmueble.NombreConjunto,
            NumeroManzana: inmueble.NumeroManzana,
            NumeroCasa: inmueble.NumeroCasa,
            AnioConstruccion: inmueble.AnioConstruccion,
            NumeroPisos: inmueble.NumeroPisos,
            DistanciaMarMetros: inmueble.DistanciaMarMetros,
            EsRegionInsular: inmueble.EsRegionInsular,
            EsZonaUrbana: inmueble.EsZonaUrbana,
            CumpleValidaciones: inmueble.CumpleValidaciones,
            Observaciones: inmueble.Observaciones,
            Activo: inmueble.Activo,
            FechaCreacion: inmueble.FechaCreacion,
            FechaModificacion: inmueble.FechaModificacion,
            FechaEliminacion: inmueble.FechaEliminacion,
            UsuarioCreacion: inmueble.UsuarioCreacion,
            UsuarioModificacion: inmueble.UsuarioModificacion,
            UsuarioEliminacion: inmueble.UsuarioEliminacion);
    }

    /// <summary>
    /// Determina si una venta debe incluirse según los filtros aplicados
    /// </summary>
    private static bool DebeIncluirVenta(
        ConsultarVentasCompletasRequest request,
        List<MetodoPagoDto> metodosPago,
        List<DocumentoDto> documentos,
        List<InmuebleDto> inmuebles)
    {
        if (!string.IsNullOrWhiteSpace(request.IdCatTipoMetodoPago) && metodosPago.Count == 0)
            return false;

        if (TieneFiltrosDocumentos(request) && documentos.Count == 0)
            return false;

        if (TieneFiltrosInmuebles(request) && inmuebles.Count == 0)
            return false;

        return true;
    }

    /// <summary>
    /// Verifica si el request tiene filtros de documentos
    /// </summary>
    private static bool TieneFiltrosDocumentos(ConsultarVentasCompletasRequest request)
    {
        return !string.IsNullOrWhiteSpace(request.IdCatTipoDocumento) ||
               !string.IsNullOrWhiteSpace(request.IdCatEstadoDocumento) ||
               !string.IsNullOrWhiteSpace(request.NumeroCertificado) ||
               request.IdGeneradoPorUsuario.HasValue ||
               request.FechaGeneracionDesde.HasValue ||
               request.FechaGeneracionHasta.HasValue;
    }

    /// <summary>
    /// Verifica si el request tiene filtros de inmuebles
    /// </summary>
    private static bool TieneFiltrosInmuebles(ConsultarVentasCompletasRequest request)
    {
        return !string.IsNullOrWhiteSpace(request.IdCatTipoBien) ||
               !string.IsNullOrWhiteSpace(request.IdCatProvincia) ||
               !string.IsNullOrWhiteSpace(request.IdCatCiudad) ||
               !string.IsNullOrWhiteSpace(request.Sector) ||
               request.CumpleValidaciones.HasValue;
    }

    /// <summary>
    /// Carga la información del titular
    /// </summary>
    private async Task<TitularDto?> CargarTitularAsync(
        Guid idClienteTitular,
        CancellationToken cancellationToken)
    {
        try
        {
            var clienteTitular = await _clienteRepositorio.ObtenerPorIdAsync(
                idClienteTitular,
                cancellationToken);

            if (clienteTitular == null)
                return null;

            var intervinienteTitular = await _intervinienteRepositorio.ObtenerPorIdAsync(
                clienteTitular.IdIntervinientes,
                cancellationToken);

            if (intervinienteTitular == null)
                return null;

            var nombreCompleto = !string.IsNullOrWhiteSpace(intervinienteTitular.Nombres) ||
                                !string.IsNullOrWhiteSpace(intervinienteTitular.Apellidos)
                ? $"{intervinienteTitular.Nombres} {intervinienteTitular.Apellidos}".Trim()
                : intervinienteTitular.RazonSocial;

            return new TitularDto(
                IdClientes: clienteTitular.IdClientes,
                IdIntervinientes: intervinienteTitular.IdIntervinientes,
                NumeroIdentificacion: intervinienteTitular.NumeroIdentificacion,
                TipoIdentificacion: intervinienteTitular.IdCatTipoIdentificacion,
                Nombres: intervinienteTitular.Nombres,
                Apellidos: intervinienteTitular.Apellidos,
                NombreCompleto: nombreCompleto,
                CorreoElectronico: intervinienteTitular.CorreoElectronico,
                Telefono: intervinienteTitular.Telefono,
                Celular: intervinienteTitular.Celular);
        }
        catch (Exception)
        {
            return null;
        }
    }
}
