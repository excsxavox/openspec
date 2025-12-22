namespace SaludSa.Ventas.Core.Certificado.Dominio.Puertos;

/// <summary>
/// Puerto (interfaz) para comunicarse directamente con la API de Affinity
/// </summary>
public interface IAffinityApiPort
{
    /// <summary>
    /// Obtiene TODAS las plantillas HTML del certificado directamente desde Affinity.
    /// Affinity retorna múltiples plantillas en el array html_content[].
    /// </summary>
    Task<List<string>?> ObtenerPlantillasCertificadoAsync(
        int clientTypeId,
        int planId,
        int paymentTypeId,
        CancellationToken cancellationToken = default);
}

