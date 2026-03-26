using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

/// <summary>
/// Agrupa los servicios de enriquecimiento de request de certificado (sin registro y con registro en Affinity).
/// </summary>
/// <param name="SinRegistro">Servicio de enriquecimiento sin registro en Affinity</param>
/// <param name="ConRegistro">Servicio de enriquecimiento con registro en Affinity</param>
public sealed record ServiciosEnriquecimientoCertificado(
    IEnriquecerCertificadoRequestDesdeVentaServicio SinRegistro,
    IEnriquecerCertificadoRequestDesdeVentaConRegistroServicio ConRegistro);
