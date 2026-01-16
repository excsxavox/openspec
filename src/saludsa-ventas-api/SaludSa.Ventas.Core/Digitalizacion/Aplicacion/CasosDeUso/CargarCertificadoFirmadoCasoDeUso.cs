using System.Text;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Digitalizacion.Dominio.Eventos;
using SaludSa.Ventas.Core.Digitalizacion.Dominio.Servicios;

namespace SaludSa.Ventas.Core.Digitalizacion.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para cargar un certificado firmado
/// </summary>
public class CargarCertificadoFirmadoCasoDeUso : ICargarCertificadoFirmadoCasoDeUso
{
    private readonly IServicioValidacionDigitalizacion _servicioValidacionDigitalizacion;
    private readonly IServicioValidacionArchivo _servicioValidacionArchivo;
    private readonly IServicioAlmacenamientoArchivo _servicioAlmacenamientoArchivo;
    private readonly IServicioEtapaVenta _servicioEtapaVenta;
    private readonly IAuditoriaPort _auditoriaPort;
    private readonly ILoggerPort _loggerEventGrid;

    public CargarCertificadoFirmadoCasoDeUso(
        IServicioValidacionDigitalizacion servicioValidacionDigitalizacion,
        IServicioValidacionArchivo servicioValidacionArchivo,
        IServicioAlmacenamientoArchivo servicioAlmacenamientoArchivo,
        IServicioEtapaVenta servicioEtapaVenta,
        IAuditoriaPort auditoriaPort,
        ILoggerPort loggerEventGrid)
    {
        _servicioValidacionDigitalizacion = servicioValidacionDigitalizacion;
        _servicioValidacionArchivo = servicioValidacionArchivo;
        _servicioAlmacenamientoArchivo = servicioAlmacenamientoArchivo;
        _servicioEtapaVenta = servicioEtapaVenta;
        _auditoriaPort = auditoriaPort;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<Resultado<CargarCertificadoFirmadoResponse>> EjecutarAsync(
        CargarCertificadoFirmadoRequest request,
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Decodificar y preparar archivo
            var (archivoBytes, contentType, errorDecodificacion) = DecodificarYPrepararArchivo(request);
            if (errorDecodificacion != null)
            {
                return Resultado<CargarCertificadoFirmadoResponse>.Fallo(errorDecodificacion);
            }

            // Validar todas las condiciones antes de procesar
            var errorValidacion = await ValidarArchivoYPermisosAsync(
                request, idUsuario, archivoBytes, contentType, cancellationToken);
            if (errorValidacion != null)
            {
                return Resultado<CargarCertificadoFirmadoResponse>.Fallo(errorValidacion);
            }

            var tamañoBytes = archivoBytes.Length;

            // 6. Almacenar archivo en el repositorio externo (o localmente por ahora)
            string nombreEnRepositorio;
            string rutaArchivo;
            using (var archivoStream = new MemoryStream(archivoBytes))
            {
                var (almacenado, nombreEnRepositorioTemp, rutaArchivoTemp, mensajeAlmacenamiento) = await _servicioAlmacenamientoArchivo.AlmacenarArchivoAsync(
                    archivoStream,
                    request.NombreArchivo,
                    request.IdCertificado,
                    request.IdSponsor,
                    cancellationToken);

                if (!almacenado)
                {
                    _loggerEventGrid.Error(
                        "Error al almacenar archivo",
                        null,
                        new Dictionary<string, string>
                        {
                            { "IdCertificado", request.IdCertificado.ToString() },
                            { "Mensaje", mensajeAlmacenamiento ?? string.Empty }
                        });
                    return Resultado<CargarCertificadoFirmadoResponse>.Fallo(
                        mensajeAlmacenamiento ?? "Error al almacenar el archivo en el repositorio externo");
                }

                nombreEnRepositorio = nombreEnRepositorioTemp;
                rutaArchivo = rutaArchivoTemp;
            }

            // 7. Registrar auditoría
            var auditoriaEvento = new CargaCertificadoFirmadoEvento
            {
                IdCertificado = request.IdCertificado,
                IdVenta = request.IdVenta,
                IdSponsor = request.IdSponsor,
                NombreArchivoOriginal = request.NombreArchivo,
                NombreArchivoRepositorio = nombreEnRepositorio,
                TamañoBytes = tamañoBytes,
                EstadoCarga = "EXITO"
            };
            await _auditoriaPort.RegistrarEventoAsync(auditoriaEvento);

            // 8. Marcar etapa de digitalización como completada
            var (etapaCompletada, _) = await _servicioEtapaVenta.MarcarEtapaDigitalizacionCompletadaAsync(
                request.IdVenta, request.IdCertificado, cancellationToken);

            var response = new CargarCertificadoFirmadoResponse
            {
                IdCertificado = request.IdCertificado,
                NombreArchivoOriginal = request.NombreArchivo,
                NombreArchivoRepositorio = nombreEnRepositorio,
                RutaArchivo = rutaArchivo,
                TamañoBytes = tamañoBytes,
                FechaCarga = DateTime.UtcNow,
                Mensaje = etapaCompletada ? "Venta Finalizada" : "Certificado cargado, pero la etapa de venta no se pudo actualizar."
            };

            return Resultado<CargarCertificadoFirmadoResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al cargar certificado firmado",
                ex,
                new Dictionary<string, string>
                {
                    { "IdCertificado", request.IdCertificado.ToString() }
                });
            // Registrar auditoría de fallo
            var auditoriaEventoFallo = new CargaCertificadoFirmadoEvento
            {
                IdCertificado = request.IdCertificado,
                IdVenta = request.IdVenta,
                IdSponsor = request.IdSponsor,
                NombreArchivoOriginal = request.NombreArchivo,
                EstadoCarga = "ERROR"
            };
            await _auditoriaPort.RegistrarEventoAsync(auditoriaEventoFallo);

            return Resultado<CargarCertificadoFirmadoResponse>.Fallo($"Error al cargar certificado: {ex.Message}");
        }
    }

    /// <summary>
    /// Detecta el content type desde los magic bytes del archivo
    /// </summary>
    private static string DetectarContentTypeDesdeBytes(byte[] bytes)
    {
        if (bytes == null || bytes.Length < 4)
            return string.Empty;

        // PDF: %PDF
        if (bytes.Length >= 4 && 
            bytes[0] == 0x25 && bytes[1] == 0x50 && bytes[2] == 0x44 && bytes[3] == 0x46)
        {
            return "application/pdf";
        }

        // PNG: 89 50 4E 47
        if (bytes.Length >= 4 &&
            bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47)
        {
            return "image/png";
        }

        // JPEG: FF D8 FF
        if (bytes.Length >= 3 &&
            bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
        {
            return "image/jpeg";
        }

        return string.Empty;
    }

    private static (byte[] archivoBytes, string contentType, string? error) DecodificarYPrepararArchivo(
        CargarCertificadoFirmadoRequest request)
    {
        // Decodificar archivo Base64
        byte[] archivoBytes;
        try
        {
            var base64String = request.ArchivoBase64;
            if (base64String.Contains(','))
            {
                base64String = base64String.Substring(base64String.IndexOf(',') + 1);
            }
            archivoBytes = Convert.FromBase64String(base64String);
        }
        catch (FormatException)
        {
            return (Array.Empty<byte>(), string.Empty, "El archivo base64 no tiene un formato válido");
        }

        if (archivoBytes.Length == 0)
        {
            return (Array.Empty<byte>(), string.Empty, "El archivo está vacío");
        }

        // Determinar content type automáticamente si no se proporcionó
        var contentType = request.ContentType;
        if (string.IsNullOrWhiteSpace(contentType))
        {
            contentType = DetectarContentTypeDesdeBytes(archivoBytes);
            
            if (string.IsNullOrWhiteSpace(contentType))
            {
                var extension = Path.GetExtension(request.NombreArchivo).ToLowerInvariant();
                contentType = extension switch
                {
                    ".pdf" => "application/pdf",
                    ".jpg" or ".jpeg" => "image/jpeg",
                    ".png" => "image/png",
                    _ => "application/octet-stream"
                };
            }
        }

        return (archivoBytes, contentType, null);
    }

    private async Task<string?> ValidarArchivoYPermisosAsync(
        CargarCertificadoFirmadoRequest request,
        Guid idUsuario,
        byte[] archivoBytes,
        string contentType,
        CancellationToken cancellationToken)
    {
        // 1. Validar módulo de digitalización habilitado para el sponsor
        var (moduloValido, mensajeModulo) = await _servicioValidacionDigitalizacion.ValidarModuloHabilitadoAsync(
            request.IdSponsor, cancellationToken);
        if (!moduloValido)
            return mensajeModulo;

        // 2. Validar perfil del usuario
        var (perfilValido, mensajePerfil) = await _servicioValidacionDigitalizacion.ValidarPerfilUsuarioAsync(
            idUsuario, request.IdSponsor, cancellationToken);
        if (!perfilValido)
            return mensajePerfil;

        // 3. Validar formato del archivo
        var (formatoValido, mensajeFormato) = _servicioValidacionArchivo.ValidarFormato(request.NombreArchivo, contentType);
        if (!formatoValido)
            return mensajeFormato;

        // 4. Validar tamaño del archivo
        var tamañoBytes = archivoBytes.Length;
        var (tamañoValido, mensajeTamaño) = await _servicioValidacionArchivo.ValidarTamañoAsync(
            tamañoBytes, request.IdSponsor, cancellationToken);
        if (!tamañoValido)
            return mensajeTamaño;

        // 5. Validar integridad del archivo (no corrupto)
        using var archivoStream = new MemoryStream(archivoBytes);
        var (integridadValida, mensajeIntegridad) = await _servicioValidacionArchivo.ValidarIntegridadAsync(
            archivoStream, cancellationToken);
        if (!integridadValida)
            return mensajeIntegridad;

        return null;
    }
}

