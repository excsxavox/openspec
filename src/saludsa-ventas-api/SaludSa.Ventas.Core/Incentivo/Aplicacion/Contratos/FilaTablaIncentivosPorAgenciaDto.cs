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
    /// Cantidad de <c>IdVendedor</c> distintos con al menos una venta en el mismo universo que <see cref="PuntosCobradosPeriodo"/>
    /// (venta completada con Affinity y fecha de venta en el mes, con CUB <c>ID_CLIENTE_PLAN_PRODUCTO</c> + <c>CMP_FECHA_PAGADA</c> en ese mes, como en <c>ContarVentasCompletadasConAffinityYPrimeraCuotaCubPagadaEnMesPorLugaresAsync</c>).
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
    /// Conteo de ventas del mes con contrato Affinity validadas como pagadas en CUB en ese mes (<c>ID_CLIENTE_PLAN_PRODUCTO</c>, <c>CMP_FECHA_PAGADA</c>); ≤ <see cref="VentasPeriodo"/>.
    /// El detalle por vendedor puede seguir mostrando puntos ponderados por plan en <c>IncentivoVentaRealizadaEjecutivoDto</c>.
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
    /// En filas mensuales: modo según <c>agencia</c> y <c>seleccionadoTodos</c> en la solicitud (<see cref="IncentivosPorAgenciaDetalleVentasHelper"/>).
    /// La fila <see cref="EsFilaTotales"/> no incluye esta lista.
    /// </summary>
    public List<IncentivoVentasMesLineaDto>? Ventas { get; set; }
}
