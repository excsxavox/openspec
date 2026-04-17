using System.Text.Json;
using System.Text.Json.Serialization;
using SaludSa.Compartido.Aplicacion.Contratos;

namespace Reportes.Aplicacion.Contratos;

/// <summary>
/// Request para exportar un reporte
/// </summary>
public record ExportarReporteRequest(
    /// <summary>
    /// Tipo de exportación (Excel, PDF, etc.)
    /// </summary>
    [property: JsonPropertyName("tipoExportacion")]
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    ExportType TipoExportacion,

    /// <summary>
    /// Nombre del reporte que se mostrará en el Excel
    /// </summary>
    [property: JsonPropertyName("nombreReporte")]
    string NombreReporte,

    /// <summary>
    /// Nombre del archivo que se generará
    /// </summary>
    [property: JsonPropertyName("nombreArchivo")]
    string NombreArchivo,

    /// <summary>
    /// Filtros de la consulta (genérico, se deserializará según el tipo de reporte)
    /// </summary>
    [property: JsonPropertyName("filtros")]
    JsonElement Filtros,

    /// <summary>
    /// ID del Sponsor para obtener el logo (opcional, futuro vendrá del token)
    /// </summary>
    [property: JsonPropertyName("sponsorId")]
    string? SponsorId = null,

    /// <summary>
    /// Mapeo personalizado de nombres de columnas (opcional)
    /// Si se proporciona, se fusionará con el mapeo automático, dando prioridad a este
    /// </summary>
    [property: JsonPropertyName("columnMappings")]
    Dictionary<string, string>? ColumnMappings = null,

    /// <summary>
    /// Perfiles Nexsa y códigos de rol para exportaciones de incentivos (Internacional / Hunter); obligatorio en esos flujos.
    /// Si se omite o viene vacío, los servicios de exportación pueden tomar <c>perfiles</c> desde <see cref="Filtros"/> (misma forma que Ventas en el JSON de consulta).
    /// </summary>
    [property: JsonPropertyName("perfiles")]
    IReadOnlyList<PerfilIncentivoExportacionEntrada>? Perfiles = null
);

