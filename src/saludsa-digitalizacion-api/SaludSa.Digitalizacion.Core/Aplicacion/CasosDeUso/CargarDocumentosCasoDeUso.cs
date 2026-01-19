using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Digitalizacion.Core.Aplicacion.Contratos;
using SaludSa.Digitalizacion.Core.Dominio.Entidades;
using SaludSa.Digitalizacion.Core.Puertos.Salida;

namespace SaludSa.Digitalizacion.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para cargar documentos
/// </summary>
public class CargarDocumentosCasoDeUso
{
    private static readonly string[] ExtensionesPermitidas = { ".pdf", ".png", ".jpg", ".jpeg", ".gif" };
    private static readonly string[] MimeTypesPermitidos = 
    {
        "application/pdf",
        "image/png",
        "image/jpeg",
        "image/jpg",
        "image/gif"
    };

    private readonly IRegistroDigitalizacionRepositorio _registroRepositorio;
    private readonly IDocumentoDigitalizacionRepositorio _documentoRepositorio;
    private readonly IServicioAlmacenamientoArchivos _almacenamiento;
    private readonly ILogAuditoriaRepositorio _logRepositorio;
    private readonly ILogger<CargarDocumentosCasoDeUso> _logger;

    public CargarDocumentosCasoDeUso(
        IRegistroDigitalizacionRepositorio registroRepositorio,
        IDocumentoDigitalizacionRepositorio documentoRepositorio,
        IServicioAlmacenamientoArchivos almacenamiento,
        ILogAuditoriaRepositorio logRepositorio,
        ILogger<CargarDocumentosCasoDeUso> logger)
    {
        _registroRepositorio = registroRepositorio;
        _documentoRepositorio = documentoRepositorio;
        _almacenamiento = almacenamiento;
        _logRepositorio = logRepositorio;
        _logger = logger;
    }

    public async Task<Resultado<CargarDocumentosRespuesta>> EjecutarAsync(
        Guid idRegistro,
        List<(Stream contenido, string nombreArchivo, string tipoMime)> archivos,
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validar que el registro existe
            var registro = await _registroRepositorio.ObtenerPorIdAsync(idRegistro, cancellationToken);
            if (registro == null)
            {
                var error = $"Registro con ID {idRegistro} no encontrado";
                await RegistrarLogAsync(idUsuario, "CARGAR", "Carga de documentos", "ERROR", error, idRegistro.ToString(), cancellationToken);
                return Resultado<CargarDocumentosRespuesta>.Fallo(error);
            }

            var documentosCargados = new List<DocumentoCargadoDto>();

            foreach (var (contenido, nombreArchivo, tipoMime) in archivos)
            {
                // Validar extensión
                var extension = Path.GetExtension(nombreArchivo).ToLowerInvariant();
                if (!ExtensionesPermitidas.Contains(extension))
                {
                    var error = $"Extensión no permitida: {extension}. Extensiones permitidas: {string.Join(", ", ExtensionesPermitidas)}";
                    _logger.LogWarning("Archivo rechazado: {NombreArchivo} - {Error}", nombreArchivo, error);
                    await RegistrarLogAsync(idUsuario, "CARGAR", "Carga de documentos", "ERROR", error, nombreArchivo, cancellationToken);
                    continue;
                }

                // Validar MIME type
                if (!MimeTypesPermitidos.Contains(tipoMime.ToLowerInvariant()))
                {
                    var error = $"Tipo MIME no permitido: {tipoMime}";
                    _logger.LogWarning("Archivo rechazado: {NombreArchivo} - {Error}", nombreArchivo, error);
                    await RegistrarLogAsync(idUsuario, "CARGAR", "Carga de documentos", "ERROR", error, nombreArchivo, cancellationToken);
                    continue;
                }

                // Guardar archivo
                var rutaArchivo = await _almacenamiento.GuardarArchivoAsync(
                    contenido,
                    nombreArchivo,
                    extension,
                    cancellationToken);

                // Crear documento
                var documento = new DocumentoDigitalizacion(
                    idRegistro,
                    nombreArchivo,
                    rutaArchivo,
                    tipoMime,
                    contenido.Length,
                    extension);

                documento = await _documentoRepositorio.CrearAsync(documento, cancellationToken);

                // Incrementar contador
                registro.IncrementarNumeroArchivos();
                await _registroRepositorio.ActualizarAsync(registro, cancellationToken);

                documentosCargados.Add(new DocumentoCargadoDto(
                    documento.IdDocumento,
                    documento.NombreArchivo,
                    documento.FechaCarga,
                    documento.TamañoBytes,
                    documento.Extension
                ));

                _logger.LogInformation(
                    "Documento cargado: {IdDocumento} - {NombreArchivo} para registro {IdRegistro}",
                    documento.IdDocumento, nombreArchivo, idRegistro);
            }

            if (documentosCargados.Count == 0)
            {
                return Resultado<CargarDocumentosRespuesta>.Fallo("No se pudo cargar ningún archivo válido");
            }

            // Obtener registro actualizado para el contador
            registro = await _registroRepositorio.ObtenerPorIdAsync(idRegistro, cancellationToken);
            var respuesta = new CargarDocumentosRespuesta(
                documentosCargados,
                registro?.NumeroArchivos ?? 0
            );

            await RegistrarLogAsync(
                idUsuario,
                "CARGAR",
                "Carga de documentos",
                "EXITO",
                $"Se cargaron {documentosCargados.Count} documento(s)",
                System.Text.Json.JsonSerializer.Serialize(new { idRegistro, documentosCargados.Count }),
                cancellationToken);

            return Resultado<CargarDocumentosRespuesta>.Exito(respuesta);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cargar documentos para registro {IdRegistro}", idRegistro);
            await RegistrarLogAsync(idUsuario, "CARGAR", "Carga de documentos", "ERROR", ex.Message, idRegistro.ToString(), cancellationToken);
            return Resultado<CargarDocumentosRespuesta>.Fallo("Error al cargar documentos");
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
            var log = new LogAuditoriaDigitalizacion(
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
