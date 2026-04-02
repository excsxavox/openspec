using System.Text.Json;
using System.Text.Json.Serialization;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Request HTTP para consultar incentivos por agencia. Igual que digitalización/reportes: admite <see cref="FiltrosDinamicos"/>.
/// </summary>
public class ConsultarIncentivosPorAgenciaRequest : ConsultarIncentivosPorAgenciaSolicitudDto
{
    /// <summary>
    /// Campos adicionales del JSON no mapeados a propiedades conocidas (filtros dinámicos del motor de reportes).
    /// Claves habituales: <c>region</c>, <c>zona</c>, <c>agencia</c>, <c>seleccionadoTodos</c>, <c>tipoPeriodo</c>, <c>idLugar</c>.
    /// </summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}
