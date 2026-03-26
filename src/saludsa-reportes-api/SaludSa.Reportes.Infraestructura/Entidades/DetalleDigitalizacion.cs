using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_rp_digitalizacion de Microsoft Fabric
/// </summary>
[Table("sl_rp_digitalizacion")]
public class DetalleDigitalizacion
{
    [Column("ID_CLIENTE_PLAN_PRODUCTO")]
    public int? IdClientePlanProducto { get; set; }

    [Column("NUMERO_CERTIFICADO")]
    public string? NumeroCertificado { get; set; }

    /// <summary>
    /// Identificador del titular en el sistema.
    /// </summary>
    [Column("ID_TITULAR")]
    public int? IdTitular { get; set; }

    [Column("IDENTIFICACION_TITULAR")]
    public string? IdentificacionTitular { get; set; }

    [Column("NOMBRE_TITULAR")]
    public string? NombreTitular { get; set; }

    /// <summary>
    /// Identificador de la persona en el sistema.
    /// </summary>
    [Column("ID_PERSONA")]
    public int? IdPersona { get; set; }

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

    /// <summary>
    /// Detalle adicional del estado del registro.
    /// </summary>
    [Column("ESTADO_DETALLE")]
    public string? EstadoDetalle { get; set; }

    [Column("SPONSOR")]
    public string? Sponsor { get; set; }

    [Column("ID_SPONSOR")]
    public short? IdSponsor { get; set; }

    /// <summary>
    /// En la tabla sl_rp_digitalizacion no existe columna SUCURSAL; se usa ID_SUCURSAL en el mapeo al DTO.
    /// </summary>
    [NotMapped]
    public string? Sucursal { get; set; }

    [Column("ID_SUCURSAL")]
    public short? IdSucursal { get; set; }

    /// <summary>
    /// Columna en Fabric: ID_PRODUCTO (int). Identificador del producto.
    /// </summary>
    [Column("ID_PRODUCTO")]
    public int? IdProducto { get; set; }

    /// <summary>
    /// Columna en Fabric: PRODUCTO. Nombre del producto.
    /// </summary>
    [Column("PRODUCTO")]
    public string? Producto { get; set; }

    /// <summary>
    /// Columna en Fabric: ID_GRUPO_PRODUCTO (smallint). Identificador del grupo de producto.
    /// </summary>
    [Column("ID_GRUPO_PRODUCTO")]
    public short? IdGrupoProducto { get; set; }

    /// <summary>
    /// Columna en Fabric: GRUPO_PRODUCTO. Nombre del grupo de producto.
    /// </summary>
    [Column("GRUPO_PRODUCTO")]
    public string? GrupoProducto { get; set; }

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

    /// <summary>
    /// Identificador del vendedor en el sistema. Columna en Fabric: smallint.
    /// </summary>
    [Column("ID_VENDEDOR")]
    public short? IdVendedor { get; set; }

    [Column("IDENTIFICACION_VENDEDOR")]
    public string? IdentificacionVendedor { get; set; }

    [Column("NOMBRE_VENDEDOR")]
    public string? NombreVendedor { get; set; }

    [Column("DOCUMENTO_DIGITALIZADO")]
    public string? DocumentoDigitalizado { get; set; }

    /// <summary>
    /// Indica si el documento tiene código de barras. Columna en Fabric: int.
    /// </summary>
    [Column("TIENE_CODIGO_BARRAS")]
    public int? TieneCodigoBarras { get; set; }

    /// <summary>
    /// Indica o contiene la referencia al archivo digitalizado. Columna en Fabric: smallint.
    /// </summary>
    [Column("DIGITALIZA_ARCHIVO")]
    public short? DigitalizaArchivo { get; set; }

    [Column("NUMERO_DOCUMENTO")]
    public long? NumeroDocumento { get; set; }

    /// <summary>
    /// Tipo de empresa asociada al registro. Columna en Fabric: int.
    /// </summary>
    [Column("TIPO_EMPRESA")]
    public int? TipoEmpresa { get; set; }
}
