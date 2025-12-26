using System.ComponentModel.DataAnnotations;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

/// <summary>
/// Request para obtener grupos de productos filtrados por sponsor y tipo de cliente
/// </summary>
public class ObtenerGruposProductoRequest
{
    /// <summary>
    /// Identificador del Sponsor (Empresa)
    /// </summary>
    [Required(ErrorMessage = "El identificador del sponsor es obligatorio")]
    [Range(1, int.MaxValue, ErrorMessage = "El identificador del sponsor debe ser mayor a 0")]
    public int SponsorId { get; set; }

    /// <summary>
    /// ID del tipo de documento del cliente (debe existir en catálogo tiposIdentificacion)
    /// Ejemplo: 1 = Cédula, 2 = Pasaporte, 3 = RUC
    /// El sistema determina automáticamente si es persona Natural o Jurídica según este ID
    /// </summary>
    [Required(ErrorMessage = "El tipo de documento es obligatorio")]
    [Range(1, int.MaxValue, ErrorMessage = "El tipo de documento debe ser mayor a 0")]
    public int TipoDocumentoId { get; set; }
}

/// <summary>
/// Response con los grupos de productos disponibles para el cliente
/// </summary>
public class ObtenerGruposProductoResponse
{
    /// <summary>
    /// Identificador del sponsor
    /// </summary>
    public int SponsorId { get; set; }

    /// <summary>
    /// Nombre del sponsor
    /// </summary>
    public string? NombreSponsor { get; set; }

    /// <summary>
    /// Tipo de cliente determinado (NATURAL o JURIDICO)
    /// </summary>
    public string TipoCliente { get; set; } = string.Empty;

    /// <summary>
    /// Lista de grupos de productos disponibles
    /// </summary>
    public List<GrupoProductoDto> Grupos { get; set; } = new();

    /// <summary>
    /// Total de grupos retornados
    /// </summary>
    public int TotalGrupos { get; set; }
}

/// <summary>
/// Información de un grupo de producto
/// </summary>
public class GrupoProductoDto
{
    /// <summary>
    /// Identificador único del grupo
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Código del grupo (puede ser personalizado por sponsor)
    /// </summary>
    public string? Codigo { get; set; }

    /// <summary>
    /// Nombre del grupo de producto
    /// </summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>
    /// Descripción del grupo (opcional)
    /// </summary>
    public string? Descripcion { get; set; }

    /// <summary>
    /// Orden de presentación (menor = primero)
    /// </summary>
    public int Orden { get; set; }

    /// <summary>
    /// Indica si el grupo está activo
    /// </summary>
    public bool Activo { get; set; }

    /// <summary>
    /// Tipo de cliente al que aplica (NATURAL, JURIDICO, AMBOS)
    /// </summary>
    public string? TipoCliente { get; set; }

    /// <summary>
    /// Cantidad de productos en el grupo
    /// </summary>
    public int CantidadProductos { get; set; }

    /// <summary>
    /// Metadata adicional del grupo (si existe)
    /// </summary>
    public Dictionary<string, object>? Metadata { get; set; }
}

/// <summary>
/// Resultado de la operación de obtener grupos de productos
/// </summary>
public record ObtenerGruposProductoResultado(
    bool Exitoso,
    ObtenerGruposProductoResponse? Data = null,
    string? MensajeError = null,
    List<string>? Errores = null
);

