using System.Text.Json.Serialization;

namespace Reportes.Aplicacion.Contratos;

/// <summary>
/// Respuesta de exportación de reporte con nombre de archivo y contenido en base64.
/// El frontend debe decodificar el content y usar fileName para la descarga.
/// </summary>
/// <param name="FileName">Nombre del archivo generado (ej. RptVentasDesempeno_Usuario_20260213_0001.xlsx).</param>
/// <param name="Content">Contenido del archivo codificado en base64.</param>
public record ExportarReporteRespuestaDto(
    [property: JsonPropertyName("fileName")]
    string FileName,

    [property: JsonPropertyName("content")]
    string Content
);
