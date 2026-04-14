using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Una fila de la tabla de incentivos por puntos por mes (o la fila <c>TOTALES>), alineada a la UI (MES, ejecutivos, meta, ventas, puntos, cumplimiento).
/// </summary>
public class IncentivosPorPuntosTablaPorMesFilaDto
{
    /// <summary>Etiqueta del mes (p. ej. <c>ENE - 2025</c>) o <c>TOTALES</c>.</summary>
    public string Mes { get; set; } = string.Empty;

    /// <summary>Número de ejecutivos del período (fila mensual o suma en <c>TOTALES</c>).</summary>
    public int NumeroEjecutivos { get; set; }

    /// <summary>Meta del período en la misma unidad que usa el dominio (puntos si <see cref="MetaPeriodoEsEnPuntos"/> es verdadero).</summary>
    public decimal MetaPeriodoPuntos { get; set; }

    /// <summary>Si es <c>true</c>, <see cref="MetaPeriodoPuntos"/> es meta en puntos; si es <c>false</c>, la meta está en otro esquema (p. ej. ventas).</summary>
    public bool MetaPeriodoEsEnPuntos { get; set; }

    /// <summary>Cantidad de ventas del período en el universo filtrado.</summary>
    public decimal NumeroVentasPeriodo { get; set; }

    /// <summary>Suma de puntos cobrados en el período.</summary>
    public decimal PuntosCobradosPeriodo { get; set; }

    /// <summary>Suma de puntos digitalizados en el período.</summary>
    public decimal PuntosDigitalizadosPeriodo { get; set; }

    /// <summary>Cumplimiento formateado para la UI (p. ej. <c>87.78%</c>).</summary>
    public string Cumplimiento { get; set; } = string.Empty;

    /// <summary>Indica la fila agregada <c>TOTALES</c>.</summary>
    public bool EsFilaTotales { get; set; }

    /// <summary>
    /// Mapea una fila del caso de uso de incentivos por agencia al contrato de esta API.
    /// </summary>
    /// <param name="fila">Fila de dominio (mensual o totales).</param>
    /// <returns>DTO para serialización JSON.</returns>
    public static IncentivosPorPuntosTablaPorMesFilaDto DesdeFilaDominio(FilaTablaIncentivosPorAgenciaDto fila)
    {
        ArgumentNullException.ThrowIfNull(fila);
        return new IncentivosPorPuntosTablaPorMesFilaDto
        {
            Mes = fila.Mes,
            NumeroEjecutivos = fila.NumeroEjecutivos,
            MetaPeriodoPuntos = fila.MetaPeriodo,
            MetaPeriodoEsEnPuntos = fila.MetaPeriodoEsMetaEnPuntos,
            NumeroVentasPeriodo = fila.VentasPeriodo,
            PuntosCobradosPeriodo = fila.PuntosCobradosPeriodo,
            PuntosDigitalizadosPeriodo = fila.PuntosDigitalizadosPeriodo,
            Cumplimiento = fila.Cumplimiento,
            EsFilaTotales = fila.EsFilaTotales
        };
    }
}
