namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

/// <summary>
/// Agrupa los datos del plan relacionados con nombre y coberturas para la generación del certificado
/// </summary>
/// <param name="NombrePlan">Nombre del plan obtenido desde el catálogo</param>
/// <param name="IsContentCovered">Indica si la cobertura de contenido está incluida</param>
/// <param name="IsStructureCovered">Indica si la cobertura de estructura está incluida</param>
public sealed record DatosPlanCertificado(
    string? NombrePlan,
    bool? IsContentCovered,
    bool? IsStructureCovered);
