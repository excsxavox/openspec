namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Dtos.Compartidos;

/// <summary>
/// DTO que representa un sponsor (patrocinador)
/// </summary>
public record SponsorDto(
    /// <summary>
    /// Identificador único del sponsor
    /// </summary>
    string Id,
    
    /// <summary>
    /// Nombre del sponsor
    /// </summary>
    string Nombre,
    
    /// <summary>
    /// Código del sponsor
    /// </summary>
    string Codigo,
    
    /// <summary>
    /// Indica si el sponsor está activo
    /// </summary>
    bool Activo
);
