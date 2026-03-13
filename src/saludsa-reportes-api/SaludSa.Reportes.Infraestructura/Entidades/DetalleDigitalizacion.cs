using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_rp_digitalizacion de Microsoft Fabric
/// </summary>
[Table("sl_rp_digitalizacion")]
public class DetalleDigitalizacion
{
    //Ajustar las columnas según la estructura real de tu tabla sl_rp_digitalizacion
    
    [Column("ID_CLIENTE_PLAN_PRODUCTO")]
    public int? IdClientePlanProducto { get; set; }

    [Column("NUMERO_CERTIFICADO")]
    public string? NumeroCertificado { get; set; }

    [Column("IDENTIFICACION_TITULAR")]
    public string? IdentificacionTitular { get; set; }

    [Column("NOMBRE_TITULAR")]
    public string? NombreTitular { get; set; }

    /// <summary>
    /// Fecha en que se digitalizó el documento. Columna en Fabric: FECHA_FIGITALIZACION.
    /// </summary>
    [Column("FECHA_DIGITALIZACION")]
    public DateTime? FechaDigitalizacion { get; set; }

    /// <summary>
    /// Fecha de cobertura desde (en la tabla no existe FECHA_VENTA; se usa FECHA_COBERTURA_DESDE para el reporte).
    /// </summary>
    [Column("FECHA_COBERTURA_DESDE")]
    public DateTime? FechaVenta { get; set; }

    [Column("ESTADO")]
    public string? Estado { get; set; }

    [Column("SPONSOR")]
    public string? Sponsor { get; set; }

    [Column("ID_SPONSOR")]
    public short? IdSponsor { get; set; }

    /// <summary>
    /// En la tabla sl_rp_digitalizacion no existe columna SUCURSAL; se deja sin mapear.
    /// </summary>
    [NotMapped]
    public string? Sucursal { get; set; }

    [Column("ID_SUCURSAL")]
    public short? IdSucursal { get; set; }

    /// <summary>
    /// Columna en Fabric: GRUPO_PRODUCTO.
    /// </summary>
    [Column("GRUPO_PRODUCTO")]
    public string? Producto { get; set; }

    /// <summary>
    /// Columna en Fabric: ID_GRUPO_PRODUCTO (smallint).
    /// </summary>
    [Column("ID_GRUPO_PRODUCTO")]
    public short? IdProducto { get; set; }

    [Column("PLAN")]
    public string? Plan { get; set; }

    [Column("ID_PLAN")]
    public int? IdPlan { get; set; }

    [Column("FECHA_CARGA")]
    public DateTime? FechaCarga { get; set; }

    /// <summary>
    /// Columna JSON que contiene atributos dinámicos (región, área, sucursal, etc.) - Códigos para filtrado
    /// </summary>
    [Column("ID_JSON")]
    public string? IdJson { get; set; }

    /// <summary>
    /// Columna JSON que contiene descripciones de atributos dinámicos (región, área, sucursal, etc.) - Descripciones para visualización
    /// </summary>
    [Column("DESCRIPCION_JSON")]
    public string? DescripcionJson { get; set; }

    /// <summary>
    /// Propiedad mapeada del JSON para uso en lógica de negocio (no mapeada directamente por EF como columna)
    /// </summary>
    [NotMapped]
    public Dictionary<string, object>? JsonDictionary { get; set; }

    [Column("IDENTIFICACION_VENDEDOR")]
    public string? IdentificacionVendedor { get; set; }

    [Column("NOMBRE_VENDEDOR")]
    public string? NombreVendedor { get; set; }

    [Column("DOCUMENTO_DIGITALIZADO")]
    public string? DocumentoDigitalizado { get; set; }

    [Column("NUMERO_DOCUMENTO")]
    public long? NumeroDocumento { get; set; }
}
