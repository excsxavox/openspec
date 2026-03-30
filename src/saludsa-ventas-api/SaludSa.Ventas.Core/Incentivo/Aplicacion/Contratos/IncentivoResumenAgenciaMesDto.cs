namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Métricas por sucursal/lugar en la vista «ejecutivo» de producto; en JSON va en <see cref="IncentivoVentasMesLineaDto.ResumenAgencia"/> con <see cref="IncentivoVentasMesLineaDto.Tipo"/> <c>Ejecutivo</c>.
/// </summary>
public class IncentivoResumenAgenciaMesDto
{
    /// <summary>Identificador del lugar (agencia/sucursal).</summary>
    public Guid IdLugar { get; set; }

    /// <summary>Código numérico de agencia si se puede inferir del nombre (p. ej. prefijo «800» en «800 AG. Matriz»).</summary>
    public string? CodigoAgencia { get; set; }

    /// <summary>Nombre del lugar para la UI.</summary>
    public string? NombreAgencia { get; set; }

    /// <summary>Ruta jerárquica de la zona asociada al lugar (región / zona), si el servicio de usuarios la aporta.</summary>
    public string? RutaJerarquia { get; set; }

    /// <summary>Cantidad de <c>IdVendedor</c> distintos con venta completada Affinity en el mes en este lugar.</summary>
    public int NumeroEjecutivos { get; set; }

    /// <summary>
    /// Número de vendedores por mes del rango <c>FechaInicio</c>–<c>FechaFin</c> de la solicitud, para esta agencia (columnas dinámicas tipo ENE–2025, FEB–2025).
    /// <see cref="NumeroEjecutivos"/> repite el valor del mes de la fila de tabla en curso.
    /// </summary>
    public List<IncentivoNumeroEjecutivosPorMesElementoDto> NumeroEjecutivosPorMes { get; set; } = new List<IncentivoNumeroEjecutivosPorMesElementoDto>();

    /// <summary>Meta del período para este lugar según parametrización y número de ejecutivos del mes.</summary>
    public decimal MetaPeriodo { get; set; }

    /// <summary>Ventas completadas con contrato Affinity en el mes en este lugar.</summary>
    public decimal VentasPeriodo { get; set; }

    /// <summary>Suma de puntos cobrados en el mes en este lugar según parametrización de planes (misma regla que la fila mensual y el detalle por ejecutivo).</summary>
    public decimal PuntosCobradosPeriodo { get; set; }

    /// <summary>Suma de puntos de plan para ventas digitalizadas y cobradas en el período en este lugar (misma regla que la fila mensual).</summary>
    public decimal PuntosDigitalizadosPeriodo { get; set; }

    /// <summary>Suma de puntos «no digitalizados» del detalle de ventas realizadas para ventas que aportan al mes en este lugar.</summary>
    public decimal PuntosNoDigitalizadosPeriodo { get; set; }

    /// <summary>Cumplimiento formateado respecto a <see cref="VentasPeriodo"/> y <see cref="MetaPeriodo"/>.</summary>
    public string Cumplimiento { get; set; } = string.Empty;
}
