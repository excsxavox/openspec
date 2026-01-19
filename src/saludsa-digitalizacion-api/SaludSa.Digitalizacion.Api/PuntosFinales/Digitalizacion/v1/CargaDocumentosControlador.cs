using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Digitalizacion.Core.Aplicacion.CasosDeUso;
using SaludSa.Digitalizacion.Core.Aplicacion.Contratos;

namespace SaludSa.Digitalizacion.Api.PuntosFinales.Digitalizacion.v1;

/// <summary>
/// Controlador para operaciones de carga de documentos de digitalización
/// </summary>
[ApiController]
[Route("api/digitalizacion/carga-documentos")]
[Authorize]
public class CargaDocumentosControlador : ControllerBase
{
    private readonly BuscarRegistrosCasoDeUso _buscarRegistrosCasoDeUso;
    private readonly CargarDocumentosCasoDeUso _cargarDocumentosCasoDeUso;
    private readonly ListarDocumentosCasoDeUso _listarDocumentosCasoDeUso;
    private readonly EliminarDocumentosCasoDeUso _eliminarDocumentosCasoDeUso;
    private readonly DescargarDocumentosCasoDeUso _descargarDocumentosCasoDeUso;
    private readonly ILogger<CargaDocumentosControlador> _logger;

    public CargaDocumentosControlador(
        BuscarRegistrosCasoDeUso buscarRegistrosCasoDeUso,
        CargarDocumentosCasoDeUso cargarDocumentosCasoDeUso,
        ListarDocumentosCasoDeUso listarDocumentosCasoDeUso,
        EliminarDocumentosCasoDeUso eliminarDocumentosCasoDeUso,
        DescargarDocumentosCasoDeUso descargarDocumentosCasoDeUso,
        ILogger<CargaDocumentosControlador> logger)
    {
        _buscarRegistrosCasoDeUso = buscarRegistrosCasoDeUso;
        _cargarDocumentosCasoDeUso = cargarDocumentosCasoDeUso;
        _listarDocumentosCasoDeUso = listarDocumentosCasoDeUso;
        _eliminarDocumentosCasoDeUso = eliminarDocumentosCasoDeUso;
        _descargarDocumentosCasoDeUso = descargarDocumentosCasoDeUso;
        _logger = logger;
    }

    /// <summary>
    /// Busca registros de digitalización con filtros y paginación
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(RespuestaApi<BuscarRegistrosRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> BuscarRegistros(
        [FromQuery] BuscarRegistrosSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var idUsuario = User.ObtenerIdUsuario();
            var resultado = await _buscarRegistrosCasoDeUso.EjecutarAsync(solicitud, idUsuario, cancellationToken);

            if (resultado.EsExitoso)
            {
                return Ok(RespuestaApi.Exito(resultado.Valor));
            }

            return BadRequest(RespuestaApi.Error(400, resultado.Error));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al buscar registros");
            return StatusCode(500, RespuestaApi.Error(500, "Error interno del servidor"));
        }
    }

    /// <summary>
    /// Lista los documentos de un registro
    /// </summary>
    [HttpGet("{registroId}/documentos")]
    [ProducesResponseType(typeof(RespuestaApi<ListarDocumentosRespuesta>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarDocumentos(
        Guid registroId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var resultado = await _listarDocumentosCasoDeUso.EjecutarAsync(registroId, cancellationToken);

            if (resultado.EsExitoso)
            {
                return Ok(RespuestaApi.Exito(resultado.Valor));
            }

            return BadRequest(RespuestaApi.Error(400, resultado.Error));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al listar documentos del registro {RegistroId}", registroId);
            return StatusCode(500, RespuestaApi.Error(500, "Error interno del servidor"));
        }
    }

    /// <summary>
    /// Carga uno o más documentos para un registro
    /// </summary>
    [HttpPost("{registroId}/documentos")]
    [ProducesResponseType(typeof(RespuestaApi<CargarDocumentosRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CargarDocumentos(
        Guid registroId,
        [FromForm] List<IFormFile> archivos,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (archivos == null || archivos.Count == 0)
            {
                return BadRequest(RespuestaApi.Error(400, "No se proporcionaron archivos"));
            }

            var idUsuario = User.ObtenerIdUsuario();
            var archivosParaCargar = new List<(Stream contenido, string nombreArchivo, string tipoMime)>();

            foreach (var archivo in archivos)
            {
                if (archivo.Length > 0)
                {
                    archivosParaCargar.Add((
                        archivo.OpenReadStream(),
                        archivo.FileName,
                        archivo.ContentType
                    ));
                }
            }

            var resultado = await _cargarDocumentosCasoDeUso.EjecutarAsync(
                registroId,
                archivosParaCargar,
                idUsuario,
                cancellationToken);

            if (resultado.EsExitoso)
            {
                return Ok(RespuestaApi.Exito(resultado.Valor));
            }

            return BadRequest(RespuestaApi.Error(400, resultado.Error));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cargar documentos para registro {RegistroId}", registroId);
            return StatusCode(500, RespuestaApi.Error(500, "Error interno del servidor"));
        }
    }

    /// <summary>
    /// Elimina uno o más documentos
    /// </summary>
    [HttpDelete("documentos")]
    [ProducesResponseType(typeof(RespuestaApi<EliminarDocumentosRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> EliminarDocumentos(
        [FromBody] EliminarDocumentosSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var idUsuario = User.ObtenerIdUsuario();
            var resultado = await _eliminarDocumentosCasoDeUso.EjecutarAsync(
                solicitud.IdsDocumentos,
                idUsuario,
                cancellationToken);

            if (resultado.EsExitoso)
            {
                return Ok(RespuestaApi.Exito(resultado.Valor));
            }

            return BadRequest(RespuestaApi.Error(400, resultado.Error));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar documentos");
            return StatusCode(500, RespuestaApi.Error(500, "Error interno del servidor"));
        }
    }

    /// <summary>
    /// Descarga un documento individual
    /// </summary>
    [HttpGet("documentos/{documentoId}/download")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DescargarDocumento(
        Guid documentoId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var idUsuario = User.ObtenerIdUsuario();
            var resultado = await _descargarDocumentosCasoDeUso.DescargarDocumentoAsync(
                documentoId,
                idUsuario,
                cancellationToken);

            if (resultado.EsExitoso)
            {
                var (contenido, nombreArchivo, tipoMime) = resultado.Valor;
                return File(contenido, tipoMime, nombreArchivo);
            }

            return NotFound(RespuestaApi.Error(404, resultado.Error));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al descargar documento {DocumentoId}", documentoId);
            return StatusCode(500, RespuestaApi.Error(500, "Error interno del servidor"));
        }
    }

    /// <summary>
    /// Descarga todos los documentos de un registro como ZIP
    /// </summary>
    [HttpGet("{registroId}/documentos/download-all")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DescargarTodos(
        Guid registroId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var idUsuario = User.ObtenerIdUsuario();
            var resultado = await _descargarDocumentosCasoDeUso.DescargarTodosAsync(
                registroId,
                idUsuario,
                cancellationToken);

            if (resultado.EsExitoso)
            {
                var (contenidoZip, nombreZip) = resultado.Valor;
                return File(contenidoZip, "application/zip", nombreZip);
            }

            return NotFound(RespuestaApi.Error(404, resultado.Error));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al descargar todos los documentos del registro {RegistroId}", registroId);
            return StatusCode(500, RespuestaApi.Error(500, "Error interno del servidor"));
        }
    }
}
