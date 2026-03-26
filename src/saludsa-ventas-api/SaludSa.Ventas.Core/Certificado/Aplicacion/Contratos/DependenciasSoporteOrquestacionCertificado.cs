using Microsoft.Extensions.Configuration;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

/// <summary>
/// Agrupa configuración, aprovisionamiento Blob de digitalización y registro de eventos usados en la orquestación de certificados.
/// </summary>
/// <param name="Configuration">Configuración de aplicación (p. ej. formato de salida del certificado).</param>
/// <param name="AprovisionarEstructuraBlobDigitalizacionCertificado">Servicio que asegura la estructura en Blob antes de generar el certificado.</param>
/// <param name="LoggerEventGrid">Puerto de registro para errores no bloqueantes del flujo.</param>
public sealed record DependenciasSoporteOrquestacionCertificado(
    IConfiguration Configuration,
    IAprovisionarEstructuraBlobDigitalizacionCertificadoServicio AprovisionarEstructuraBlobDigitalizacionCertificado,
    ILoggerPort LoggerEventGrid);
