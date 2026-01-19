using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_rp_dim_clientes
/// </summary>
[Table("sl_rp_dim_clientes")]
public class DimCliente
{
    [Column("ID_CLIENTE")]
    public int? IdCliente { get; set; }

    [Column("ID_PERSONA")]
    public int? IdPersona { get; set; }

    [Column("CMP_IDENTIFICACION")]
    public string? Identificacion { get; set; }

    [Column("CMP_NOMBRE_COMPLETO")]
    public string? NombresApellidos { get; set; }

    [Column("CMP_TIPO_IDENTIFICACION")]
    public string? TipoIdentificacion { get; set; }

    [Column("CMP_FECHA_NACIMIENTO")]
    public DateTime? CmpFechaNacimiento { get; set; }

    [Column("CMP_EMAIL")]
    public string? CmpEmail { get; set; }

    [Column("ID_PAIS")]
    public short? IdPais { get; set; }

    [Column("PAIS")]
    public string? Nacionalidad { get; set; }

    [Column("ID_CIUDAD")]
    public short? IdCiudad { get; set; }

    [Column("CIUDAD")]
    public string? Ciudad { get; set; }

    [Column("ID_PROVINCIA")]
    public short? IdProvincia { get; set; }

    [Column("PROVINCIA")]
    public string? Provincia { get; set; }

    [Column("FECHA_CARGA")]
    public DateTime? FechaCarga { get; set; }
}

