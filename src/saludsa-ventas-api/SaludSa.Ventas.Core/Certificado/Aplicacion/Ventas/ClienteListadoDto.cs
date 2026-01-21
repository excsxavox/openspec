namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// DTO que representa un cliente en listados con información resumida
/// </summary>
public record ClienteListadoDto(
    /// <summary>
    /// Identificador único del cliente
    /// </summary>
    string Id,
    
    /// <summary>
    /// Nombre completo del cliente
    /// </summary>
    string Nombre,
    
    /// <summary>
    /// Número de identificación (cédula, RUC, etc.)
    /// </summary>
    string Identificador,
    
    /// <summary>
    /// Tipo de identificador (CI, RUC, etc.)
    /// </summary>
    string TipoIdentificador,
    
    /// <summary>
    /// Ubicación del cliente (ciudad, provincia)
    /// </summary>
    string Ubicacion,
    
    /// <summary>
    /// Rol del cliente (Titular, Contratante, etc.)
    /// </summary>
    string Rol,
    
    /// <summary>
    /// Iniciales del cliente para mostrar en avatares
    /// </summary>
    string Iniciales,
    
    /// <summary>
    /// Identificador del sponsor asociado
    /// </summary>
    string IdSponsor,
    
    /// <summary>
    /// Nombre del sponsor asociado
    /// </summary>
    string NombreSponsor,
    
    /// <summary>
    /// Indica si el cliente está activo
    /// </summary>
    bool Activo
);
