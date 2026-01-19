using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla/vista sl_rp_metricas_ventas_ejecutivo
/// Esta tabla contiene métricas pre-agregadas por ejecutivo y producto
/// </summary>
[Table("sl_rp_metricas_ventas_ejecutivo")]
public class MetricaVentaEjecutivo
{
    [Column("ID_SPONSOR")]
    public int? IdSponsor { get; set; }

    [Column("SPONSOR")]
    public string? Sponsor { get; set; }

    [Column("ID_SUCURSAL")]
    public int? IdSucursal { get; set; }

    [Column("SUCURSAL")]
    public string? Sucursal { get; set; }

    [Column("IDENTIFICACION_VENDEDOR")]
    public string? IdentificacionVendedor { get; set; }

    [Column("NOMBRE_VENDEDOR")]
    public string? NombreVendedor { get; set; }

    [Column("CARGO_VENDEDOR")]
    public string? CargoVendedor { get; set; }

    [Column("VENDIDOS")]
    public long? Vendidos { get; set; }

    [Column("COBRADOS")]
    public long? Cobrados { get; set; }

    [Column("NO_COBRADOS")]
    public long? NoCobrados { get; set; }

    [Column("ANULADOS")]
    public long? Anulados { get; set; }

    [Column("COBROS_PERIODOS_ANTERIORES")]
    public long? CobrosPeriodosAnteriores { get; set; }

    [Column("FECHA_VIGENCIA")]
    public DateTime? FechaVigencia { get; set; }

    [Column("ID_VENDEDOR")]
    public int? IdVendedor { get; set; }

    [Column("ID_PRODUCTO")]
    public int? IdProducto { get; set; }

    [Column("NOMBRE_PRODUCTO")]
    public string? NombreProducto { get; set; }

    [Column("ID_PLAN_PRODUCTO")]
    public int? IdPlanProducto { get; set; }

    [Column("PLAN")]
    public string? Plan { get; set; }

    [Column("ID_GRUPO_PRODUCTO")]
    public int? IdGrupoProducto { get; set; }

    [Column("GRUPO_PRODUCTO")]
    public string? GrupoProducto { get; set; }

    /// <summary>
    /// Columna JSON que contiene atributos dinámicos (zona, sucursal, agencia, etc.) - Códigos para filtrado
    /// </summary>
    [Column("ID_JSON")]
    public string? IdJson { get; set; }

    /// <summary>
    /// Columna JSON que contiene descripciones de atributos dinámicos (zona, sucursal, agencia, etc.) - Descripciones para visualización
    /// </summary>
    [Column("DESCRIPCION_JSON")]
    public string? DescripcionJson { get; set; }
}

