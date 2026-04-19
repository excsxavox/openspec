using System.Text.Json.Serialization;
using SaludSa.Compartido.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Respuesta de <c>POST api/ventas/v1/incentivos-por-ventas/consultar</c>: misma tubería que <c>consultar-total</c> (precarga sin CUB, ventas Affinity y zonificación),
/// con forma de contrato alineada a la tabla «Ventas realizadas» (ciudad, departamento y columnas de periodo / meta / ventas / cumplimiento).
/// </summary>
public sealed class IncentivosPorVentasConsultarRespuestaDto
{
    /// <summary>Texto de ciudad según filtro <c>region</c> (p. ej. «Quito»).</summary>
    [JsonPropertyName("ciudad")]
    public string Ciudad { get; set; } = string.Empty;

    /// <summary>Texto de departamento según <c>zona</c> o <c>agencia</c> (p. ej. «COMERCIAL - CALL CENTER»).</summary>
    [JsonPropertyName("departamento")]
    public string Departamento { get; set; } = string.Empty;

    /// <summary>Filas mensuales y fila <c>TOTALES</c> con nombres de propiedad para la UI.</summary>
    [JsonPropertyName("filas")]
    public List<IncentivosPorVentasConsultaFilaDto> Filas { get; set; } = new();

    /// <summary>Presente cuando el cuerpo incluye <c>pagina</c> y <c>tamanoPagina</c>.</summary>
    [JsonPropertyName("paginado")]
    public InformacionPaginacion? Paginado { get; set; }
}
