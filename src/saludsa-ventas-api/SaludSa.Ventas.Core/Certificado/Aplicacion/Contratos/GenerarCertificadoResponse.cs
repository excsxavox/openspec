namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

/// <summary>
/// Response con los certificados HTML procesados
/// </summary>
public record GenerarCertificadoResponse(
    List<string> PlantillasHtml,
    int TotalPlantillas,
    int VariablesReemplazadas,
    List<string> VariablesEncontradas
);
