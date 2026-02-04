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
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Helpers;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para consultar ventas completas con todas sus relaciones cargadas
/// Reutiliza casos de uso existentes porque no requiere transacciones
/// </summary>
public class ConsultarVentasCompletasCasoDeUso
{
    private const string CLAVE_LOG_NUMERO_IDENTIFICACION = "NumeroIdentificacion";
    
    private readonly ConsultarVentasCasoDeUso _consultarVentasCasoDeUso;
    private readonly ConsultarDocumentosCasoDeUso _consultarDocumentosCasoDeUso;
    private readonly RepositoriosCliente _repositoriosCliente;
    private readonly VentaCompletaCargaHelper _cargaHelper;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa una nueva instancia de la clase ConsultarVentasCompletasCasoDeUso
    /// </summary>
    /// <param name="consultarVentasCasoDeUso">Caso de uso para consultar ventas básicas</param>
    /// <param name="consultarDocumentosCasoDeUso">Caso de uso para consultar documentos</param>
    /// <param name="repositoriosCliente">Repositorios agrupados relacionados con clientes</param>
    /// <param name="loggerEventGrid">Logger para registrar eventos y errores</param>
    /// <exception cref="ArgumentNullException">Se lanza cuando alguno de los parámetros es null</exception>
    public ConsultarVentasCompletasCasoDeUso(
        ConsultarVentasCasoDeUso consultarVentasCasoDeUso,
        ConsultarDocumentosCasoDeUso consultarDocumentosCasoDeUso,
        RepositoriosCliente repositoriosCliente,
        ILoggerPort loggerEventGrid)
    {
        _consultarVentasCasoDeUso = consultarVentasCasoDeUso ?? throw new ArgumentNullException(nameof(consultarVentasCasoDeUso));
        _consultarDocumentosCasoDeUso = consultarDocumentosCasoDeUso ?? throw new ArgumentNullException(nameof(consultarDocumentosCasoDeUso));
        _repositoriosCliente = repositoriosCliente ?? throw new ArgumentNullException(nameof(repositoriosCliente));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _cargaHelper = new VentaCompletaCargaHelper(repositoriosCliente);
    }

    /// <summary>
    /// Ejecuta la consulta de ventas completas con todas sus relaciones
    /// Resuelve intervinientes y clientes, aplica filtros y carga todas las relaciones de cada venta
    /// </summary>
    /// <param name="request">Request con los filtros y criterios de búsqueda</param>
    /// <param name="pagina">Número de página para paginación (opcional)</param>
    /// <param name="tamanoPagina">Tamaño de página para paginación (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>Respuesta con la lista de ventas completas y metadatos de paginación</returns>
    /// <exception cref="Exception">Se lanza cuando ocurre un error durante la consulta</exception>
    public async Task<RespuestaConsultaRepositorio<VentaCompletaDto>> EjecutarAsync(
        ConsultarVentasCompletasRequest request,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // 1. Resolver IdInterviniente y TODOS los IdsClientes asociados
            var (idInterviniente, idsClientes) = await ResolverIntervinienteYClientesAsync(request, cancellationToken);

            // Validar si se debe retornar respuesta vacía
            var respuestaVacia = ValidarYRetornarRespuestaVaciaSiAplica(request, idInterviniente, idsClientes, pagina, tamanoPagina);
            if (respuestaVacia != null)
                return respuestaVacia;

            // Agregar clientes del request si no hay idsClientes
            idsClientes = AgregarClientesDelRequest(idsClientes, request);

            // Construir y ejecutar consulta de ventas
            var (consultarVentasRequest, idCompaniaFiltro) = ConstruirConsultarVentasRequest(request, idInterviniente, idsClientes);
            
            var respuestaVentas = await _consultarVentasCasoDeUso.EjecutarAsync(
                consultarVentasRequest, idCompaniaFiltro, pagina, tamanoPagina, cancellationToken);

            // Construir ventas completas con sus relaciones
            var ventasCompletas = await ConstruirVentasCompletasAsync(respuestaVentas.Datos, request, cancellationToken);

            // Retornar respuesta con la estructura de paginación apropiada
            return ConstruirRespuestaFinal(ventasCompletas, respuestaVentas.TotalRegistros, pagina, tamanoPagina);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar ventas completas", ex,
                new Dictionary<string, string> { { "Mensaje", ex.Message } });
            throw;
        }
    }

    /// <summary>
    /// Valida si se debe retornar respuesta vacía basado en interviniente/clientes
    /// Verifica si se busca por número de identificación y no se encontraron resultados
    /// </summary>
    /// <param name="request">Request con los criterios de búsqueda</param>
    /// <param name="idInterviniente">Identificador del interviniente encontrado (puede ser null)</param>
    /// <param name="idsClientes">Lista de identificadores de clientes encontrados (puede ser null o vacía)</param>
    /// <param name="pagina">Número de página para la respuesta vacía</param>
    /// <param name="tamanoPagina">Tamaño de página para la respuesta vacía</param>
    /// <returns>Respuesta vacía si no se encontraron resultados, null si debe continuar la búsqueda</returns>
    private RespuestaConsultaRepositorio<VentaCompletaDto>? ValidarYRetornarRespuestaVaciaSiAplica(
        ConsultarVentasCompletasRequest request,
        Guid? idInterviniente,
        List<Guid>? idsClientes,
        int? pagina,
        int? tamanoPagina)
    {
        if (string.IsNullOrWhiteSpace(request.NumeroIdentificacion))
            return null;

        if (!idInterviniente.HasValue)
        {
            _loggerEventGrid.Info("No se encontró interviniente para el número de identificación", 
                new Dictionary<string, string> { { CLAVE_LOG_NUMERO_IDENTIFICACION, request.NumeroIdentificacion } });
            return CrearRespuestaVacia(pagina, tamanoPagina);
        }

        if (idsClientes == null || idsClientes.Count == 0)
        {
            _loggerEventGrid.Info("No se encontraron clientes asociados al interviniente", 
                new Dictionary<string, string> 
                { 
                    { CLAVE_LOG_NUMERO_IDENTIFICACION, request.NumeroIdentificacion },
                    { "IdInterviniente", idInterviniente.Value.ToString() }
                });
            return CrearRespuestaVacia(pagina, tamanoPagina);
        }

        return null;
    }

    /// <summary>
    /// Agrega clientes del request a la lista si no hay idsClientes
    /// Incluye el cliente contratante y titular si están especificados en el request
    /// </summary>
    /// <param name="idsClientes">Lista existente de identificadores de clientes (puede ser null)</param>
    /// <param name="request">Request que puede contener IdClienteTipoContratante e IdClienteTipoTitular</param>
    /// <returns>Lista actualizada con los clientes del request, o la lista original si ya tenía elementos</returns>
    private static List<Guid>? AgregarClientesDelRequest(List<Guid>? idsClientes, ConsultarVentasCompletasRequest request)
    {
        if (idsClientes != null || (!request.IdClienteTipoContratante.HasValue && !request.IdClienteTipoTitular.HasValue))
            return idsClientes;

        var resultado = new List<Guid>();
        if (request.IdClienteTipoContratante.HasValue)
            resultado.Add(request.IdClienteTipoContratante.Value);
        if (request.IdClienteTipoTitular.HasValue && request.IdClienteTipoTitular != request.IdClienteTipoContratante)
            resultado.Add(request.IdClienteTipoTitular.Value);
        
        return resultado;
    }

    /// <summary>
    /// Construye el request para consultar ventas
    /// Aplica lógica de negocio para determinar filtros automáticos (como estado COMPLETADO)
    /// </summary>
    /// <param name="request">Request original con todos los filtros</param>
    /// <param name="idInterviniente">Identificador del interviniente resuelto</param>
    /// <param name="idsClientes">Lista de identificadores de clientes resueltos</param>
    /// <returns>Tupla con el request construido y el ID de compañía a usar como filtro</returns>
    private static (ConsultarVentasRequest request, Guid? idCompaniaFiltro) ConstruirConsultarVentasRequest(
        ConsultarVentasCompletasRequest request,
        Guid? idInterviniente,
        List<Guid>? idsClientes)
    {
        var buscaPorNumeroIdentificacion = !string.IsNullOrWhiteSpace(request.NumeroIdentificacion);
        var usarFiltroInterviniente = request.IdInterviniente.HasValue && !buscaPorNumeroIdentificacion;
        Guid? idCompaniaFiltro = buscaPorNumeroIdentificacion ? null : request.IdCompania;

        // Determinar el estado a filtrar
        // Si se consulta por cliente (IdsClientes) o por número de identificación y no se especifica un estado,
        // automáticamente filtrar por estado COMPLETADO
        var idCatEstadoFiltro = request.IdCatEstado;
        var consultaPorCliente = idsClientes != null && idsClientes.Count > 0;
        
        if ((consultaPorCliente || buscaPorNumeroIdentificacion) && string.IsNullOrWhiteSpace(idCatEstadoFiltro))
        {
            idCatEstadoFiltro = "COMPLETADO";
        }

        var consultarVentasRequest = new ConsultarVentasRequest(
            IdCompania: idCompaniaFiltro,
            IdVentas: request.IdVentas,
            IdCliente: null,
            IdsClientes: idsClientes,
            IdInterviniente: usarFiltroInterviniente ? idInterviniente : null,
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
            FechaCreacionHasta: request.FechaCreacionHasta);

        return (consultarVentasRequest, idCompaniaFiltro);
    }

    /// <summary>
    /// Construye la lista de ventas completas con sus relaciones
    /// Itera sobre cada venta y carga todas sus relaciones (documentos, inmuebles, titular, contratante, etc.)
    /// </summary>
    /// <param name="ventas">Lista de ventas básicas obtenidas de la consulta inicial</param>
    /// <param name="request">Request con filtros adicionales para documentos e inmuebles</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>Lista de ventas completas con todas sus relaciones cargadas</returns>
    private async Task<List<VentaCompletaDto>> ConstruirVentasCompletasAsync(
        List<VentaDto> ventas,
        ConsultarVentasCompletasRequest request,
        CancellationToken cancellationToken)
    {
        var ventasCompletas = new List<VentaCompletaDto>();
        foreach (var ventaDto in ventas)
        {
            var ventaCompleta = await ConstruirVentaCompletaAsync(ventaDto, request, cancellationToken);
            if (ventaCompleta != null)
                ventasCompletas.Add(ventaCompleta);
        }
        return ventasCompletas;
    }

    /// <summary>
    /// Construye la respuesta final con o sin paginación
    /// Determina si debe incluir metadatos de paginación basado en los parámetros proporcionados
    /// </summary>
    /// <param name="ventasCompletas">Lista de ventas completas a incluir en la respuesta</param>
    /// <param name="totalRegistrosOriginal">Total de registros de la consulta original (puede ser null)</param>
    /// <param name="pagina">Número de página solicitado (opcional)</param>
    /// <param name="tamanoPagina">Tamaño de página solicitado (opcional)</param>
    /// <returns>Respuesta con paginación si se proporcionaron página y tamaño, sin paginación en caso contrario</returns>
    private static RespuestaConsultaRepositorio<VentaCompletaDto> ConstruirRespuestaFinal(
        List<VentaCompletaDto> ventasCompletas,
        int? totalRegistrosOriginal,
        int? pagina,
        int? tamanoPagina)
    {
        if (pagina.HasValue && tamanoPagina.HasValue)
        {
            return RespuestaConsultaRepositorio<VentaCompletaDto>.ConPaginacion(
                datos: ventasCompletas,
                totalRegistros: totalRegistrosOriginal ?? ventasCompletas.Count,
                pagina: pagina.Value,
                tamanoPagina: tamanoPagina.Value);
        }
        return RespuestaConsultaRepositorio<VentaCompletaDto>.SinPaginacion(ventasCompletas);
    }

    /// <summary>
    /// Resuelve todos los IdsClientes asociados a un número de identificación o nombres/apellidos
    /// Busca TODOS los intervinientes que coincidan (por número de identificación exacto, parcial o nombres/apellidos) y TODOS sus clientes
    /// También maneja el caso cuando se proporciona IdInterviniente directamente
    /// </summary>
    /// <param name="request">Request que puede contener NumeroIdentificacion o IdInterviniente</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>Tupla con el identificador del interviniente (primer encontrado) y la lista de todos los IDs de clientes asociados</returns>
    /// <exception cref="Exception">Se lanza cuando ocurre un error durante la búsqueda de intervinientes o clientes</exception>
    private async Task<(Guid? idInterviniente, List<Guid>? idsClientes)> ResolverIntervinienteYClientesAsync(
        ConsultarVentasCompletasRequest request,
        CancellationToken cancellationToken)
    {
        Guid? idInterviniente = request.IdInterviniente;
        List<Guid>? idsClientes = null;

        // Buscar por número de identificación o nombres/apellidos: obtener TODOS los intervinientes que coincidan
        // La búsqueda incluye: número de identificación exacto, número de identificación parcial (LIKE) y nombres/apellidos (LIKE)
        if (!string.IsNullOrWhiteSpace(request.NumeroIdentificacion))
        {
            try
            {
                var idsIntervinientes = await BuscarTodosIntervinientesPorNumeroAsync(
                    request.NumeroIdentificacion,
                    request.IdCompania,
                    cancellationToken);

                _loggerEventGrid.Info("Búsqueda de intervinientes por número de identificación o nombres completada", 
                    new Dictionary<string, string> 
                    { 
                        { CLAVE_LOG_NUMERO_IDENTIFICACION, request.NumeroIdentificacion },
                        { "CantidadIntervinientes", idsIntervinientes.Count.ToString() }
                    });

                if (idsIntervinientes.Count > 0)
                {
                    // Tomar el primer interviniente para referencia (compatibilidad)
                    idInterviniente = idsIntervinientes[0];
                    
                    // Buscar TODOS los clientes de TODOS los intervinientes
                    idsClientes = new List<Guid>();
                    foreach (var idInterv in idsIntervinientes)
                    {
                        var filtrosCliente = new ConsultarClientesFiltros(IdInterviniente: idInterv);
                        var clientes = await _repositoriosCliente.ClienteRepositorio.ConsultarTodosAsync(filtrosCliente, cancellationToken);
                        var clientesActivos = clientes.Where(c => c.Activo).Select(c => c.IdClientes);
                        idsClientes.AddRange(clientesActivos);
                    }
                    
                    // Eliminar duplicados
                    idsClientes = idsClientes.Distinct().ToList();

                    _loggerEventGrid.Info("Búsqueda de clientes asociados completada", 
                        new Dictionary<string, string> 
                        { 
                            { CLAVE_LOG_NUMERO_IDENTIFICACION, request.NumeroIdentificacion },
                            { "CantidadClientes", idsClientes.Count.ToString() }
                        });
                }
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Error("Error al buscar intervinientes o clientes por número de identificación o nombres", ex,
                    new Dictionary<string, string> 
                    { 
                        { CLAVE_LOG_NUMERO_IDENTIFICACION, request.NumeroIdentificacion }
                    });
                throw;
            }
        }
        // Si se proporcionó IdInterviniente directamente
        else if (idInterviniente.HasValue)
        {
            var filtrosCliente = new ConsultarClientesFiltros(IdInterviniente: idInterviniente.Value);
            var clientes = await _repositoriosCliente.ClienteRepositorio.ConsultarTodosAsync(filtrosCliente, cancellationToken);
            
            if (clientes.Count != 0)
            {
                idsClientes = clientes.Where(c => c.Activo).Select(c => c.IdClientes).ToList();
            }
        }

        return (idInterviniente, idsClientes);
    }

    /// <summary>
    /// Busca TODOS los intervinientes por número de identificación o por nombres/apellidos
    /// Usa el filtro TextoBusquedaCombinada del repositorio que busca por número exacto, número LIKE y nombres/apellidos
    /// (puede haber duplicados en la base de datos)
    /// </summary>
    /// <param name="textoBusqueda">Texto a buscar (número de identificación o nombres/apellidos)</param>
    /// <param name="idCompania">ID de compañía del usuario para restringir la búsqueda</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>Lista de identificadores únicos de todos los intervinientes que coinciden con el texto de búsqueda</returns>
    private async Task<List<Guid>> BuscarTodosIntervinientesPorNumeroAsync(
        string textoBusqueda,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        // Usar el filtro TextoBusquedaCombinada del repositorio; restringir por IdCompania del token
        var filtros = new ConsultarIntervinientesFiltros(
            IdCompania: idCompania,
            TextoBusquedaCombinada: textoBusqueda.Trim());

        var intervinientes = await _repositoriosCliente.IntervinienteRepositorio.ConsultarTodosAsync(
            filtros,
            cancellationToken);

        return intervinientes
            .Select(p => p.IdIntervinientes)
            .ToList();
    }

    /// <summary>
    /// Crea una respuesta vacía con estructura de paginación apropiada
    /// </summary>
    /// <param name="pagina">Número de página para la respuesta vacía (opcional)</param>
    /// <param name="tamanoPagina">Tamaño de página para la respuesta vacía (opcional)</param>
    /// <returns>Respuesta vacía con paginación si se proporcionaron parámetros, sin paginación en caso contrario</returns>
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
    /// Carga documentos, inmuebles, titular, contratante, facturación y contactos
    /// Aplica filtros adicionales y valida si la venta debe incluirse en los resultados
    /// </summary>
    /// <param name="ventaDto">DTO básico de la venta a completar</param>
    /// <param name="request">Request con filtros adicionales para documentos e inmuebles</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>Venta completa con todas sus relaciones si cumple los filtros, null en caso contrario</returns>
    private async Task<VentaCompletaDto?> ConstruirVentaCompletaAsync(
        VentaDto ventaDto,
        ConsultarVentasCompletasRequest request,
        CancellationToken cancellationToken)
    {
        var documentos = await CargarDocumentosAsync(ventaDto.IdVentas, request, cancellationToken);
        var inmuebles = await CargarInmueblesAsync(ventaDto.IdVentas, request, cancellationToken);

        // Validar si la venta debe incluirse según los filtros
        if (!DebeIncluirVenta(request, documentos, inmuebles))
        {
            return null;
        }

        var titular = await _cargaHelper.CargarTitularAsync(ventaDto.IdClienteTipoTitular, cancellationToken);
        var contratante = await _cargaHelper.CargarContratanteAsync(ventaDto.IdClienteTipoContratante, cancellationToken);
        var facturacion = await _cargaHelper.CargarFacturacionAsync(ventaDto.IdIntervinienteTipoFacturacion, cancellationToken);
        var contactos = await _cargaHelper.CargarContactosAsync(ventaDto.IdClienteTipoContratante, cancellationToken);

        return new VentaCompletaDto(
            Venta: ventaDto,
            Titular: titular,
            Contratante: contratante,
            Facturacion: facturacion,
            MetodosPago: new List<MetodoPagoDto>(), // Lista vacía ya que la tabla fue eliminada
            Documentos: documentos,
            Inmuebles: inmuebles,
            Contactos: contactos);
    }


    /// <summary>
    /// Carga los documentos de una venta aplicando los filtros del request
    /// </summary>
    /// <param name="idVentas">Identificador único de la venta</param>
    /// <param name="request">Request con filtros opcionales para documentos (tipo, estado, certificado, etc.)</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>Lista de documentos que cumplen con los filtros especificados. Retorna lista vacía si no hay documentos o si ocurre un error</returns>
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
    /// Carga los inmuebles de una venta aplicando los filtros del request
    /// </summary>
    /// <param name="idVentas">Identificador único de la venta</param>
    /// <param name="request">Request con filtros opcionales para inmuebles (tipo de bien, provincia, ciudad, sector, validaciones)</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>Lista de inmuebles filtrados y convertidos a DTOs</returns>
    private async Task<List<InmuebleDto>> CargarInmueblesAsync(
        Guid idVentas,
        ConsultarVentasCompletasRequest request,
        CancellationToken cancellationToken)
    {
        var inmueblesEntidades = await _repositoriosCliente.InmuebleRepositorio.ObtenerTodosPorIdVentasAsync(
            idVentas,
            cancellationToken);

        var inmueblesFiltrados = FiltrarInmuebles(inmueblesEntidades, request);

        return inmueblesFiltrados.Select(VentaCompletaHelper.ConvertirInmuebleADto).ToList();
    }

    /// <summary>
    /// Filtra inmuebles según los criterios del request
    /// Aplica filtros por tipo de bien, provincia, ciudad, sector y validaciones
    /// </summary>
    /// <param name="inmuebles">Colección de inmuebles a filtrar</param>
    /// <param name="request">Request con los criterios de filtrado</param>
    /// <returns>Colección filtrada de inmuebles que cumplen con los criterios especificados</returns>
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
    /// Determina si una venta debe incluirse según los filtros aplicados
    /// Excluye la venta si hay filtros de documentos/inmuebles y no se encontraron resultados
    /// </summary>
    /// <param name="request">Request con los filtros aplicados</param>
    /// <param name="documentos">Lista de documentos encontrados para la venta</param>
    /// <param name="inmuebles">Lista de inmuebles encontrados para la venta</param>
    /// <returns>True si la venta debe incluirse en los resultados, False si debe excluirse por no cumplir filtros</returns>
    private static bool DebeIncluirVenta(
        ConsultarVentasCompletasRequest request,
        List<DocumentoDto> documentos,
        List<InmuebleDto> inmuebles)
    {
        // Nota: El filtro por IdCatTipoMetodoPago fue eliminado ya que la tabla Ventas.MetodosPago fue eliminada

        if (TieneFiltrosDocumentos(request) && documentos.Count == 0)
            return false;

        if (TieneFiltrosInmuebles(request) && inmuebles.Count == 0)
            return false;

        return true;
    }

    /// <summary>
    /// Verifica si el request tiene filtros de documentos aplicados
    /// </summary>
    /// <param name="request">Request a verificar</param>
    /// <returns>True si el request contiene al menos un filtro de documentos, False en caso contrario</returns>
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
    /// Verifica si el request tiene filtros de inmuebles aplicados
    /// </summary>
    /// <param name="request">Request a verificar</param>
    /// <returns>True si el request contiene al menos un filtro de inmuebles, False en caso contrario</returns>
    private static bool TieneFiltrosInmuebles(ConsultarVentasCompletasRequest request)
    {
        return !string.IsNullOrWhiteSpace(request.IdCatTipoBien) ||
               !string.IsNullOrWhiteSpace(request.IdCatProvincia) ||
               !string.IsNullOrWhiteSpace(request.IdCatCiudad) ||
               !string.IsNullOrWhiteSpace(request.Sector) ||
               request.CumpleValidaciones.HasValue;
    }

}
