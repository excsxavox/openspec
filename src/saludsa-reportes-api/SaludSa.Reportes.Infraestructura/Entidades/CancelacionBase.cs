using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Clase base con propiedades comunes para entidades de cancelaciones (automaticas y retenidas).
/// Reduce duplicación entre CancelacionAutomatica y CancelacionRetenida.
/// </summary>
public abstract class CancelacionBase
{
    [Column("ID_SPONSOR")]
    public short? IdSponsor { get; set; }

    [Column("SPONSOR")]
    public string? Sponsor { get; set; }

    [Column("ID_SUCURSAL")]
    public int? IdSucursal { get; set; }

    [Column("SUCURSAL")]
    public string? Sucursal { get; set; }

    [Column("ID_VENDEDOR")]
    public short? IdVendedor { get; set; }

    [Column("IDENTIFICACION_VENDEDOR")]
    public string? IdentificacionVendedor { get; set; }

    [Column("NOMBRE_VENDEDOR")]
    public string? NombreVendedor { get; set; }

    [Column("CIUDAD")]
    public string? Ciudad { get; set; }

    [Column("ID_CLIENTE")]
    public int? IdCliente { get; set; }

    [Column("IDENTIFICACION_TITULAR")]
    public string? IdentificacionTitular { get; set; }

    [Column("NOMBRE_TITULAR")]
    public string? NombreTitular { get; set; }

    [Column("NUMERO_CERTIFICADO")]
    public string? NumeroCertificado { get; set; }

    [Column("FECHA_VENTA")]
    public DateTime? FechaVenta { get; set; }

    [Column("FECHA_COBERTURA_DESDE")]
    public DateTime? FechaCoberturaDesde { get; set; }

    [Column("FECHA_COBERTURA_HASTA")]
    public DateTime? FechaCoberturaHasta { get; set; }

    [Column("FECHA_REGISTRO")]
    public DateTime? FechaRegistro { get; set; }

    [Column("AMOSTRAR")]
    public string? Amostrar { get; set; }

    [Column("CUOTAS_COBRADAS")]
    public long? CuotasCobradas { get; set; }

    [Column("EJECUTIVO_CALL_CENTER")]
    public string? EjecutivoCallCenter { get; set; }

    [Column("MOTIVO_CANCELACION")]
    public string? MotivoCancelacion { get; set; }

    [Column("OBSERVACION_CANCELACION")]
    public string? ObservacionCancelacion { get; set; }

    [Column("CANAL")]
    public string? Canal { get; set; }

    [Column("ID_CLIENTE_PLAN_PRODUCTO")]
    public int? IdClientePlanProducto { get; set; }

    [Column("ID_PLAN")]
    public int? IdPlan { get; set; }

    [Column("PLAN")]
    public string? Plan { get; set; }

    [Column("ID_PRODUCTO")]
    public int? IdProducto { get; set; }

    [Column("PRODUCTO")]
    public string? Producto { get; set; }

    [Column("ID_GRUPO_PRODUCTO")]
    public short? IdGrupoProducto { get; set; }

    [Column("GRUPO_PRODUCTO")]
    public string? GrupoProducto { get; set; }

    [Column("ID_TIPO_CANCELACION")]
    public int? IdTipoCancelacion { get; set; }

    [Column("ID_JSON")]
    public string? IdJson { get; set; }

    [Column("DESCRIPCION_JSON")]
    public string? DescripcionJson { get; set; }
}
