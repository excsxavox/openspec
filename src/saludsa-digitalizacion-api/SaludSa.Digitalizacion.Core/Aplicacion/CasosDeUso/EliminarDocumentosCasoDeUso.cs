using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Digitalizacion.Core.Aplicacion.Contratos;
using SaludSa.Digitalizacion.Core.Puertos.Salida;

namespace SaludSa.Digitalizacion.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para eliminar documentos
/// </summary>
public class EliminarDocumentosCasoDeUso
{
    private readonly IDocumentoDigitalizacionRepositorio _documentoRepositorio;
    private readonly IRegistroDigitalizacionRepositorio _registroRepositorio;
    private readonly IServicioAlmacenamientoArchivos _almacenamiento;
    private readonly ILogAuditoriaRepositorio _logRepositorio;
    private readonly ILogger<EliminarDocumentosCasoDeUso> _logger;

    public EliminarDocumentosCasoDeUso(
        IDocumentoDigitalizacionRepositorio documentoRepositorio,
        IRegistroDigitalizacionRepositorio registroRepositorio,
        IServicioAlmacenamientoArchivos almacenamiento,
        ILogAuditoriaRepositorio logRepositorio,
        ILogger<EliminarDocumentosCasoDeUso> logger)
    {
        _documentoRepositorio = documentoRepositorio;
        _registroRepositorio = registroRepositorio;
        _almacenamiento = almacenamiento;
        _logRepositorio = logRepositorio;
        _logger = logger;
    }

    public async Task<Resultado<EliminarDocumentosRespuesta>> EjecutarAsync(
        List<Guid> idsDocumentos,
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (idsDocumentos == null || idsDocumentos.Count == 0)
            {
                return Resultado<EliminarDocumentosRespuesta>.Fallo("No se especificaron documentos para eliminar");
            }

            // Obtener documentos
            var documentos = await _documentoRepositorio.ObtenerPorIdsAsync(idsDocumentos, cancellationToken);
            
            if (documentos.Count == 0)
            {
                return Resultado<EliminarDocumentosRespuesta>.Fallo("No se encontraron documentos para eliminar");
            }

            // Agrupar por registro para actualizar contadores
            var documentosPorRegistro = documentos.GroupBy(d => d.IdRegistro).ToList();

            // Eliminar archivos físicos
            foreach (var documento in documentos)
            {
                try
                {
                    await _almacenamiento.EliminarArchivoAsync(documento.RutaArchivo, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error al eliminar archivo físico: {RutaArchivo}", documento.RutaArchivo);
                    // Continuar aunque falle la eliminación física
                }
            }

            // Marcar como eliminados
            foreach (var documento in documentos)
            {
                documento.Eliminar(idUsuario.ToString());
            }

            await _documentoRepositorio.EliminarVariosAsync(documentos, cancellationToken);

            // Actualizar contadores por registro
            foreach (var grupo in documentosPorRegistro)
            {
                var registro = await _registroRepositorio.ObtenerPorIdAsync(grupo.Key, cancellationToken);
                if (registro != null)
                {
                    registro.DecrementarNumeroArchivos(grupo.Count());
                    await _registroRepositorio.ActualizarAsync(registro, cancellationToken);
                }
            }

            // Obtener total de archivos del primer registro (para respuesta)
            var primerRegistro = await _registroRepositorio.ObtenerPorIdAsync(documentosPorRegistro.First().Key, cancellationToken);
            var totalArchivos = primerRegistro?.NumeroArchivos ?? 0;

            var respuesta = new EliminarDocumentosRespuesta(
                documentos.Count,
                totalArchivos
            );

            await RegistrarLogAsync(
                idUsuario,
                "ELIMINAR",
                "Eliminación de documentos",
                "EXITO",
                $"Se eliminaron {documentos.Count} documento(s)",
                System.Text.Json.JsonSerializer.Serialize(new { idsDocumentos }),
                cancellationToken);

            return Resultado<EliminarDocumentosRespuesta>.Exito(respuesta);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar documentos");
            await RegistrarLogAsync(idUsuario, "ELIMINAR", "Eliminación de documentos", "ERROR", ex.Message, null, cancellationToken);
            return Resultado<EliminarDocumentosRespuesta>.Fallo("Error al eliminar documentos");
        }
    }

    private async Task RegistrarLogAsync(
        Guid idUsuario,
        string accion,
        string seccion,
        string resultado,
        string? mensaje,
        string? datosAfectados,
        CancellationToken cancellationToken)
    {
        try
        {
            var log = new Dominio.Entidades.LogAuditoriaDigitalizacion(
                idUsuario,
                accion,
                seccion,
                resultado,
                mensaje,
                datosAfectados);

            await _logRepositorio.CrearAsync(log, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al registrar log de auditoría");
        }
    }
}
