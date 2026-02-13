using System.ComponentModel.DataAnnotations.Schema;

namespace Reportes.Infraestructura.Entidades;

/// <summary>
/// Entidad que representa la tabla sl_rp_dim_clientes
/// </summary>
[Table("sl_rp_dim_clientes")]
public class DimCliente
{
    /// <summary>
    /// Identificador único del cliente
    /// </summary>
    [Column("ID_CLIENTE")]
    public int? IdCliente { get; set; }

    /// <summary>
    /// Identificador único de la persona asociada
    /// </summary>
    [Column("ID_PERSONA")]
    public int? IdPersona { get; set; }

    /// <summary>
    /// Número de identificación del cliente
    /// </summary>
    [Column("CMP_IDENTIFICACION")]
    public string? Identificacion { get; set; }

    /// <summary>
    /// Nombre completo del cliente (nombres y apellidos)
    /// </summary>
    [Column("CMP_NOMBRE_COMPLETO")]
    public string? NombresApellidos { get; set; }

    /// <summary>
    /// Tipo de identificación del cliente (cédula, pasaporte, etc.)
    /// </summary>
    [Column("CMP_TIPO_IDENTIFICACION")]
    public string? TipoIdentificacion { get; set; }

    /// <summary>
    /// Fecha de nacimiento del cliente
    /// </summary>
    [Column("CMP_FECHA_NACIMIENTO")]
    public DateTime? CmpFechaNacimiento { get; set; }

    /// <summary>
    /// Correo electrónico del cliente
    /// </summary>
    [Column("CMP_EMAIL")]
    public string? CmpEmail { get; set; }

    /// <summary>
    /// Identificador único del país
    /// </summary>
    [Column("ID_PAIS")]
    public short? IdPais { get; set; }

    /// <summary>
    /// Nombre del país (nacionalidad del cliente)
    /// </summary>
    [Column("PAIS")]
    public string? Nacionalidad { get; set; }

    /// <summary>
    /// Identificador único de la ciudad
    /// </summary>
    [Column("ID_CIUDAD")]
    public short? IdCiudad { get; set; }

    /// <summary>
    /// Nombre de la ciudad donde reside el cliente
    /// </summary>
    [Column("CIUDAD")]
    public string? Ciudad { get; set; }

    /// <summary>
    /// Identificador único de la provincia
    /// </summary>
    [Column("ID_PROVINCIA")]
    public short? IdProvincia { get; set; }

    /// <summary>
    /// Nombre de la provincia donde reside el cliente
    /// </summary>
    [Column("PROVINCIA")]
    public string? Provincia { get; set; }

    /// <summary>
    /// Fecha en que se cargó el registro en el sistema
    /// </summary>
    [Column("FECHA_CARGA")]
    public DateTime? FechaCarga { get; set; }
}

