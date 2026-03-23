using Microsoft.Extensions.Configuration;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que orquesta el ciclo completo de generación de certificados
/// </summary>
public class OrquestarGeneracionCertificadoCasoDeUso : IOrquestarGeneracionCertificadoCasoDeUso
{
    private const string ExtensionPdf = ".pdf";
    private const string EstadoCompletado = "COMPLETADO";

    private readonly IGenerarCertificadoCasoDeUso _generarCertificadoCasoDeUso;
    private readonly IObtenerCertificadoExistenteCasoDeUso _obtenerCertificadoExistenteCasoDeUso;
    private readonly IProcesarSalidaPdfCasoDeUso _procesarSalidaPdfCasoDeUso;
    private readonly ServiciosEnriquecimientoCertificado _serviciosEnriquecimiento;
    private readonly ICambiarEstadoVentaCasoDeUso _cambiarEstadoVentaCasoDeUso;
    private readonly IConfiguration _configuration;
    private readonly IAprovisionarEstructuraBlobDigitalizacionCertificadoServicio _aprovisionarEstructuraBlobDigitalizacionCertificado;
    private readonly ILoggerPort _loggerEventGrid;

    public OrquestarGeneracionCertificadoCasoDeUso(
        IGenerarCertificadoCasoDeUso generarCertificadoCasoDeUso,
        IObtenerCertificadoExistenteCasoDeUso obtenerCertificadoExistenteCasoDeUso,
        IProcesarSalidaPdfCasoDeUso procesarSalidaPdfCasoDeUso,
        ServiciosEnriquecimientoCertificado serviciosEnriquecimiento,
        ICambiarEstadoVentaCasoDeUso cambiarEstadoVentaCasoDeUso,
        IConfiguration configuration,
        IAprovisionarEstructuraBlobDigitalizacionCertificadoServicio aprovisionarEstructuraBlobDigitalizacionCertificado,
        ILoggerPort loggerEventGrid)
    {
        _generarCertificadoCasoDeUso = generarCertificadoCasoDeUso;
        _obtenerCertificadoExistenteCasoDeUso = obtenerCertificadoExistenteCasoDeUso;
        _procesarSalidaPdfCasoDeUso = procesarSalidaPdfCasoDeUso;
        _serviciosEnriquecimiento = serviciosEnriquecimiento ?? throw new ArgumentNullException(nameof(serviciosEnriquecimiento));
        _cambiarEstadoVentaCasoDeUso = cambiarEstadoVentaCasoDeUso ?? throw new ArgumentNullException(nameof(cambiarEstadoVentaCasoDeUso));
        _configuration = configuration;
        _aprovisionarEstructuraBlobDigitalizacionCertificado = aprovisionarEstructuraBlobDigitalizacionCertificado
            ?? throw new ArgumentNullException(nameof(aprovisionarEstructuraBlobDigitalizacionCertificado));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<OrquestarGeneracionCertificadoResponse> EjecutarAsync(
        GenerarCertificadoRequest request,
        long? idAffinityDelToken,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // 1. Enriquecer request: si idEmpresa es null, tomarlo del token (idAffinity)
            request = EnriquecerRequestDesdeToken(request, idAffinityDelToken);

            await IntentarAprovisionarEstructuraBlobDigitalizacionSiCorrespondeAsync(request, cancellationToken);

            // 2. Intentar obtener certificado existente (solo si numeroCertificado está informado)
            byte[]? certificadoExistente = null;
            if (!string.IsNullOrWhiteSpace(request.NumeroCertificado))
            {
                certificadoExistente = await _obtenerCertificadoExistenteCasoDeUso.ObtenerAsync(
                    request.IdVentas,
                    request.NumeroCertificado,
                    cancellationToken);
            }

            if (certificadoExistente != null)
            {
                return RetornarCertificadoExistente(certificadoExistente, request);
            }

            // 3. Generar certificado HTML
            var resultado = await _generarCertificadoCasoDeUso.EjecutarAsync(request, cancellationToken);

            if (!resultado.EsExitoso)
            {
                return RetornarErrorGeneracion(resultado.Error);
            }

            var certificadoGenerado = resultado.Valor;
            if (certificadoGenerado == null)
            {
                return RetornarErrorGeneracion("Error al generar el certificado");
            }

            // 4. Procesar según formato de salida
            return await ProcesarSegunFormatoAsync(request, certificadoGenerado, cancellationToken);
        }
        catch (Exception ex)
        {
            return RetornarError($"Error al generar certificado: {ex.Message}");
        }
    }

    /// <summary>
    /// Procesa el certificado según el formato configurado (HTML o PDF)
    /// </summary>
    private async Task<OrquestarGeneracionCertificadoResponse> ProcesarSegunFormatoAsync(
        GenerarCertificadoRequest request,
        GenerarCertificadoResponse certificadoGenerado,
        CancellationToken cancellationToken)
    {
        var formatoSalida = ObtenerFormatoSalida();

        if (EsFormatoPdf(formatoSalida))
        {
            return await ProcesarSalidaPdfAsync(request, certificadoGenerado, cancellationToken);
        }

        return RetornarCertificadoHtml(certificadoGenerado);
    }

    /// <summary>
    /// Procesa la salida en formato PDF
    /// </summary>
    private async Task<OrquestarGeneracionCertificadoResponse> ProcesarSalidaPdfAsync(
        GenerarCertificadoRequest request,
        GenerarCertificadoResponse certificadoGenerado,
        CancellationToken cancellationToken)
    {
        var pdfBytes = await _procesarSalidaPdfCasoDeUso.EjecutarAsync(
            request,
            certificadoGenerado,
            cancellationToken);

        var nombreArchivo = ObtenerNombreArchivoPdf(request);

        return new OrquestarGeneracionCertificadoResponse(
            EsExitoso: true,
            PdfBytes: pdfBytes,
            CertificadoGenerado: null,
            Formato: "pdf",
            Mensaje: "Certificado generado exitosamente en PDF",
            NombreArchivoPdf: nombreArchivo);
    }

    /// <summary>
    /// Obtiene el formato de salida configurado
    /// </summary>
    private string? ObtenerFormatoSalida() =>
        _configuration["Certificado:FormatoSalidaPorDefecto"];

    /// <summary>
    /// Verifica si el formato es PDF
    /// </summary>
    private static bool EsFormatoPdf(string? formato) =>
        formato?.ToLowerInvariant() == "pdf";

    /// <summary>
    /// Genera el nombre del archivo PDF
    /// </summary>
    private static string ObtenerNombreArchivoPdf(GenerarCertificadoRequest request)
    {
        if (!string.IsNullOrWhiteSpace(request.NumeroCertificado))
        {
            return $"{request.NumeroCertificado}{ExtensionPdf}";
        }

        var identificacion = request.NumeroIdentificacion ?? "sin_identificacion";
        return $"certificado_{identificacion}_{DateTime.UtcNow:yyyyMMddHHmmss}{ExtensionPdf}";
    }

    /// <summary>
    /// Enriquece el request con información del token si es necesario
    /// </summary>
    private static GenerarCertificadoRequest EnriquecerRequestDesdeToken(
        GenerarCertificadoRequest request,
        long? idAffinityDelToken)
    {
        if (!request.idEmpresa.HasValue && idAffinityDelToken.HasValue)
        {
            request = request with { idEmpresa = idAffinityDelToken.Value };
        }

        return request;
    }

    /// <summary>
    /// Si hay venta asociada y el negocio no tiene carpeta Blob configurada, crea la estructura de digitalización sin bloquear el flujo.
    /// </summary>
    private async Task IntentarAprovisionarEstructuraBlobDigitalizacionSiCorrespondeAsync(
        GenerarCertificadoRequest request,
        CancellationToken cancellationToken)
    {
        if (!request.IdVentas.HasValue || request.IdVentas.Value == Guid.Empty)
        {
            return;
        }

        try
        {
            await _aprovisionarEstructuraBlobDigitalizacionCertificado.EjecutarSiCorrespondeAsync(
                request.IdVentas.Value,
                cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al aprovisionar estructura Blob de digitalización antes de generar certificado (se continúa el flujo)",
                ex);
        }
    }

    /// <summary>
    /// Retorna respuesta exitosa con certificado existente del almacenamiento
    /// </summary>
    private static OrquestarGeneracionCertificadoResponse RetornarCertificadoExistente(
        byte[] pdfBytes,
        GenerarCertificadoRequest request) =>
        new(
            EsExitoso: true,
            PdfBytes: pdfBytes,
            CertificadoGenerado: null,
            Formato: null,
            Mensaje: "Certificado obtenido del almacenamiento",
            NombreArchivoPdf: ObtenerNombreArchivoPdf(request));

    /// <summary>
    /// Retorna respuesta exitosa con certificado generado en HTML
    /// </summary>
    private static OrquestarGeneracionCertificadoResponse RetornarCertificadoHtml(
        GenerarCertificadoResponse certificadoGenerado) =>
        new(
            EsExitoso: true,
            PdfBytes: null,
            CertificadoGenerado: certificadoGenerado,
            Formato: "html",
            Mensaje: "Certificado generado exitosamente en HTML");

    /// <summary>
    /// Retorna respuesta de error en generación
    /// </summary>
    private static OrquestarGeneracionCertificadoResponse RetornarErrorGeneracion(string mensaje) =>
        new(
            EsExitoso: false,
            PdfBytes: null,
            CertificadoGenerado: null,
            Formato: null,
            Mensaje: mensaje);

    /// <summary>
    /// Retorna respuesta de error genérica
    /// </summary>
    private static OrquestarGeneracionCertificadoResponse RetornarError(string mensaje) =>
        new(
            EsExitoso: false,
            PdfBytes: null,
            CertificadoGenerado: null,
            Formato: null,
            Mensaje: mensaje);

    /// <summary>
    /// Orquesta el ciclo completo desde una venta existente.
    /// El IdAffinity se obtiene automáticamente desde CompaniaNegocio usando el IdCompania de la venta mediante gRPC.
    /// </summary>
    public async Task<OrquestarGeneracionCertificadoResponse> EjecutarDesdeVentaAsync(
        GenerarCertificadoDesdeVentaRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // 1. Enriquecer el request desde la venta (incluye obtener IdAffinity mediante gRPC)
            var requestEnriquecido = await _serviciosEnriquecimiento.SinRegistro.EnriquecerDesdeVentaAsync(
                request,
                cancellationToken);

            // 2. Ejecutar el flujo normal con el request enriquecido
            // No se necesita idAffinityDelToken porque ya está en el request enriquecido
            return await EjecutarAsync(requestEnriquecido, null, cancellationToken);
        }
        catch (Exception ex)
        {
            return RetornarError($"Error al generar certificado desde venta: {ex.Message}");
        }
    }

    /// <summary>
    /// Orquesta el ciclo completo desde una venta existente con registro en Affinity.
    /// Consulta el catálogo de planes para determinar si usar registrar-persona o registrar-bienes.
    /// Obtiene el número de certificado y el id de contrato desde Affinity.
    /// Tras generar el certificado correctamente, cambia el estado de la venta a COMPLETADO (venta en oficina).
    /// </summary>
    public async Task<OrquestarGeneracionCertificadoResponse> EjecutarDesdeVentaConRegistroAsync(
        GenerarCertificadoDesdeVentaRequest request,
        Guid? idUsuario,
        Guid? idCompaniaDelToken,
        long? idAffinityUsuario = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // 1. Enriquecer el request desde la venta con registro en Affinity
            // Nota: El IdContratoAffinity ya se guarda automáticamente durante el enriquecimiento
            var requestEnriquecido = await _serviciosEnriquecimiento.ConRegistro.EnriquecerDesdeVentaConRegistroAsync(
                request,
                idUsuario,
                idCompaniaDelToken,
                cancellationToken);

            // 2. Ejecutar el flujo normal con el request enriquecido
            var resultado = await EjecutarAsync(requestEnriquecido, null, cancellationToken);

            // 3. Si el certificado se generó correctamente, marcar la venta como COMPLETADO (venta en oficina)
            if (resultado.EsExitoso)
            {
                // Usar IdAffinity del usuario del token, o 0 si no está disponible
                int usuarioIdAffinity = idAffinityUsuario.HasValue 
                    ? (int)idAffinityUsuario.Value 
                    : 0;
                
                // El IdContratoAffinity ya está guardado, solo pasamos null para que no se sobrescriba.
                // IdCatTipoVenta: GUID del catálogo CLASIFICACION_TIPO_VENTA enviado por el front (venta oficina/digital).
                var idCatTipoVenta = request.ClasificacionTipoVenta.HasValue && request.ClasificacionTipoVenta.Value != Guid.Empty
                    ? request.ClasificacionTipoVenta.Value.ToString()
                    : null;
                await MarcarVentaComoCompletadoAsync(
                    request.IdVentas,
                    usuarioIdAffinity,
                    "Venta en oficina - certificado generado",
                    idContratoAffinity: null,
                    idCatTipoVenta: idCatTipoVenta,
                    cancellationToken);
            }

            return resultado;
        }
        catch (Exception ex)
        {
            // Si el error viene de Affinity (contiene JSON de error de validación), devolverlo directamente
            if (ex.Message.TrimStart().StartsWith('{') && ex.Message.Contains("\"errors\"") && ex.Message.Contains("\"status\""))
            {
                return RetornarError(ex.Message);
            }
            
            return RetornarError($"Error al generar certificado desde venta con registro: {ex.Message}");
        }
    }

    /// <summary>
    /// Cambia el estado de la venta a COMPLETADO y opcionalmente actualiza IdCatTipoVenta. Si falla, solo se registra en log sin afectar la respuesta.
    /// </summary>
    private async Task MarcarVentaComoCompletadoAsync(
        Guid ventaId,
        int usuarioId,
        string? observacion,
        long? idContratoAffinity,
        string? idCatTipoVenta,
        CancellationToken cancellationToken)
    {
        try
        {
            var cambioEstadoRequest = new CambiarEstadoVentaRequest
            {
                VentaId = ventaId,
                NuevoEstado = EstadoCompletado,
                UsuarioId = usuarioId,
                Observacion = observacion,
                IdContratoAffinity = idContratoAffinity,
                IdCatTipoVenta = idCatTipoVenta
            };

            var resultado = await _cambiarEstadoVentaCasoDeUso.EjecutarAsync(cambioEstadoRequest, cancellationToken);

            if (resultado.EsFallido)
            {
                _loggerEventGrid.Error(
                    $"No se pudo cambiar el estado de la venta {ventaId} a COMPLETADO: {string.Join("; ", resultado.Errores)}",
                    new InvalidOperationException($"Fallo al cambiar estado de venta {ventaId}"));
            }
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                $"Error al cambiar el estado de la venta {ventaId} a COMPLETADO (certificado ya generado)",
                ex);
        }
    }
}
