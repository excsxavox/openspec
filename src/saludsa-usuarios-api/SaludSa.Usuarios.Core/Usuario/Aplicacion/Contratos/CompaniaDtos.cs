namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

/// <summary>
/// DTO de respuesta para una compañía en el listado
/// </summary>
public record CompaniaItemDto(
    Guid IdCompania,
    string? CodigoCompania,
    string RazonSocial
);

/// <summary>
/// DTO de respuesta para una relación de negocio (CompaniaNegocio)
/// </summary>
public record CompaniaNegocioDto(
    Guid IdTenant,
    Guid IdCompania,
    Guid? IdCompaniaRelacionada,
    Guid IdCodigoRol,
    string CodigoRol,
    string NombreRol,
    bool Activo,
    DateTime FechaCreacion,
    DateTime FechaModificacion
);

/// <summary>
/// DTO para crear una nueva relación de negocio
/// </summary>
public record CrearCompaniaNegocioSolicitud(
    Guid IdCompania,
    Guid? IdCompaniaRelacionada,
    Guid IdCodigoRol,
    string CodigoRol,
    string NombreRol
);

/// <summary>
/// DTO para actualizar una relación de negocio existente
/// </summary>
public record ActualizarCompaniaNegocioSolicitud(
    Guid IdTenant,
    Guid? IdCompaniaRelacionada,
    Guid IdCodigoRol,
    string CodigoRol,
    string NombreRol
);

/// <summary>
/// DTO para respuesta de creación de relación de negocio
/// </summary>
public record CompaniaNegocioCreadoDto(
    Guid IdTenant,
    Guid IdCompania,
    Guid? IdCompaniaRelacionada,
    Guid IdCodigoRol,
    string CodigoRol,
    string NombreRol
);

/// <summary>
/// DTO de respuesta para una relación de negocio con información de la compañía asociada
/// </summary>
public record CompaniaNegocioConCompaniaDto(
    Guid IdTenant,
    Guid IdCompania,
    Guid? IdCompaniaRelacionada,
    Guid IdCodigoRol,
    string CodigoRol,
    string NombreRol,
    bool Activo,
    DateTime FechaCreacion,
    DateTime FechaModificacion,
    // Información de la compañía
    string? CodigoCompania,
    string RazonSocial,
    int TipoCompania
);