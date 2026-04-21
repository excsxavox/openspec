using System.Text.Json.Serialization;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Representa una fila de la tabla de incentivos por agencia (un mes o la fila de totales).
/// </summary>
public class FilaTablaIncentivosPorAgenciaDto
{
    /// <summary>
    /// Etiqueta del mes (p. ej. <c>ENE - 2025</c>) o texto de totales.
    /// </summary>
    public string Mes { get; set; } = string.Empty;

    /// <summary>
    /// Primer día del mes calendario de la fila (solo filas mensuales); no se serializa en JSON. Permite cruzar con la precarga CUB por mes.
    /// </summary>
    [JsonIgnore]
    public DateTime? ReferenciaPrimerDiaMesCalendario { get; set; }

    /// <summary>
    /// Cantidad de ejecutivos del período: por defecto <c>IdVendedor</c> distintos con venta en el universo filtrado (CUB o Hunter).
    /// Si la solicitud activa ejecutivos desde presupuesto (p. ej. <c>incentivos-por-puntos/consultar-total</c>), es la suma de <c>NumeroVendedores</c>
    /// en <c>Incentivos.Presupuesto</c> para <c>IdCompania</c> y lugares del alcance.
    /// </summary>
    public int NumeroEjecutivos { get; set; }

    /// <summary>
    /// Cantidad de ventas completadas del mes con <c>IdContratoAffinity</c> informado y positivo en <c>Ventas</c> (sin exigir CUB),
    /// en los lugares y rango de fechas de la consulta; en flujo Hunter sigue el criterio de ese flujo (zonificación).
    /// </summary>
    public decimal VentasPeriodo { get; set; }

    /// <summary>
    /// Meta del período (mensual): modelo Internacional = <c>MetaPuntosGerenteNivel1</c> (param.) × <see cref="NumeroEjecutivos"/>;
    /// otros esquemas: monto fijo o unitario × ejecutivos según <c>IncentivoParametros</c>. Cero si no aplica.
    /// </summary>
    public decimal MetaPeriodo { get; set; }

    /// <summary>
    /// Si es <c>true</c>, la meta está en puntos y el cumplimiento sigue la regla de tres
    /// <c>PuntosCobradosPeriodo / MetaPeriodo × 100</c>; si es <c>false</c>, <c>VentasPeriodo / MetaPeriodo × 100</c>.
    /// </summary>
    public bool MetaPeriodoEsMetaEnPuntos { get; set; }

    /// <summary>
    /// Suma de <c>PuntosCobrados + PuntosCobradosMesesAnteriores</c> del calculador por cada venta del merge CUB del mes
    /// (<strong>una sola vez por <c>IdVentas</c></strong>), con mapas de <c>IncentivoParametros</c>; no es el conteo de ventas ni la suma por líneas de agrupación duplicadas.
    /// </summary>
    public decimal PuntosCobradosPeriodo { get; set; }

    /// <summary>
    /// Suma de <c>PuntosCobrados</c> + <c>PuntosCobradosMesesAnteriores</c> del calculador solo para ventas del merge CUB
    /// con documento activo y <c>NumeroCertificado</c> no nulo ni blanco (misma regla de puntos que la columna de cobrados, universo filtrado).
    /// </summary>
    public decimal PuntosDigitalizadosPeriodo { get; set; }

    /// <summary>
    /// Suma de <c>PuntosNoDigitalizados</c> de <see cref="SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers.VentaRealizadaPuntosCalculadora"/> en el mes
    /// sobre el merge CUB (misma parametrización de planes que <see cref="PuntosCobradosPeriodo"/>).
    /// </summary>
    public decimal PuntosNoDigitalizadosPeriodo { get; set; }

    /// <summary>
    /// Cantidad de ventas del mes en el universo CUB de la precarga (filas con primera cuota) que tienen documento activo
    /// con <c>NumeroCertificado</c> no blanco en <c>Ventas.Documentos</c>.
    /// </summary>
    public decimal VentasDigitalizadasPeriodo { get; set; }

    /// <summary>
    /// Cumplimiento formateado para la UI (p. ej. <c>87.78%</c>).
    /// </summary>
    public string Cumplimiento { get; set; } = string.Empty;

    /// <summary>
    /// Indica si la fila corresponde al renglón de totales agregados.
    /// </summary>
    public bool EsFilaTotales { get; set; }

    /// <summary>
    /// En filas mensuales: modo según <c>agencia</c> y <c>seleccionadoTodos</c> en la solicitud (<see cref="IncentivosPorAgenciaDetalleVentasHelper"/>).
    /// La fila <see cref="EsFilaTotales"/> no incluye esta lista.
    /// </summary>
    public List<IncentivoVentasMesLineaDto>? Ventas { get; set; }
}
