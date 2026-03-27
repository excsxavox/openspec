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
    /// Cantidad de <c>IdVendedor</c> distintos con al menos una venta completada con Affinity en el mes y lugares filtrados (sin <c>ZonificacionVenta</c>).
    /// </summary>
    public int NumeroEjecutivos { get; set; }

    /// <summary>
    /// Cantidad de ventas completadas del período con <c>IdContratoAffinity</c> informado, en los lugares filtrados.
    /// </summary>
    public decimal VentasPeriodo { get; set; }

    /// <summary>
    /// Meta del período (mensual): modelo Internacional = <c>MetaPuntosGerenteNivel1</c> (param.) × <see cref="NumeroEjecutivos"/>;
    /// otros esquemas: monto fijo o unitario × ejecutivos según <c>IncentivoParametros</c>. Cero si no aplica.
    /// </summary>
    public decimal MetaPeriodo { get; set; }

    /// <summary>
    /// Puntos del mes: ventas completadas con <c>FechaVenta</c> en el mes, con registro de cobro en <c>TEMP_HIS_CUB_PRIMER_CUOTA</c>
    /// (<c>CMP_FECHA_PAGADA</c> informada) o fila en <c>TEMP_HIS_CUB_PRIMER_CUOTA_INT</c>; puntos por <c>IdPlan</c> en parámetros o respaldo <c>MetaPuntosGerenteNivel1</c>.
    /// </summary>
    public decimal PuntosCobradosPeriodo { get; set; }

    /// <summary>
    /// Conteo de ventas del mes (mismo criterio que <see cref="VentasPeriodo"/>) con al menos un documento activo en <c>[Ventas].[Documentos]</c>
    /// (<c>IdVentas</c>) cuyo <c>CodigoDigitalizacion</c> no está en blanco. Se expone como <c>decimal</c> por el contrato de la tabla.
    /// </summary>
    public decimal PuntosDigitalizadosPeriodo { get; set; }

    /// <summary>
    /// Cumplimiento formateado para la UI (p. ej. <c>87.78%</c>).
    /// </summary>
    public string Cumplimiento { get; set; } = string.Empty;

    /// <summary>
    /// Indica si la fila corresponde al renglón de totales agregados.
    /// </summary>
    public bool EsFilaTotales { get; set; }

    /// <summary>
    /// En filas mensuales: líneas de detalle según el filtro — por ejecutivo si hay <c>idLugar</c> o <c>agencia</c> concreta;
    /// por agencia (resumen por lugar) si el filtro es solo región/zona. La fila <see cref="EsFilaTotales"/> no incluye esta lista.
    /// </summary>
    public List<IncentivoVentasMesLineaDto>? Ventas { get; set; }
}
