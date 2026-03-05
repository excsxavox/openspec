namespace SaludSa.Compartido.Dominio.ConfiguracionVenta;

/// <summary>
/// Parametrización de ventana asociada a un componente UI (relación uno a varios).
/// Almacena la URL del JSON en Blob Storage por compañía; puede usarse en varias pantallas y por cualquier microservicio.
/// Entidad global en core (Compartido); la persistencia y migración se gestionan en Menu, no en Ventas.
/// </summary>
public class ParametrizacionVentana
{
    /// <summary>
    /// Identificador único de la parametrización.
    /// </summary>
    public Guid IdParametrizacionVentana { get; set; }

    /// <summary>
    /// Identificador del componente UI (referencia a ComponentesUI en Menu).
    /// </summary>
    public Guid IdComponenteUI { get; set; }

    /// <summary>
    /// Identificador de la compañía (tenant).
    /// </summary>
    public Guid IdCompania { get; set; }

    /// <summary>
    /// URL del archivo JSON en Blob Storage.
    /// </summary>
    public string UrlJson { get; set; } = string.Empty;

    /// <summary>
    /// Tipo de parametrización: Generic o Formulario.
    /// </summary>
    public TipoParametrizacionVentana Tipo { get; set; } = TipoParametrizacionVentana.Generic;

    /// <summary>
    /// Código que identifica la configuración (ej: consultar-cliente-config, datos-contratante, datos-bien).
    /// </summary>
    public string CodigoConfiguracion { get; set; } = string.Empty;

    /// <summary>
    /// Indica si el registro está activo.
    /// </summary>
    public bool Activo { get; set; } = true;

    /// <summary>
    /// Fecha y hora de creación del registro.
    /// </summary>
    public DateTime FechaCreacion { get; set; }

    /// <summary>
    /// Fecha y hora de la última modificación del registro.
    /// </summary>
    public DateTime FechaModificacion { get; set; }

    /// <summary>
    /// Fecha y hora de eliminación del registro (soft delete). Nulo si no está eliminado.
    /// </summary>
    public DateTime? FechaEliminacion { get; set; }

    /// <summary>
    /// Identificador del usuario que creó el registro.
    /// </summary>
    public string UsuarioCreacion { get; set; } = string.Empty;

    /// <summary>
    /// Identificador del usuario que realizó la última modificación.
    /// </summary>
    public string UsuarioModificacion { get; set; } = string.Empty;

    /// <summary>
    /// Identificador del usuario que eliminó el registro (soft delete). Nulo si no está eliminado.
    /// </summary>
    public string? UsuarioEliminacion { get; set; }
}
