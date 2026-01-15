using System;
using System.Linq;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Contratos;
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
    private readonly ILogger<ConsultarVentasCompletasCasoDeUso> _logger;

    public ConsultarVentasCompletasCasoDeUso(
        ConsultarVentasCasoDeUso consultarVentasCasoDeUso,
        IConsultarMetodosPagoCasoDeUso consultarMetodosPagoCasoDeUso,
        ConsultarDocumentosCasoDeUso consultarDocumentosCasoDeUso,
        IInmuebleRepositorio inmuebleRepositorio,
        IClienteRepositorio clienteRepositorio,
        IIntervinienteRepositorio intervinienteRepositorio,
        ILogger<ConsultarVentasCompletasCasoDeUso> logger)
    {
        _consultarVentasCasoDeUso = consultarVentasCasoDeUso ?? throw new ArgumentNullException(nameof(consultarVentasCasoDeUso));
        _consultarMetodosPagoCasoDeUso = consultarMetodosPagoCasoDeUso ?? throw new ArgumentNullException(nameof(consultarMetodosPagoCasoDeUso));
        _consultarDocumentosCasoDeUso = consultarDocumentosCasoDeUso ?? throw new ArgumentNullException(nameof(consultarDocumentosCasoDeUso));
        _inmuebleRepositorio = inmuebleRepositorio ?? throw new ArgumentNullException(nameof(inmuebleRepositorio));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _intervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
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
            // 1. Si se envía NumeroIdentificacion, buscar primero el IdInterviniente
            Guid? idInterviniente = request.IdInterviniente; // Mantener compatibilidad hacia atrás
            
            if (!string.IsNullOrWhiteSpace(request.NumeroIdentificacion))
            {
                // Buscar interviniente por número de identificación usando el filtro con IdCompania
                // Usamos ConsultarTodosAsync con filtros para asegurar que se filtre por IdCompania
                var filtrosInterviniente = new ConsultarIntervinientesFiltros(
                    IdCompania: request.IdCompania,
                    NumeroIdentificacion: request.NumeroIdentificacion);
                
                var intervinientes = await _intervinienteRepositorio.ConsultarTodosAsync(
                    filtrosInterviniente,
                    cancellationToken);

                // Buscar el interviniente que no este eliminado
                var interviniente = intervinientes.FirstOrDefault(p => p.Activo);

                if (interviniente != null)
                {
                    // Si no se especificó IdInterviniente, usar el encontrado por número de identificación
                    if (!idInterviniente.HasValue)
                    {
                        idInterviniente = interviniente.IdIntervinientes;
                    }
                }
                else
                {
                    _logger.LogWarning(
                        "No se encontró interviniente activo con NumeroIdentificacion: {NumeroIdentificacion} para IdCompania: {IdCompania}",
                        request.NumeroIdentificacion,
                        request.IdCompania);
                    
                    // Si no se encuentra el interviniente, retornar lista vacía
                    if (pagina.HasValue && tamanoPagina.HasValue)
                    {
                        return RespuestaConsultaRepositorio<VentaCompletaDto>.ConPaginacion(
                            datos: new List<VentaCompletaDto>(),
                            totalRegistros: 0,
                            pagina: pagina.Value,
                            tamanoPagina: tamanoPagina.Value);
                    }
                    else
                    {
                        return RespuestaConsultaRepositorio<VentaCompletaDto>.SinPaginacion(new List<VentaCompletaDto>());
                    }
                }
            }

            // 2. Si se envía IdInterviniente (ya sea directamente o encontrado por NumeroIdentificacion), buscar los IdClientes correspondientes
            Guid? idCliente = null;

            if (idInterviniente.HasValue)
            {
                // Buscar cliente por IdInterviniente para obtener IdCliente
                var cliente = await _clienteRepositorio.ObtenerPorIdIntervinienteAsync(
                    idInterviniente.Value,
                    cancellationToken);

                if (cliente != null)
                {
                    idCliente = cliente.IdClientes;
                }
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
                // Cargar MétodosPago
                var metodosPagoRequest = new ConsultarMetodosPagoRequest { IdVentas = ventaDto.IdVentas };
                var resultadoMetodosPago = await _consultarMetodosPagoCasoDeUso.EjecutarAsync(
                    metodosPagoRequest,
                    cancellationToken);
                var metodosPago = resultadoMetodosPago.Valor?.MetodosPago ?? new List<MetodoPagoDto>();

                // Aplicar filtros opcionales de Métodos de Pago
                if (!string.IsNullOrWhiteSpace(request.IdCatTipoMetodoPago))
                {
                    metodosPago = metodosPago
                        .Where(mp => mp.IdCatTipoMetodoPago == request.IdCatTipoMetodoPago)
                        .ToList();
                }

                // Cargar Documentos
                var documentosRequest = new ConsultarDocumentosRequest(
                    IdVentas: ventaDto.IdVentas,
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
                var documentos = respuestaDocumentos.Datos ?? new List<DocumentoDto>();

                // Cargar Inmuebles (puede haber múltiples)
                var inmueblesEntidades = await _inmuebleRepositorio.ObtenerTodosPorIdVentasAsync(
                    ventaDto.IdVentas,
                    cancellationToken);

                // Aplicar filtros opcionales de Inmuebles
                var inmueblesFiltrados = inmueblesEntidades.AsEnumerable();
                if (!string.IsNullOrWhiteSpace(request.IdCatTipoBien))
                {
                    inmueblesFiltrados = inmueblesFiltrados
                        .Where(i => i.IdCatTipoBien == request.IdCatTipoBien);
                }
                if (!string.IsNullOrWhiteSpace(request.IdCatProvincia))
                {
                    inmueblesFiltrados = inmueblesFiltrados
                        .Where(i => i.IdCatProvincia == request.IdCatProvincia);
                }
                if (!string.IsNullOrWhiteSpace(request.IdCatCiudad))
                {
                    inmueblesFiltrados = inmueblesFiltrados
                        .Where(i => i.IdCatCiudad == request.IdCatCiudad);
                }
                if (!string.IsNullOrWhiteSpace(request.Sector))
                {
                    inmueblesFiltrados = inmueblesFiltrados
                        .Where(i => !string.IsNullOrWhiteSpace(i.Sector) && 
                                   i.Sector.Contains(request.Sector, StringComparison.OrdinalIgnoreCase));
                }
                if (request.CumpleValidaciones.HasValue)
                {
                    inmueblesFiltrados = inmueblesFiltrados
                        .Where(i => i.CumpleValidaciones == request.CumpleValidaciones.Value);
                }

                var inmuebles = inmueblesFiltrados.Select(inmuebleEntidad => new InmuebleDto(
                    IdInmuebles: inmuebleEntidad.IdInmuebles,
                    IdVentas: inmuebleEntidad.IdVentas,
                    IdCatTipoBien: inmuebleEntidad.IdCatTipoBien,
                    IdCatProvincia: inmuebleEntidad.IdCatProvincia,
                    IdCatCiudad: inmuebleEntidad.IdCatCiudad,
                    CallePrincipal: inmuebleEntidad.CallePrincipal,
                    CalleSecundaria: inmuebleEntidad.CalleSecundaria,
                    Sector: inmuebleEntidad.Sector,
                    NombreConjunto: inmuebleEntidad.NombreConjunto,
                    NumeroManzana: inmuebleEntidad.NumeroManzana,
                    NumeroCasa: inmuebleEntidad.NumeroCasa,
                    AnioConstruccion: inmuebleEntidad.AnioConstruccion,
                    NumeroPisos: inmuebleEntidad.NumeroPisos,
                    DistanciaMarMetros: inmuebleEntidad.DistanciaMarMetros,
                    EsRegionInsular: inmuebleEntidad.EsRegionInsular,
                    EsZonaUrbana: inmuebleEntidad.EsZonaUrbana,
                    CumpleValidaciones: inmuebleEntidad.CumpleValidaciones,
                    Observaciones: inmuebleEntidad.Observaciones,
                    Activo: inmuebleEntidad.Activo,
                    FechaCreacion: inmuebleEntidad.FechaCreacion,
                    FechaModificacion: inmuebleEntidad.FechaModificacion,
                    FechaEliminacion: inmuebleEntidad.FechaEliminacion,
                    UsuarioCreacion: inmuebleEntidad.UsuarioCreacion,
                    UsuarioModificacion: inmuebleEntidad.UsuarioModificacion,
                    UsuarioEliminacion: inmuebleEntidad.UsuarioEliminacion)).ToList();

                // Filtrar ventas que no cumplan con los criterios de relaciones
                // Si se especifican filtros de relaciones y no hay coincidencias, excluir la venta
                bool incluirVenta = true;
                
                if (!string.IsNullOrWhiteSpace(request.IdCatTipoMetodoPago) && metodosPago.Count == 0)
                {
                    incluirVenta = false;
                }
                
                if (!string.IsNullOrWhiteSpace(request.IdCatTipoDocumento) || 
                    !string.IsNullOrWhiteSpace(request.IdCatEstadoDocumento) || 
                    !string.IsNullOrWhiteSpace(request.NumeroCertificado) ||
                    request.IdGeneradoPorUsuario.HasValue ||
                    request.FechaGeneracionDesde.HasValue ||
                    request.FechaGeneracionHasta.HasValue)
                {
                    if (!documentos.Any())
                    {
                        incluirVenta = false;
                    }
                }
                
                if (!string.IsNullOrWhiteSpace(request.IdCatTipoBien) || 
                    !string.IsNullOrWhiteSpace(request.IdCatProvincia) || 
                    !string.IsNullOrWhiteSpace(request.IdCatCiudad) ||
                    !string.IsNullOrWhiteSpace(request.Sector) ||
                    request.CumpleValidaciones.HasValue)
                {
                    if (!inmuebles.Any())
                    {
                        incluirVenta = false;
                    }
                }

                if (incluirVenta)
                {
                    // Cargar información del titular
                    TitularDto? titularDto = null;
                    try
                    {
                        var clienteTitular = await _clienteRepositorio.ObtenerPorIdAsync(
                            ventaDto.IdClienteTipoTitular,
                            cancellationToken);

                        if (clienteTitular != null)
                        {
                            var intervinienteTitular = await _intervinienteRepositorio.ObtenerPorIdAsync(
                                clienteTitular.IdIntervinientes,
                                cancellationToken);

                            if (intervinienteTitular != null)
                            {
                                var nombreCompleto = !string.IsNullOrWhiteSpace(intervinienteTitular.Nombres) || !string.IsNullOrWhiteSpace(intervinienteTitular.Apellidos)
                                    ? $"{intervinienteTitular.Nombres} {intervinienteTitular.Apellidos}".Trim()
                                    : intervinienteTitular.RazonSocial;

                                titularDto = new TitularDto(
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
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "No se pudo cargar el titular para la venta {IdVentas}", ventaDto.IdVentas);
                    }

                    var ventaCompleta = new VentaCompletaDto(
                        Venta: ventaDto,
                        Titular: titularDto,
                        MetodosPago: metodosPago,
                        Documentos: documentos,
                        Inmuebles: inmuebles);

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
            _logger.LogError(ex, "Error al consultar ventas completas: {Mensaje}", ex.Message);
            throw;
        }
    }
}
