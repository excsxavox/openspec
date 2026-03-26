using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Request para consultar el reporte de incentivos (resumen orquestado).
/// Extiende el contexto del reporte con identificadores de compañía e incentivo; el resto de parámetros heredan de <see cref="ContextoReporteIncentivosDto"/>.
/// </summary>
public class ConsultarReporteIncentivosRequest : ContextoReporteIncentivosDto
{
    /// <summary>
    /// Identificador de la compañía (GUID como string). Si solo se envía <see cref="ContextoReporteIncentivosDto.IdCompania"/>, el controlador copia su valor aquí.
    /// </summary>
    public string CompaniaId { get; set; } = string.Empty;

    /// <summary>
    /// Código del incentivo (ej. ResumenIncentivosInternacional).
    /// </summary>
    public string CodigoIncentivo { get; set; } = string.Empty;
}
