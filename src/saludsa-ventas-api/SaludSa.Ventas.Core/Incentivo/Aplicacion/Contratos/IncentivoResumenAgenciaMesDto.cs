namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Métricas de incentivos por agencia para un mes y un lugar concreto (vista tabular «por agencia»).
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

    /// <summary>Meta del período para este lugar según parametrización y número de ejecutivos del mes.</summary>
    public decimal MetaPeriodo { get; set; }

    /// <summary>Ventas completadas con contrato Affinity en el mes en este lugar.</summary>
    public decimal VentasPeriodo { get; set; }

    /// <summary>Puntos cobrados en el mes (misma lógica que la fila mensual, desglosada por lugar).</summary>
    public decimal PuntosCobradosPeriodo { get; set; }

    /// <summary>Cantidad de ventas del mes con documento digitalizado en este lugar.</summary>
    public decimal PuntosDigitalizadosPeriodo { get; set; }

    /// <summary>Suma de puntos «no digitalizados» del detalle de ventas realizadas para ventas que aportan al mes en este lugar.</summary>
    public decimal PuntosNoDigitalizadosPeriodo { get; set; }

    /// <summary>Cumplimiento formateado respecto a <see cref="VentasPeriodo"/> y <see cref="MetaPeriodo"/>.</summary>
    public string Cumplimiento { get; set; } = string.Empty;
}
