namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// DTO que representa un cliente en listados con información resumida.
/// Con IdSponsor: una fila por (identificador, sponsor), priorizando Titular.
/// Sin IdSponsor: una fila por persona (identificador), NombreSponsor "Todos" y NombresSponsors con la lista de sponsors.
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
    /// Ubicación del cliente (nombre de la ciudad)
    /// </summary>
    string Ubicacion,
    
    /// <summary>
    /// ID de ubicación (GUID de la ciudad)
    /// </summary>
    string IdUbicacion,
    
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
    bool Activo,

    /// <summary>
    /// Titulares asociados en ventas cuando el cliente es contratante. Vacío si no es contratante o no tiene titulares distintos.
    /// </summary>
    IReadOnlyList<TitularListadoDto>? TitularesAsociados = null,

    /// <summary>
    /// Cuando la consulta no filtra por IdSponsor, contiene todos los nombres de sponsors con los que aparece la persona (una sola fila por persona).
    /// </summary>
    IReadOnlyList<string>? NombresSponsors = null
);
