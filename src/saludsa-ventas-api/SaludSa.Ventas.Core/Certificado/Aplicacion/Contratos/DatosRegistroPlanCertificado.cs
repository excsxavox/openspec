namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

/// <summary>
/// Agrupa los datos obtenidos del registro en Affinity y del plan para la construcción del request enriquecido.
/// </summary>
/// <param name="NumeroCertificado">Número de certificado generado por Affinity</param>
/// <param name="IdContratoAffinity">Identificador del contrato generado por Affinity</param>
/// <param name="NombrePlan">Nombre del plan obtenido desde el catálogo</param>
/// <param name="IsContentCovered">Indica si la cobertura de contenido está incluida</param>
/// <param name="IsStructureCovered">Indica si la cobertura de estructura está incluida</param>
/// <param name="HtmlCoberturas">HTML de filas de coberturas procesado desde el catálogo</param>
public sealed record DatosRegistroPlanCertificado(
    string? NumeroCertificado,
    long? IdContratoAffinity,
    string NombrePlan,
    bool? IsContentCovered,
    bool? IsStructureCovered,
    string? HtmlCoberturas = null);
