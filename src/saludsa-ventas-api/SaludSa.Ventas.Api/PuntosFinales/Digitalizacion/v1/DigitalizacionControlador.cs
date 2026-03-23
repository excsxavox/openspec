using System.Linq;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Api.PuntosFinales.Venta.v1;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Excepciones;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Puertos;

namespace SaludSa.Ventas.Api.PuntosFinales.Digitalizacion.v1;

/// <summary>
/// Controlador para operaciones de digitalización (consulta de ventas, documentos por venta, crear y eliminar documentos).
/// Respeta arquitectura hexagonal: solo adapta HTTP al contrato del Core y delega en el puerto
/// <see cref="IConsultarDigitalizacionCasoDeUso"/> para la consulta de ventas; la orquestación (filtros, catálogos, enriquecimiento)
/// vive en el caso de uso dentro de Core.
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1/digitalizacion")]
[Produces("application/json")]
public class DigitalizacionControlador : VentasControladorBase
{
    private const string ContentTypePdf = "application/pdf";
    private const string ClaveLogIdVenta = "IdVenta";
    private readonly IConsultarDigitalizacionCasoDeUso _consultarDigitalizacionCasoDeUso;
    private readonly IObtenerNombreArchivoPorIdVentaCasoDeUso _obtenerNombreArchivoPorIdVentaCasoDeUso;
    private readonly IObtenerIdContratoAffinityPorIdVentaCasoDeUso _obtenerIdContratoAffinityPorIdVentaCasoDeUso;
    private readonly ConsultarDocumentosCasoDeUso _consultarDocumentosCasoDeUso;
    private readonly CrearDocumentoCasoDeUso _crearDocumentoCasoDeUso;
    private readonly EliminarDocumentoCasoDeUso _eliminarDocumentoCasoDeUso;
    private readonly IObtenerPdfDocumentoPorIdDocumentoCasoDeUso _obtenerPdfDocumentoPorIdDocumentoCasoDeUso;
    private readonly ICrearEstructuraCarpetasBlobDigitalizacionCasoDeUso _crearEstructuraCarpetasBlobDigitalizacionCasoDeUso;

    /// <summary>
    /// Inicializa el controlador de digitalización inyectando el puerto de consulta y los casos de uso de documentos.
    /// </summary>
    /// <param name="loggerEventGrid">Logger para eventos y errores</param>
    /// <param name="consultarDigitalizacionCasoDeUso">Puerto de entrada para consultar ventas de digitalización (Core)</param>
    /// <param name="obtenerNombreArchivoPorIdVentaCasoDeUso">Puerto para obtener nombre de archivo de digitalización por idVenta (gRPC Conexión Externa)</param>
    /// <param name="consultarDocumentosCasoDeUso">Caso de uso para consultar documentos por venta</param>
    /// <param name="crearDocumentoCasoDeUso">Caso de uso para crear documento asociado a una venta</param>
    /// <param name="eliminarDocumentoCasoDeUso">Caso de uso para eliminar (soft delete) un documento</param>
    /// <param name="obtenerPdfDocumentoPorIdDocumentoCasoDeUso">Caso de uso para descargar el PDF de un documento por ID</param>
    /// <param name="crearEstructuraCarpetasBlobDigitalizacionCasoDeUso">Caso de uso para crear la estructura virtual de carpetas en Blob Storage</param>
    public DigitalizacionControlador(
        ILoggerPort loggerEventGrid,
        IConsultarDigitalizacionCasoDeUso consultarDigitalizacionCasoDeUso,
        IObtenerNombreArchivoPorIdVentaCasoDeUso obtenerNombreArchivoPorIdVentaCasoDeUso,
        IObtenerIdContratoAffinityPorIdVentaCasoDeUso obtenerIdContratoAffinityPorIdVentaCasoDeUso,
        ConsultarDocumentosCasoDeUso consultarDocumentosCasoDeUso,
        CrearDocumentoCasoDeUso crearDocumentoCasoDeUso,
        EliminarDocumentoCasoDeUso eliminarDocumentoCasoDeUso,
        IObtenerPdfDocumentoPorIdDocumentoCasoDeUso obtenerPdfDocumentoPorIdDocumentoCasoDeUso,
        ICrearEstructuraCarpetasBlobDigitalizacionCasoDeUso crearEstructuraCarpetasBlobDigitalizacionCasoDeUso)
        : base(loggerEventGrid)
    {
        _consultarDigitalizacionCasoDeUso = consultarDigitalizacionCasoDeUso ?? throw new ArgumentNullException(nameof(consultarDigitalizacionCasoDeUso));
        _obtenerNombreArchivoPorIdVentaCasoDeUso = obtenerNombreArchivoPorIdVentaCasoDeUso ?? throw new ArgumentNullException(nameof(obtenerNombreArchivoPorIdVentaCasoDeUso));
        _obtenerIdContratoAffinityPorIdVentaCasoDeUso = obtenerIdContratoAffinityPorIdVentaCasoDeUso ?? throw new ArgumentNullException(nameof(obtenerIdContratoAffinityPorIdVentaCasoDeUso));
        _consultarDocumentosCasoDeUso = consultarDocumentosCasoDeUso ?? throw new ArgumentNullException(nameof(consultarDocumentosCasoDeUso));
        _crearDocumentoCasoDeUso = crearDocumentoCasoDeUso ?? throw new ArgumentNullException(nameof(crearDocumentoCasoDeUso));
        _eliminarDocumentoCasoDeUso = eliminarDocumentoCasoDeUso ?? throw new ArgumentNullException(nameof(eliminarDocumentoCasoDeUso));
        _obtenerPdfDocumentoPorIdDocumentoCasoDeUso = obtenerPdfDocumentoPorIdDocumentoCasoDeUso ?? throw new ArgumentNullException(nameof(obtenerPdfDocumentoPorIdDocumentoCasoDeUso));
        _crearEstructuraCarpetasBlobDigitalizacionCasoDeUso = crearEstructuraCarpetasBlobDigitalizacionCasoDeUso ?? throw new ArgumentNullException(nameof(crearEstructuraCarpetasBlobDigitalizacionCasoDeUso));
    }

    /// <summary>
    /// Consulta ventas para digitalización por query params (GET).
    /// Convierte la query a <see cref="ConsultarDigitalizacionSolicitud"/> y delega en <see cref="IConsultarDigitalizacionCasoDeUso"/>.
    /// </summary>
    /// <param name="parametros">Filtros desde query (idTenant, estados, fechaDesde, fechaHasta, pagina, tamanoPagina, grupos/productos/planes, region)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista paginada de ventas con cliente y número de certificado/cantidad de documentos</returns>
    /// <response code="200">Consulta exitosa</response>
    /// <response code="400">Error de validación o filtros</response>
    /// <response code="500">Error interno</response>
    [HttpGet("buscar")]
    [ProducesResponseType(typeof(RespuestaApi<RespuestaConsultaRepositorio<VentaConClienteDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarDigitalizacionGet(
        [FromQuery] ConsultarDigitalizacionParametrosQuery? parametros = null,
        CancellationToken cancellationToken = default)
    {
        parametros ??= new ConsultarDigitalizacionParametrosQuery();
        var request = new ConsultarDigitalizacionRequest(
            Sponsor: parametros.IdTenant?.ToString(),
            IdentificacionTitular: parametros.IdentificacionTitular,
            Documentos: parametros.Documentos,
            Estados: parametros.Estados?.Where(e => !string.IsNullOrWhiteSpace(e)).ToList(),
            GruposProducto: parametros.GruposProducto?.Where(g => !string.IsNullOrWhiteSpace(g)).Distinct().ToList(),
            Productos: parametros.Productos?.Where(p => !string.IsNullOrWhiteSpace(p)).Distinct().ToList(),
            Planes: parametros.Planes?.Where(pl => !string.IsNullOrWhiteSpace(pl)).Distinct().ToList(),
            Lugar: parametros.Lugar?.Length > 0 ? parametros.Lugar[0] : null,
            Lugares: parametros.Lugar?.Length > 0 ? parametros.Lugar : null,
            Asesor: parametros.Asesor,
            FechaDesde: parametros.FechaDesde,
            FechaHasta: parametros.FechaHasta);
        return await EjecutarConsultarDigitalizacionAsync(request, parametros.Pagina, parametros.TamanoPagina, cancellationToken);
    }

    /// <summary>
    /// Consulta ventas para digitalización con body (POST). Soporta FiltrosDinamicos (zonificación, estados, productos).
    /// Mapea el body a <see cref="ConsultarDigitalizacionSolicitud"/> y delega en <see cref="IConsultarDigitalizacionCasoDeUso"/>.
    /// </summary>
    /// <param name="request">Filtros en body (sponsor, identificacionTitular, estados, grupos/productos/planes, zona, region, lugar, fechas, FiltrosDinamicos)</param>
    /// <param name="pagina">Número de página (query)</param>
    /// <param name="tamanoPagina">Tamaño de página (query)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista paginada de ventas con cliente y número de certificado/cantidad de documentos</returns>
    /// <response code="200">Consulta exitosa</response>
    /// <response code="400">Error de validación o filtros</response>
    /// <response code="500">Error interno</response>
    [HttpPost("buscar")]
    [ProducesResponseType(typeof(RespuestaApi<RespuestaConsultaRepositorio<VentaConClienteDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarDigitalizacionPost(
        [FromBody] ConsultarDigitalizacionRequest? request = null,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        request ??= new ConsultarDigitalizacionRequest();
        return await EjecutarConsultarDigitalizacionAsync(request, pagina, tamanoPagina, cancellationToken);
    }

    /// <summary>
    /// Construye la solicitud del Core desde el request HTTP, resuelve idCompania (sponsor o token) y ejecuta el caso de uso.
    /// </summary>
    /// <param name="request">Request de la API (GET o POST ya normalizado)</param>
    /// <param name="pagina">Página de paginación</param>
    /// <param name="tamanoPagina">Tamaño de página</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado HTTP (OK, BadRequest o error general)</returns>
    private async Task<IActionResult> EjecutarConsultarDigitalizacionAsync(
        ConsultarDigitalizacionRequest request,
        int? pagina,
        int? tamanoPagina,
        CancellationToken cancellationToken)
    {
        try
        {
            var solicitud = MapRequestToSolicitud(request);
            Guid? idCompania = null;
            if (!string.IsNullOrEmpty(request.Sponsor) && Guid.TryParse(request.Sponsor, out var sponsorGuid))
                idCompania = sponsorGuid;
            else
                idCompania = User.ObtenerIdCompania();

            var resultado = await _consultarDigitalizacionCasoDeUso.EjecutarAsync(
                solicitud,
                idCompania,
                pagina,
                tamanoPagina,
                cancellationToken);

            return this.RespuestaDesdeRepositorio(resultado, "Digitalización consultada exitosamente");
        }
        catch (OperationCanceledException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            return ManejarErrorAutorizacion(ex, "consultar digitalización");
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            if (ex is UnauthorizedAccessException uex)
                return ManejarErrorAutorizacion(uex, "consultar digitalización");
            return ManejarErrorGeneral(ex, "consultar digitalización");
        }
    }

    /// <summary>
    /// Convierte el request de la API a <see cref="ConsultarDigitalizacionSolicitud"/> del Core.
    /// Extrae zonificación (zona, lugar) y listas (estados, grupos, productos, planes) desde campos explícitos y FiltrosDinamicos.
    /// </summary>
    /// <param name="request">Request HTTP (query o body con FiltrosDinamicos opcional)</param>
    /// <returns>Solicitud lista para el caso de uso</returns>
    private static ConsultarDigitalizacionSolicitud MapRequestToSolicitud(ConsultarDigitalizacionRequest request)
    {
        var idLugar = FiltrosZonificacionDigitalizacionHelper.ExtraerIdLugar(request);
        var estados = ObtenerCodigosEstadoDesdeRequest(request);
        var grupos = FiltrosZonificacionDigitalizacionHelper.ExtraerValoresGruposProducto(request)
            .Select(x => x?.ToString())
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Cast<string>()
            .Distinct()
            .ToList();
        var productos = FiltrosZonificacionDigitalizacionHelper.ExtraerValoresProductos(request)
            .Select(x => x?.ToString())
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Cast<string>()
            .Distinct()
            .ToList();
        var planes = FiltrosZonificacionDigitalizacionHelper.ExtraerValoresPlanes(request)
            .Select(x => x?.ToString())
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Cast<string>()
            .Distinct()
            .ToList();

        var lugarUnico = idLugar?.ToString() ?? request.Lugar;
        var lugaresLista = request.Lugares?.Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().ToList();
        if (!string.IsNullOrWhiteSpace(lugarUnico) && (lugaresLista == null || lugaresLista.Count == 0))
            lugaresLista = new List<string> { lugarUnico };
        else if (!string.IsNullOrWhiteSpace(lugarUnico) && !lugaresLista!.Contains(lugarUnico))
            lugaresLista.Add(lugarUnico);

        return new ConsultarDigitalizacionSolicitud(
            Sponsor: request.Sponsor,
            IdentificacionTitular: request.IdentificacionTitular,
            Estados: estados.Count > 0 ? estados : null,
            Documentos: request.Documentos,
            GruposProducto: grupos.Count > 0 ? grupos : null,
            Productos: productos.Count > 0 ? productos : null,
            Planes: planes.Count > 0 ? planes : null,
            Lugar: lugarUnico,
            Lugares: lugaresLista?.Count > 0 ? lugaresLista : null,
            Asesor: request.Asesor,
            FechaDesde: request.FechaDesde,
            FechaHasta: request.FechaHasta);
    }

    /// <summary>
    /// Obtiene los códigos de estado desde el request: lista explícita Estados o FiltrosDinamicos.estados.
    /// </summary>
    private static List<string> ObtenerCodigosEstadoDesdeRequest(ConsultarDigitalizacionRequest request)
    {
        if (request.Estados != null && request.Estados.Any())
        {
            return request.Estados
                .Where(e => !string.IsNullOrWhiteSpace(e))
                .Select(e => e!.Trim())
                .Distinct()
                .ToList();
        }
        return FiltrosZonificacionDigitalizacionHelper.ExtraerEstadosDesdeFiltrosDinamicos(request.FiltrosDinamicos);
    }

    /// <summary>
    /// Crea en Blob Storage una carpeta raíz (nombre enviado por el cliente) con subcarpetas ACTUALIZADOS, DESTINO y ELIMINADOS.
    /// Se materializan con blobs marcador de tamaño cero; si ya existen, no falla (idempotente).
    /// </summary>
    /// <param name="solicitud">Cuerpo con <c>nombreCarpetaRaiz</c> (se sanitiza: sin barras ni caracteres inválidos).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Rutas de marcadores creados y los que ya existían.</returns>
    [HttpPost("estructura-blob")]
    [ProducesResponseType(typeof(RespuestaApi<CrearEstructuraCarpetasBlobDigitalizacionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CrearEstructuraBlobDigitalizacion(
        [FromBody] CrearEstructuraCarpetasBlobDigitalizacionRequest? solicitud,
        CancellationToken cancellationToken = default)
    {
        if (solicitud == null || string.IsNullOrWhiteSpace(solicitud.NombreCarpetaRaiz))
        {
            return this.BadRequest(
                "Solicitud inválida",
                new List<string> { "Se requiere el cuerpo JSON con el campo nombreCarpetaRaiz." });
        }

        try
        {
            var resultado = await _crearEstructuraCarpetasBlobDigitalizacionCasoDeUso.EjecutarAsync(solicitud, cancellationToken);
            if (resultado.EsFallido)
            {
                return this.BadRequest("No se pudo crear la estructura", resultado.Errores);
            }

            return this.Ok(resultado.Valor!, "Estructura de carpetas creada o verificada exitosamente");
        }
        catch (Exception ex)
        {
            if (ex is UnauthorizedAccessException uex)
            {
                return ManejarErrorAutorizacion(uex, "crear estructura blob digitalización");
            }

            return ManejarErrorGeneral(ex, "crear estructura blob digitalización");
        }
    }

    /// <summary>
    /// Obtiene el nombre de archivo de digitalización para una venta (vía gRPC a Conexión Externa).
    /// </summary>
    /// <param name="idVenta">ID de la venta</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Objeto con NombreArchivo si la venta tiene IdContratoAffinity y el servicio externo retorna valor; null en caso contrario</returns>
    [HttpGet("ventas/{idVenta}/nombre-archivo")]
    [ProducesResponseType(typeof(RespuestaApi<ObtenerNombreArchivoPorIdVentaResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerNombreArchivoPorIdVenta(
        [FromRoute] Guid idVenta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var resultado = await _obtenerNombreArchivoPorIdVentaCasoDeUso.EjecutarAsync(idVenta, cancellationToken);
            return this.Ok(resultado, "Nombre de archivo consultado");
        }
        catch (Exception ex)
        {
            if (ex is UnauthorizedAccessException uex)
                return ManejarErrorAutorizacion(uex, "consultar nombre de archivo");
            return ManejarErrorGeneral(ex, "consultar nombre de archivo de digitalización",
                new Dictionary<string, string> { { ClaveLogIdVenta, idVenta.ToString() } });
        }
    }

    /// <summary>
    /// Obtiene el IdContratoAffinity asociado a una venta.
    /// </summary>
    /// <param name="idVenta">ID de la venta.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Objeto con IdContratoAffinity; null si la venta no existe o no tiene contrato Affinity.</returns>
    [HttpGet("ventas/{idVenta}/contrato-affinity")]
    [ProducesResponseType(typeof(RespuestaApi<ObtenerIdContratoAffinityPorIdVentaResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerIdContratoAffinityPorIdVenta(
        [FromRoute] Guid idVenta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var resultado = await _obtenerIdContratoAffinityPorIdVentaCasoDeUso.EjecutarAsync(idVenta, cancellationToken);
            return this.Ok(resultado, "IdContratoAffinity consultado");
        }
        catch (Exception ex)
        {
            if (ex is UnauthorizedAccessException uex)
            {
                return ManejarErrorAutorizacion(uex, "consultar IdContratoAffinity por venta");
            }

            return ManejarErrorGeneral(
                ex,
                "consultar IdContratoAffinity por venta",
                new Dictionary<string, string> { { ClaveLogIdVenta, idVenta.ToString() } });
        }
    }

    /// <summary>
    /// Obtiene los documentos asociados a una venta específica
    /// </summary>
    /// <param name="idVenta">ID de la venta</param>
    /// <param name="pagina">Número de página para paginación (opcional)</param>
    /// <param name="tamanoPagina">Tamaño de página para paginación (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de documentos asociados a la venta</returns>
    [HttpGet("ventas/{idVenta}/documentos")]
    [ProducesResponseType(typeof(RespuestaApi<RespuestaConsultaRepositorio<DocumentoDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarDocumentosPorVenta(
        [FromRoute] Guid idVenta,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ConsultarDocumentosRequest(
                IdVentas: idVenta,
                IdCatTipoDocumento: null,
                IdCatEstadoDocumento: null,
                NumeroCertificado: null,
                IdGeneradoPorUsuario: null,
                FechaGeneracionDesde: null,
                FechaGeneracionHasta: null);

            var resultado = await _consultarDocumentosCasoDeUso.EjecutarAsync(
                request,
                pagina,
                tamanoPagina,
                cancellationToken);

            return this.RespuestaDesdeRepositorio(resultado, "Documentos consultados exitosamente");
        }
        catch (Exception ex)
        {
            if (ex is UnauthorizedAccessException uex)
                return ManejarErrorAutorizacion(uex, "consultar documentos");
            return ManejarErrorGeneral(ex, "consultar documentos de la venta",
                new Dictionary<string, string> { { ClaveLogIdVenta, idVenta.ToString() } });
        }
    }

    /// <summary>
    /// Crea un nuevo documento asociado a una venta (con archivo)
    /// </summary>
    /// <param name="idVenta">ID de la venta</param>
    /// <param name="formRequest">Datos del formulario con el archivo y metadatos</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Documento creado</returns>
    [HttpPost("ventas/{idVenta}/documentos")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(RespuestaApi<CrearDocumentoResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CrearDocumento(
        [FromRoute] Guid idVenta,
        [FromForm] CrearDocumentoFormRequest formRequest,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (formRequest?.Archivo == null || formRequest.Archivo.Length == 0)
            {
                return this.BadRequest("Error al crear documento", new List<string> { "El archivo es requerido" });
            }

            // Obtener ID del usuario desde el token JWT
            Guid idUsuario;
            string usuarioAuditoria;
            try
            {
                idUsuario = User.ObtenerIdUsuario();
                usuarioAuditoria = idUsuario.ToString();
            }
            catch (UnauthorizedAccessException)
            {
                return ManejarErrorAutorizacion(new UnauthorizedAccessException("No se pudo obtener el ID del usuario"), "crear documento");
            }

            // Leer el contenido del archivo
            byte[] contenidoArchivo;
            using (var memoryStream = new MemoryStream())
            {
                await formRequest.Archivo.CopyToAsync(memoryStream, cancellationToken);
                contenidoArchivo = memoryStream.ToArray();
            }

            // Obtener extensión del archivo
            var extension = Path.GetExtension(formRequest.Archivo.FileName).TrimStart('.');

            // Crear request con el contenido del archivo (valores por defecto si tipo y estado no se proporcionan)
            var idCatTipoDocumento = string.IsNullOrWhiteSpace(formRequest.IdCatTipoDocumento)
                ? ValoresConstantes.IdCatTipoDocumentoDigitalizacion
                : formRequest.IdCatTipoDocumento;
            var idCatEstadoDocumento = string.IsNullOrWhiteSpace(formRequest.IdCatEstadoDocumento)
                ? ValoresConstantes.IdCatEstadoDocumentoCargado
                : formRequest.IdCatEstadoDocumento;

            var request = new CrearDocumentoRequest(
                IdVentas: idVenta,
                IdCatTipoDocumento: idCatTipoDocumento,
                NumeroCertificado: formRequest.NumeroCertificado,
                Repositorio: null, // Se generará al subir a blob storage
                NombreArchivo: formRequest.Archivo.FileName,
                Extension: extension,
                Tamanio: (int)formRequest.Archivo.Length,
                IdCatEstadoDocumento: idCatEstadoDocumento,
                IdGeneradoPorUsuario: idUsuario,
                FechaGeneracion: DateTime.UtcNow,
                ReferenciaExterna: formRequest.ReferenciaExterna,
                IdContratoAffinity: formRequest.IdContratoAffinity,
                CodigoDigitalizacion: formRequest.CodigoDigitalizacion,
                ContenidoArchivo: contenidoArchivo);

            var resultado = await _crearDocumentoCasoDeUso.EjecutarAsync(
                request,
                usuarioAuditoria,
                cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest("Error al crear documento", resultado.Errores);
            }

            return this.Created(resultado.Valor, "Documento creado exitosamente");
        }
        catch (Exception ex)
        {
            if (ex is UnauthorizedAccessException uex)
                return ManejarErrorAutorizacion(uex, "crear documento");
            return ManejarErrorGeneral(ex, "crear documento",
                new Dictionary<string, string> { { ClaveLogIdVenta, idVenta.ToString() } });
        }
    }

    /// <summary>
    /// Descarga el archivo (PDF) de un documento por su ID.
    /// </summary>
    /// <param name="idDocumento">ID del documento a descargar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Archivo PDF (Content-Disposition: attachment)</returns>
    [HttpGet("documentos/{idDocumento}/descargar")]
    [Produces("application/pdf", "application/json")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DescargarDocumento(
        [FromRoute] Guid idDocumento,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var resultado = await _obtenerPdfDocumentoPorIdDocumentoCasoDeUso.EjecutarAsync(idDocumento, cancellationToken);
            return File(resultado.Contenido, ContentTypePdf, resultado.NombreArchivo);
        }
        catch (DocumentoNoEncontradoException ex)
        {
            return this.NotFound(ex.Message);
        }
        catch (PdfNoDisponibleException ex)
        {
            return new ObjectResult(RespuestaApi.Error(503, ex.Message, (List<string>?)null))
            {
                StatusCode = 503
            };
        }
        catch (UnauthorizedAccessException ex)
        {
            return ManejarErrorAutorizacion(ex, "descargar documento");
        }
        catch (Exception ex)
        {
            return ManejarErrorGeneral(ex, "descargar documento",
                new Dictionary<string, string> { { "IdDocumento", idDocumento.ToString() } });
        }
    }

    /// <summary>
    /// Elimina (soft delete) un documento
    /// </summary>
    /// <param name="idDocumento">ID del documento a eliminar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Confirmación de eliminación</returns>
    [HttpDelete("documentos/{idDocumento}")]
    [ProducesResponseType(typeof(RespuestaApi<EliminarDocumentoResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> EliminarDocumento(
        [FromRoute] Guid idDocumento,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new EliminarDocumentoRequest(IdDocumentos: idDocumento);

            // Obtener ID del usuario desde el token JWT
            Guid idUsuario;
            string usuarioAuditoria;
            try
            {
                idUsuario = User.ObtenerIdUsuario();
                usuarioAuditoria = idUsuario.ToString();
            }
            catch (UnauthorizedAccessException)
            {
                return ManejarErrorAutorizacion(new UnauthorizedAccessException("No se pudo obtener el ID del usuario"), "eliminar documento");
            }

            var resultado = await _eliminarDocumentoCasoDeUso.EjecutarAsync(
                request,
                usuarioAuditoria,
                cancellationToken);

            if (resultado.EsFallido)
            {
                if (resultado.Errores.Any(e => e.Contains("No se encontró")))
                {
                    return this.NotFound("Documento no encontrado", resultado.Errores);
                }
                return this.BadRequest("Error al eliminar documento", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Documento eliminado exitosamente");
        }
        catch (Exception ex)
        {
            if (ex is UnauthorizedAccessException uex)
                return ManejarErrorAutorizacion(uex, "eliminar documento");
            return ManejarErrorGeneral(ex, "eliminar documento",
                new Dictionary<string, string> { { "IdDocumento", idDocumento.ToString() } });
        }
    }

}
