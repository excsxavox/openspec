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
    private readonly IPersonaRepositorio _personaRepositorio;
    private readonly ILogger<ConsultarVentasCompletasCasoDeUso> _logger;

    public ConsultarVentasCompletasCasoDeUso(
        ConsultarVentasCasoDeUso consultarVentasCasoDeUso,
        IConsultarMetodosPagoCasoDeUso consultarMetodosPagoCasoDeUso,
        ConsultarDocumentosCasoDeUso consultarDocumentosCasoDeUso,
        IInmuebleRepositorio inmuebleRepositorio,
        IClienteRepositorio clienteRepositorio,
        IPersonaRepositorio personaRepositorio,
        ILogger<ConsultarVentasCompletasCasoDeUso> logger)
    {
        _consultarVentasCasoDeUso = consultarVentasCasoDeUso ?? throw new ArgumentNullException(nameof(consultarVentasCasoDeUso));
        _consultarMetodosPagoCasoDeUso = consultarMetodosPagoCasoDeUso ?? throw new ArgumentNullException(nameof(consultarMetodosPagoCasoDeUso));
        _consultarDocumentosCasoDeUso = consultarDocumentosCasoDeUso ?? throw new ArgumentNullException(nameof(consultarDocumentosCasoDeUso));
        _inmuebleRepositorio = inmuebleRepositorio ?? throw new ArgumentNullException(nameof(inmuebleRepositorio));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _personaRepositorio = personaRepositorio ?? throw new ArgumentNullException(nameof(personaRepositorio));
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
            // 1. Si se envía NumeroIdentificacion, buscar primero el IdPersona
            Guid? idPersona = request.IdPersona;
            
            if (!string.IsNullOrWhiteSpace(request.NumeroIdentificacion))
            {
                var persona = await _personaRepositorio.ObtenerPorNumeroIdentificacionAsync(
                    request.NumeroIdentificacion,
                    cancellationToken);

                if (persona != null && persona.Activo)
                {
                    // Si no se especificó IdPersona, usar el encontrado por número de identificación
                    if (!idPersona.HasValue)
                    {
                        idPersona = persona.IdPersonas;
                    }
                }
                else
                {
                    // Si no se encuentra la persona, retornar lista vacía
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

            // 2. Si se envía IdPersona (ya sea directamente o encontrado por NumeroIdentificacion), buscar los IdClientes correspondientes
            Guid? idClienteTipoContratante = request.IdClienteTipoContratante;
            Guid? idClienteTipoTitular = request.IdClienteTipoTitular;

            if (idPersona.HasValue)
            {
                // Buscar cliente por IdPersona para obtener IdCliente
                var cliente = await _clienteRepositorio.ObtenerPorIdPersonaAsync(
                    idPersona.Value,
                    cancellationToken);

                if (cliente != null)
                {
                    // Si no se especificó IdClienteTipoContratante, usar el encontrado
                    if (!idClienteTipoContratante.HasValue)
                    {
                        idClienteTipoContratante = cliente.IdClientes;
                    }
                    // Si no se especificó IdClienteTipoTitular, usar el encontrado
                    if (!idClienteTipoTitular.HasValue)
                    {
                        idClienteTipoTitular = cliente.IdClientes;
                    }
                }
            }

            // 2. Reutilizar ConsultarVentasCasoDeUso para obtener ventas base
            var consultarVentasRequest = new ConsultarVentasRequest(
                IdCompania: request.IdCompania,
                IdVentas: request.IdVentas,
                IdClienteTipoContratante: idClienteTipoContratante,
                IdClienteTipoTitular: idClienteTipoTitular,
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

            // Filtrar por IdPersonaTipoFacturacion si se especificó IdPersona (directamente o encontrado por NumeroIdentificacion)
            // (Este filtro se aplica en memoria porque IdPersonaTipoFacturacion es un campo de la entidad Venta)
            if (idPersona.HasValue)
            {
                ventasFiltradas = ventasFiltradas
                    .Where(v => v.IdPersonaTipoFacturacion == idPersona.Value)
                    .ToList();
            }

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
                if (request.IdCatTipoMetodoPago.HasValue)
                {
                    metodosPago = metodosPago
                        .Where(mp => mp.IdCatTipoMetodoPago == request.IdCatTipoMetodoPago.Value)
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
                if (request.IdCatTipoBien.HasValue)
                {
                    inmueblesFiltrados = inmueblesFiltrados
                        .Where(i => i.IdCatTipoBien == request.IdCatTipoBien.Value);
                }
                if (request.IdCatProvincia.HasValue)
                {
                    inmueblesFiltrados = inmueblesFiltrados
                        .Where(i => i.IdCatProvincia == request.IdCatProvincia.Value);
                }
                if (request.IdCatCiudad.HasValue)
                {
                    inmueblesFiltrados = inmueblesFiltrados
                        .Where(i => i.IdCatCiudad == request.IdCatCiudad.Value);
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
                
                if (request.IdCatTipoMetodoPago.HasValue && !metodosPago.Any())
                {
                    incluirVenta = false;
                }
                
                if (request.IdCatTipoDocumento.HasValue || 
                    request.IdCatEstadoDocumento.HasValue || 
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
                
                if (request.IdCatTipoBien.HasValue || 
                    request.IdCatProvincia.HasValue || 
                    request.IdCatCiudad.HasValue ||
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
                    var ventaCompleta = new VentaCompletaDto(
                        Venta: ventaDto,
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
