namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Modelos;

/// <summary>
/// Fila candidata de vínculo incentivo–API–regla con vigencia de regla, para filtrado en memoria al resolver parametrización.
/// </summary>
public sealed record ParametrizacionIncentivoCandidataApiReglaFila(
    Guid IdIncentivoApiRegla,
    string Ruta,
    string Tipo,
    string? Query,
    string ParametrosEntrada,
    string ParametrosSalida,
    string ReglaParametrosSalida,
    string? XStageCode,
    string? XPlan,
    DateOnly? FechaInicioVigencia,
    DateOnly? FechaFinVigencia);
