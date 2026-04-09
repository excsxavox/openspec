using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Fila de la vista «normal» de incentivos por puntos (columnas alineadas a la tabla de meta, ventas, puntos cobrados, no digitalizados y cumplimiento).
/// </summary>
public class IncentivosPorPuntosConsultarNormalFilaDto
{
    /// <summary>Meta de la agencia en el período en puntos (o unidad de meta del dominio cuando no aplica esquema en puntos).</summary>
    public decimal MetaAgenciaPeriodoPuntos { get; set; }

    /// <summary>Número de ventas de agencias en el período (universo y reglas del caso de uso de incentivos por agencia).</summary>
    public decimal NumeroVentasAgenciasPeriodo { get; set; }

    /// <summary>Suma de puntos cobrados en el período.</summary>
    public decimal PuntosCobradosPeriodo { get; set; }

    /// <summary>Suma de puntos no digitalizados en el período según <c>VentaRealizadaPuntosCalculadora</c>.</summary>
    public decimal PuntosNoDigitalizadosPeriodo { get; set; }

    /// <summary>Cumplimiento formateado (regla de tres puntos cobrados respecto a meta cuando la meta está en puntos).</summary>
    public string Cumplimiento { get; set; } = string.Empty;

    /// <summary>Si es <c>true</c>, la fila corresponde al agregado <c>TOTALES</c>.</summary>
    public bool EsFilaTotales { get; set; }

    /// <summary>
    /// Mapea una fila del caso de uso al contrato de esta API.
    /// </summary>
    /// <param name="fila">Fila de dominio (mensual o totales).</param>
    /// <returns>DTO para serialización JSON.</returns>
    public static IncentivosPorPuntosConsultarNormalFilaDto DesdeFilaDominio(FilaTablaIncentivosPorAgenciaDto fila)
    {
        ArgumentNullException.ThrowIfNull(fila);
        return new IncentivosPorPuntosConsultarNormalFilaDto
        {
            MetaAgenciaPeriodoPuntos = fila.MetaPeriodo,
            NumeroVentasAgenciasPeriodo = fila.VentasPeriodo,
            PuntosCobradosPeriodo = fila.PuntosCobradosPeriodo,
            PuntosNoDigitalizadosPeriodo = fila.PuntosNoDigitalizadosPeriodo,
            Cumplimiento = fila.Cumplimiento,
            EsFilaTotales = fila.EsFilaTotales
        };
    }
}
