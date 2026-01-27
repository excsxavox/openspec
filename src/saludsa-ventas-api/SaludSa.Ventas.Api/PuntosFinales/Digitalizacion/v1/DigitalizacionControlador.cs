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
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Ventas.Api.PuntosFinales.Digitalizacion.v1;

/// <summary>
/// Controlador para operaciones de digitalización
/// Reutiliza la lógica de ventas y agrega funcionalidad de documentos
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/digitalizacion/v1")]
[Produces("application/json")]
public class DigitalizacionControlador : VentasControladorBase
{
    private readonly ConsultarVentasConClienteCasoDeUso _consultarVentasConClienteCasoDeUso;
    private readonly ConsultarDocumentosCasoDeUso _consultarDocumentosCasoDeUso;
    private readonly CrearDocumentoCasoDeUso _crearDocumentoCasoDeUso;
    private readonly EliminarDocumentoCasoDeUso _eliminarDocumentoCasoDeUso;

    public DigitalizacionControlador(
        ILoggerPort loggerEventGrid,
        ConsultarVentasConClienteCasoDeUso consultarVentasConClienteCasoDeUso,
        ConsultarDocumentosCasoDeUso consultarDocumentosCasoDeUso,
        CrearDocumentoCasoDeUso crearDocumentoCasoDeUso,
        EliminarDocumentoCasoDeUso eliminarDocumentoCasoDeUso)
        : base(loggerEventGrid)
    {
        _consultarVentasConClienteCasoDeUso = consultarVentasConClienteCasoDeUso ?? throw new ArgumentNullException(nameof(consultarVentasConClienteCasoDeUso));
        _consultarDocumentosCasoDeUso = consultarDocumentosCasoDeUso ?? throw new ArgumentNullException(nameof(consultarDocumentosCasoDeUso));
        _crearDocumentoCasoDeUso = crearDocumentoCasoDeUso ?? throw new ArgumentNullException(nameof(crearDocumentoCasoDeUso));
        _eliminarDocumentoCasoDeUso = eliminarDocumentoCasoDeUso ?? throw new ArgumentNullException(nameof(eliminarDocumentoCasoDeUso));
    }

    /// <summary>
    /// Consulta una lista de ventas para digitalización con información de clientes y filtros opcionales
    /// Reutiliza la misma lógica de consulta de ventas
    /// </summary>
    /// <param name="sponsor">Filtro opcional por sponsor (idCompania)</param>
    /// <param name="identificacionTitular">Filtro opcional por número de identificación del titular</param>
    /// <param name="documentos">Filtro opcional por tipo de documento</param>
    /// <param name="estado">Filtro opcional por estado de la venta</param>
    /// <param name="grupoProducto">Filtro opcional por grupo de producto</param>
    /// <param name="region">Filtro opcional por región</param>
    /// <param name="fechaDesde">Filtro opcional por fecha de venta desde (inclusive)</param>
    /// <param name="fechaHasta">Filtro opcional por fecha de venta hasta (inclusive)</param>
    /// <param name="pagina">Número de página para paginación (opcional)</param>
    /// <param name="tamanoPagina">Tamaño de página para paginación (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ventas con información de clientes que coinciden con los filtros</returns>
    [HttpGet("buscar")]
    [ProducesResponseType(typeof(RespuestaApi<RespuestaConsultaRepositorio<VentaConClienteDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarDigitalizacion(
        [FromQuery] string? sponsor = null,
        [FromQuery] string? identificacionTitular = null,
        [FromQuery] string? documentos = null,
        [FromQuery] string? estado = null,
        [FromQuery] int? grupoProducto = null,
        [FromQuery] string? region = null,
        [FromQuery] DateTime? fechaDesde = null,
        [FromQuery] DateTime? fechaHasta = null,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // TODO: Implementar búsqueda por número de identificación del titular
            // Por ahora, construimos el request con los filtros disponibles
            var request = ConstruirConsultarVentasRequest(
                idCatEstado: estado,
                idGrupoProducto: grupoProducto,
                fechaVentaDesde: fechaDesde,
                fechaVentaHasta: fechaHasta);

            // Si se proporciona sponsor, usarlo como idCompania
            Guid? idCompania = null;
            if (!string.IsNullOrEmpty(sponsor) && Guid.TryParse(sponsor, out var sponsorGuid))
            {
                idCompania = sponsorGuid;
            }
            else
            {
                // Si no se proporciona sponsor, obtener del token
                idCompania = User.ObtenerIdCompania();
            }

            var resultado = await _consultarVentasConClienteCasoDeUso.EjecutarAsync(
                request,
                idCompania,
                pagina,
                tamanoPagina,
                cancellationToken);

            return this.RespuestaDesdeRepositorio(resultado, "Digitalización consultada exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            return ManejarErrorAutorizacion(ex, "consultar digitalización");
        }
        catch (Exception ex)
        {
            return ManejarErrorGeneral(ex, "consultar digitalización");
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
        catch (UnauthorizedAccessException ex)
        {
            return ManejarErrorAutorizacion(ex, "consultar documentos");
        }
        catch (Exception ex)
        {
            return ManejarErrorGeneral(ex, "consultar documentos de la venta",
                new Dictionary<string, string> { { "IdVenta", idVenta.ToString() } });
        }
    }

    /// <summary>
    /// Crea un nuevo documento asociado a una venta (con archivo)
    /// </summary>
    /// <param name="idVenta">ID de la venta</param>
    /// <param name="archivo">Archivo a subir</param>
    /// <param name="idCatTipoDocumento">Tipo de documento</param>
    /// <param name="idCatEstadoDocumento">Estado del documento</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Documento creado</returns>
    [HttpPost("ventas/{idVenta}/documentos")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(RespuestaApi<CrearDocumentoResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CrearDocumento(
        [FromRoute] Guid idVenta,
        [FromForm] IFormFile archivo,
        [FromForm] string idCatTipoDocumento,
        [FromForm] string idCatEstadoDocumento,
        [FromForm] string? numeroCertificado = null,
        [FromForm] string? referenciaExterna = null,
        [FromForm] int? idContratoAffinity = null,
        [FromForm] string? codigoDigitalizacion = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (archivo == null || archivo.Length == 0)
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
                await archivo.CopyToAsync(memoryStream, cancellationToken);
                contenidoArchivo = memoryStream.ToArray();
            }

            // Obtener extensión del archivo
            var extension = Path.GetExtension(archivo.FileName).TrimStart('.');

            // Crear request con el contenido del archivo
            var request = new CrearDocumentoRequest(
                IdVentas: idVenta,
                IdCatTipoDocumento: idCatTipoDocumento,
                NumeroCertificado: numeroCertificado,
                Repositorio: null, // Se generará al subir a blob storage
                NombreArchivo: archivo.FileName,
                Extension: extension,
                Tamanio: (int)archivo.Length,
                IdCatEstadoDocumento: idCatEstadoDocumento,
                IdGeneradoPorUsuario: idUsuario,
                FechaGeneracion: DateTime.UtcNow,
                ReferenciaExterna: referenciaExterna,
                IdContratoAffinity: idContratoAffinity,
                CodigoDigitalizacion: codigoDigitalizacion,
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
        catch (UnauthorizedAccessException ex)
        {
            return ManejarErrorAutorizacion(ex, "crear documento");
        }
        catch (Exception ex)
        {
            return ManejarErrorGeneral(ex, "crear documento",
                new Dictionary<string, string> { { "IdVenta", idVenta.ToString() } });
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
            string usuarioAuditoria;
            try
            {
                var idUsuario = User.ObtenerIdUsuario();
                usuarioAuditoria = idUsuario.ToString();
            }
            catch (UnauthorizedAccessException)
            {
                // Si no se puede obtener el ID del usuario del token, usar valor por defecto
                usuarioAuditoria = "sistema";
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
        catch (UnauthorizedAccessException ex)
        {
            return ManejarErrorAutorizacion(ex, "eliminar documento");
        }
        catch (Exception ex)
        {
            return ManejarErrorGeneral(ex, "eliminar documento",
                new Dictionary<string, string> { { "IdDocumento", idDocumento.ToString() } });
        }
    }

    /// <summary>
    /// Construye el request de consulta de ventas desde los parámetros del query string
    /// Reutiliza la misma lógica del controlador de ventas
    /// </summary>
    private static ConsultarVentasRequest ConstruirConsultarVentasRequest(
        string? idCatEstado = null,
        int? idGrupoProducto = null,
        DateTime? fechaVentaDesde = null,
        DateTime? fechaVentaHasta = null)
    {
        return new ConsultarVentasRequest(
            IdCatEstado: idCatEstado,
            IdGrupoProducto: idGrupoProducto,
            FechaVentaDesde: fechaVentaDesde,
            FechaVentaHasta: fechaVentaHasta);
    }
}
