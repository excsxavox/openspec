namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

/// <summary>
/// Response con los certificados HTML procesados
/// </summary>
public class GenerarCertificadoResponse
{
    /// <summary>
    /// Lista de plantillas HTML procesadas con las variables reemplazadas.
    /// Affinity puede retornar múltiples plantillas en el array html_content[].
    /// Todas las plantillas tienen las variables reemplazadas con los mismos datos.
    /// </summary>
    public List<string> PlantillasHtml { get; set; } = new();

    /// <summary>
    /// Cantidad total de plantillas procesadas
    /// </summary>
    public int TotalPlantillas { get; set; }

    /// <summary>
    /// Cantidad de variables encontradas y reemplazadas (en la primera plantilla)
    /// </summary>
    public int VariablesReemplazadas { get; set; }

    /// <summary>
    /// Lista de variables encontradas en el template
    /// </summary>
    public List<string> VariablesEncontradas { get; set; } = new();
}

