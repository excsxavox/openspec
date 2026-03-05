using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Menu.Core.Dominio.ConfiguracionVenta;

/// <summary>
/// Parametrización de ventana asociada a un componente UI (relación uno a varios).
/// Almacena la URL del JSON en Blob Storage por compañía; la tabla se gestiona en el microservicio Menú.
/// Los campos de auditoría y compañía se definen mediante herencia de <see cref="EntidadAuditableConCompania"/>.
/// </summary>
public class ParametrizacionVentana : EntidadAuditableConCompania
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
}
