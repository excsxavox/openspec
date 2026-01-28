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
    private const string CLAVE_LOG_NUMERO_IDENTIFICACION = "NumeroIdentificacion";
    
    private readonly ConsultarVentasCasoDeUso _consultarVentasCasoDeUso;
    private readonly ConsultarDocumentosCasoDeUso _consultarDocumentosCasoDeUso;
    private readonly IInmuebleRepositorio _inmuebleRepositorio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public ConsultarVentasCompletasCasoDeUso(
        ConsultarVentasCasoDeUso consultarVentasCasoDeUso,
        ConsultarDocumentosCasoDeUso consultarDocumentosCasoDeUso,
        IInmuebleRepositorio inmuebleRepositorio,
        IClienteRepositorio clienteRepositorio,
        IIntervinienteRepositorio intervinienteRepositorio,
        ILoggerPort loggerEventGrid)
    {
        _consultarVentasCasoDeUso = consultarVentasCasoDeUso ?? throw new ArgumentNullException(nameof(consultarVentasCasoDeUso));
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
    /// </summary>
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
    /// </summary>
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
    /// </summary>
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
    /// </summary>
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
    /// </summary>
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
    /// </summary>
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
                        var clientes = await _clienteRepositorio.ConsultarTodosAsync(filtrosCliente, cancellationToken);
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
            var clientes = await _clienteRepositorio.ConsultarTodosAsync(filtrosCliente, cancellationToken);
            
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
    private async Task<List<Guid>> BuscarTodosIntervinientesPorNumeroAsync(
        string textoBusqueda,
        CancellationToken cancellationToken)
    {
        // Usar el filtro TextoBusquedaCombinada del repositorio que maneja toda la lógica de búsqueda
        var filtros = new ConsultarIntervinientesFiltros(
            IdCompania: null, // Buscar en todas las compañías
            TextoBusquedaCombinada: textoBusqueda.Trim());

        var intervinientes = await _intervinienteRepositorio.ConsultarTodosAsync(
            filtros,
            cancellationToken);

        return intervinientes
            .Select(p => p.IdIntervinientes)
            .ToList();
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
        var documentos = await CargarDocumentosAsync(ventaDto.IdVentas, request, cancellationToken);
        var inmuebles = await CargarInmueblesAsync(ventaDto.IdVentas, request, cancellationToken);

        // Validar si la venta debe incluirse según los filtros
        if (!DebeIncluirVenta(request, documentos, inmuebles))
        {
            return null;
        }

        var titular = await CargarTitularAsync(ventaDto.IdClienteTipoTitular, cancellationToken);
        var contratante = await CargarContratanteAsync(ventaDto.IdClienteTipoContratante, cancellationToken);
        var facturacion = await CargarFacturacionAsync(ventaDto.IdIntervinienteTipoFacturacion, cancellationToken);

        return new VentaCompletaDto(
            Venta: ventaDto,
            Titular: titular,
            Contratante: contratante,
            Facturacion: facturacion,
            MetodosPago: new List<MetodoPagoDto>(), // Lista vacía ya que la tabla fue eliminada
            Documentos: documentos,
            Inmuebles: inmuebles);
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
            DetalleEstructura: inmueble.DetalleEstructura,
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
                Celular: intervinienteTitular.Celular,
                // Datos del cliente
                IdCatGenero: clienteTitular.IdCatGenero,
                IdCatEstadoCivil: clienteTitular.IdCatEstadoCivil,
                IdCatNacionalidad: clienteTitular.IdCatNacionalidad,
                IdCatProvinciaNacimiento: clienteTitular.IdCatProvinciaNacimiento,
                FechaNacimiento: clienteTitular.FechaNacimiento,
                IdCatProvinciaResidencia: clienteTitular.IdCatProvinciaResidencia,
                IdCatCiudadResidencia: clienteTitular.IdCatCiudadResidencia,
                IdCatOcupacion: clienteTitular.IdCatOcupacion,
                NombreEmpresaTrabajo: clienteTitular.NombreEmpresaTrabajo,
                IdCatProvinciaTrabajo: clienteTitular.IdCatProvinciaTrabajo,
                IdCatCiudadTrabajo: clienteTitular.IdCatCiudadTrabajo,
                TelefonoTrabajo: clienteTitular.TelefonoTrabajo,
                // Datos adicionales del interviniente
                IdCatProvincia: intervinienteTitular.IdCatProvincia,
                IdCatCiudad: intervinienteTitular.IdCatCiudad,
                Direccion: intervinienteTitular.Direccion);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Carga la información del contratante
    /// </summary>
    private async Task<ContratanteDto?> CargarContratanteAsync(
        Guid idClienteContratante,
        CancellationToken cancellationToken)
    {
        try
        {
            var clienteContratante = await _clienteRepositorio.ObtenerPorIdAsync(
                idClienteContratante,
                cancellationToken);

            if (clienteContratante == null)
                return null;

            var intervinienteContratante = await _intervinienteRepositorio.ObtenerPorIdAsync(
                clienteContratante.IdIntervinientes,
                cancellationToken);

            if (intervinienteContratante == null)
                return null;

            var nombreCompleto = !string.IsNullOrWhiteSpace(intervinienteContratante.Nombres) ||
                                !string.IsNullOrWhiteSpace(intervinienteContratante.Apellidos)
                ? $"{intervinienteContratante.Nombres} {intervinienteContratante.Apellidos}".Trim()
                : intervinienteContratante.RazonSocial;

            return new ContratanteDto(
                IdClientes: clienteContratante.IdClientes,
                IdIntervinientes: intervinienteContratante.IdIntervinientes,
                NumeroIdentificacion: intervinienteContratante.NumeroIdentificacion,
                TipoIdentificacion: intervinienteContratante.IdCatTipoIdentificacion,
                Nombres: intervinienteContratante.Nombres,
                Apellidos: intervinienteContratante.Apellidos,
                NombreCompleto: nombreCompleto,
                RazonSocial: intervinienteContratante.RazonSocial,
                CorreoElectronico: intervinienteContratante.CorreoElectronico,
                Telefono: intervinienteContratante.Telefono,
                Celular: intervinienteContratante.Celular,
                // Datos del cliente
                IdCatGenero: clienteContratante.IdCatGenero,
                IdCatEstadoCivil: clienteContratante.IdCatEstadoCivil,
                IdCatNacionalidad: clienteContratante.IdCatNacionalidad,
                IdCatProvinciaNacimiento: clienteContratante.IdCatProvinciaNacimiento,
                FechaNacimiento: clienteContratante.FechaNacimiento,
                IdCatProvinciaResidencia: clienteContratante.IdCatProvinciaResidencia,
                IdCatCiudadResidencia: clienteContratante.IdCatCiudadResidencia,
                IdCatOcupacion: clienteContratante.IdCatOcupacion,
                NombreEmpresaTrabajo: clienteContratante.NombreEmpresaTrabajo,
                IdCatProvinciaTrabajo: clienteContratante.IdCatProvinciaTrabajo,
                IdCatCiudadTrabajo: clienteContratante.IdCatCiudadTrabajo,
                TelefonoTrabajo: clienteContratante.TelefonoTrabajo,
                // Datos adicionales del interviniente
                IdCatProvincia: intervinienteContratante.IdCatProvincia,
                IdCatCiudad: intervinienteContratante.IdCatCiudad,
                Direccion: intervinienteContratante.Direccion);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Carga la información del facturador
    /// </summary>
    private async Task<FacturacionDto?> CargarFacturacionAsync(
        Guid idIntervinienteFacturacion,
        CancellationToken cancellationToken)
    {
        try
        {
            var intervinienteFacturacion = await _intervinienteRepositorio.ObtenerPorIdAsync(
                idIntervinienteFacturacion,
                cancellationToken);

            if (intervinienteFacturacion == null)
                return null;

            var nombreCompleto = !string.IsNullOrWhiteSpace(intervinienteFacturacion.Nombres) ||
                                !string.IsNullOrWhiteSpace(intervinienteFacturacion.Apellidos)
                ? $"{intervinienteFacturacion.Nombres} {intervinienteFacturacion.Apellidos}".Trim()
                : intervinienteFacturacion.RazonSocial;

            return new FacturacionDto(
                IdIntervinientes: intervinienteFacturacion.IdIntervinientes,
                NumeroIdentificacion: intervinienteFacturacion.NumeroIdentificacion,
                TipoIdentificacion: intervinienteFacturacion.IdCatTipoIdentificacion,
                Nombres: intervinienteFacturacion.Nombres,
                Apellidos: intervinienteFacturacion.Apellidos,
                NombreCompleto: nombreCompleto,
                RazonSocial: intervinienteFacturacion.RazonSocial,
                CorreoElectronico: intervinienteFacturacion.CorreoElectronico,
                Telefono: intervinienteFacturacion.Telefono,
                Celular: intervinienteFacturacion.Celular);
        }
        catch (Exception)
        {
            return null;
        }
    }
}
