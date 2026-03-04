using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_rp_detalle_pagos de Microsoft Fabric.
/// </summary>
[Table("sl_rp_detalle_pagos")]
public class DetallePago
{
    /// <summary>Identificador del pago/cuota.</summary>
    [Column("ID_PAGO_CUOTA")]
    public int? IdPagoCuota { get; set; }

    /// <summary>Identificador del cliente-plan-producto.</summary>
    [Column("ID_CLIENTE_PLAN_PRODUCTO")]
    public int? IdClientePlanProducto { get; set; }

    /// <summary>Identificador del plan-producto.</summary>
    [Column("ID_PLAN_PRODUCTO")]
    public int? IdPlanProducto { get; set; }

    /// <summary>Identificador del producto.</summary>
    [Column("ID_PRODUCTO")]
    public int? IdProducto { get; set; }

    /// <summary>Identificador del sponsor.</summary>
    [Column("ID_SPONSOR")]
    public short? IdSponsor { get; set; }

    /// <summary>Nombre del sponsor.</summary>
    [Column("SPONSOR")]
    public string? Sponsor { get; set; }

    /// <summary>Número de póliza.</summary>
    [Column("NUMERO_POLIZA")]
    public string? NumeroPoliza { get; set; }

    /// <summary>Número de certificado.</summary>
    [Column("NUMERO_CERTIFICADO")]
    public string? NumeroCertificado { get; set; }

    /// <summary>Tipo de identificación.</summary>
    [Column("TIPO_IDENTIFICACION")]
    public string? TipoIdentificacion { get; set; }

    /// <summary>Nombre del producto.</summary>
    [Column("PRODUCTO")]
    public string? Producto { get; set; }

    /// <summary>Nombre del plan.</summary>
    [Column("PLAN")]
    public string? Plan { get; set; }

    /// <summary>Tipo de cuenta.</summary>
    [Column("TIPO_CUENTA")]
    public string? TipoCuenta { get; set; }

    /// <summary>Prima total.</summary>
    [Column("PRIMA_TOTAL")]
    public decimal? PrimaTotal { get; set; }

    /// <summary>Cobro con tarjeta.</summary>
    [Column("COBRO_TARJETA")]
    public decimal? CobroTarjeta { get; set; }

    /// <summary>Prima neta.</summary>
    [Column("PRIMA_NETA")]
    public decimal? PrimaNeta { get; set; }

    /// <summary>Identificador JSON.</summary>
    [Column("ID_JSON")]
    public string? IdJson { get; set; }

    /// <summary>Descripción en formato JSON.</summary>
    [Column("DESCRIPCION_JSON")]
    public string? DescripcionJson { get; set; }

    /// <summary>Año del pago.</summary>
    [Column("ANIO_PAGO")]
    public int? AnioPago { get; set; }

    /// <summary>Mes del pago.</summary>
    [Column("MES_PAGO")]
    public int? MesPago { get; set; }

    /// <summary>Fecha año-mes (texto).</summary>
    [Column("FECHA_ANIO_MES")]
    public string? FechaAnioMes { get; set; }

    /// <summary>Fecha de carga del registro.</summary>
    [Column("FECHA_CARGA")]
    public DateTime? FechaCarga { get; set; }

    /// <summary>Sponsor alternativo (columna SPONSOR_2).</summary>
    [Column("SPONSOR_2")]
    public string? Sponsor2 { get; set; }

    /// <summary>Identificador de sucursal.</summary>
    [Column("ID_SUCURSAL")]
    public short? IdSucursal { get; set; }

    /// <summary>Número de identificación del titular.</summary>
    [Column("NUMERO_IDENTIFICACION")]
    public string? NumeroIdentificacion { get; set; }

    /// <summary>Nombres del titular.</summary>
    [Column("NOMBRES_TITULAR")]
    public string? NombresTitular { get; set; }

    /// <summary>Fecha efectiva del pago.</summary>
    [Column("FECHA_EFECTIVA_PAGO")]
    public DateTime? FechaEfectivaPago { get; set; }

    /// <summary>Fecha de cobertura.</summary>
    [Column("FECHA_COBERTURA")]
    public DateTime? FechaCobertura { get; set; }

    /// <summary>Fecha real del primer pago.</summary>
    [Column("FECHA_REAL_PRIMER_PAGO")]
    public DateTime? FechaRealPrimerPago { get; set; }

    /// <summary>Fecha de proceso.</summary>
    [Column("FECHA_PROCESO")]
    public DateTime? FechaProceso { get; set; }

    /// <summary>Identificador del grupo de producto.</summary>
    [Column("ID_GRUPO_PRODUCTO")]
    public short? IdGrupoProducto { get; set; }

    /// <summary>Nombre del grupo de producto.</summary>
    [Column("GRUPO_PRODUCTO")]
    public string? GrupoProducto { get; set; }

    /// <summary>Impuesto retenido.</summary>
    [Column("IMPUESTO_RETENIDO")]
    public decimal? ImpuestoRetenido { get; set; }

    /// <summary>Identificador del estado del pago.</summary>
    [Column("ID_ESTADO_DE_PAGO")]
    public short? IdEstadoDePago { get; set; }

    /// <summary>Fecha a pagar.</summary>
    [Column("FECHA_A_PAGAR")]
    public DateTime? FechaAPagar { get; set; }

    /// <summary>Período.</summary>
    [Column("PERIODO")]
    public int? Periodo { get; set; }
}
