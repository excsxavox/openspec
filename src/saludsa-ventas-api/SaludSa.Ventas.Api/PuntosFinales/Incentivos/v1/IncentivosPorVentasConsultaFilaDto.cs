using System.Text.Json.Serialization;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Una fila de la tabla «Ventas realizadas» expuesta por <c>incentivos-por-ventas/consultar</c> (cabeceras ciudad/departamento van en el padre).
/// </summary>
public sealed class IncentivosPorVentasConsultaFilaDto
{
    /// <summary>Etiqueta del mes (p. ej. <c>OCT - 2024</c>) o <c>TOTALES</c>.</summary>
    [JsonPropertyName("periodo")]
    public string Periodo { get; set; } = string.Empty;

    /// <summary>Número de vendedores/ejecutivos del periodo de la fila.</summary>
    [JsonPropertyName("numeroVendedores")]
    public int NumeroVendedores { get; set; }

    /// <summary>Meta del departamento en el periodo (misma unidad que ventas para el cálculo de cumplimiento).</summary>
    [JsonPropertyName("metaDepartamentoEnElPeriodo")]
    public decimal MetaDepartamentoEnElPeriodo { get; set; }

    /// <summary>Ventas del departamento en el periodo.</summary>
    [JsonPropertyName("ventasDepartamentoEnElPeriodo")]
    public decimal VentasDepartamentoEnElPeriodo { get; set; }

    /// <summary>Cumplimiento formateado (regla de tres ventas/meta).</summary>
    [JsonPropertyName("cumplimiento")]
    public string Cumplimiento { get; set; } = string.Empty;

    /// <summary>Indica si la fila es el agregado <c>TOTALES</c>.</summary>
    [JsonPropertyName("esFilaTotales")]
    public bool EsFilaTotales { get; set; }

    /// <summary>
    /// Mapea la fila de dominio al contrato de la API de ventas realizadas.
    /// </summary>
    /// <param name="fila">Fila mensual o de totales del caso de uso.</param>
    /// <returns>DTO listo para serializar con nombres de propiedad alineados a la UI.</returns>
    public static IncentivosPorVentasConsultaFilaDto DesdeFilaDominio(FilaTablaIncentivosPorAgenciaDto fila)
    {
        ArgumentNullException.ThrowIfNull(fila);
        return new IncentivosPorVentasConsultaFilaDto
        {
            Periodo = fila.Mes,
            NumeroVendedores = fila.NumeroEjecutivos,
            MetaDepartamentoEnElPeriodo = fila.MetaPeriodo,
            VentasDepartamentoEnElPeriodo = fila.VentasPeriodo,
            Cumplimiento = fila.Cumplimiento,
            EsFilaTotales = fila.EsFilaTotales
        };
    }
}
