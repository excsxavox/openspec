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
/// NOTA: IdCompaniaRelacionada ahora contiene IdTenant de otra CompaniaNegocio, no IdCompania directamente
/// </summary>
public record CompaniaNegocioDto(
    Guid IdTenant,
    Guid IdCompania,
    Guid? IdCompaniaRelacionada, // IdTenant de otra CompaniaNegocio relacionada
    Guid IdCodigoRol,
    string CodigoRol,
    string NombreRol,
    bool Activo,
    DateTime FechaCreacion,
    DateTime FechaModificacion
);

/// <summary>
/// DTO para crear una nueva relación de negocio
/// NOTA: IdCompaniaRelacionada debe ser IdTenant de otra CompaniaNegocio relacionada
/// </summary>
public record CrearCompaniaNegocioSolicitud(
    Guid IdCompania,
    Guid? IdCompaniaRelacionada, // IdTenant de otra CompaniaNegocio relacionada
    Guid IdCodigoRol,
    string CodigoRol,
    string NombreRol
);

/// <summary>
/// DTO para actualizar una relación de negocio existente
/// NOTA: IdCompaniaRelacionada debe ser IdTenant de otra CompaniaNegocio relacionada
/// </summary>
public record ActualizarCompaniaNegocioSolicitud(
    Guid IdTenant,
    Guid? IdCompaniaRelacionada, // IdTenant de otra CompaniaNegocio relacionada
    Guid IdCodigoRol,
    string CodigoRol,
    string NombreRol
);

/// <summary>
/// DTO para respuesta de creación de relación de negocio
/// NOTA: IdCompaniaRelacionada contiene IdTenant de otra CompaniaNegocio relacionada
/// </summary>
public record CompaniaNegocioCreadoDto(
    Guid IdTenant,
    Guid IdCompania,
    Guid? IdCompaniaRelacionada, // IdTenant de otra CompaniaNegocio relacionada
    Guid IdCodigoRol,
    string CodigoRol,
    string NombreRol
);

/// <summary>
/// DTO de respuesta para una relación de negocio con información de la compañía asociada
/// NOTA: IdCompaniaRelacionada contiene IdTenant de otra CompaniaNegocio relacionada
/// </summary>
public record CompaniaNegocioConCompaniaDto(
    Guid IdTenant,
    Guid IdCompania,
    Guid? IdCompaniaRelacionada, // IdTenant de otra CompaniaNegocio relacionada
    Guid IdCodigoRol,
    string CodigoRol,
    string NombreRol,
    int? IdAffinity,
    bool Activo,
    DateTime FechaCreacion,
    DateTime? FechaModificacion,
    // Información de la compañía
    string? CodigoCompania,
    string RazonSocial,
    int TipoCompania
);

/// <summary>
/// DTO para solicitud de listado de negocios por rol con paginación
/// </summary>
public record ListarNegociosPorRolSolicitud(
    Guid IdCodigoRol,      // Requerido - ID del código de rol para filtrar
    int Page = 1,           // Número de página (mínimo 1)
    int PageSize = 10,      // Tamaño de página (entre 1 y 100)
    string? NombreCompania = null  // Opcional - Filtro por nombre de compañía (RazonSocial)
);

/// <summary>
/// DTO de respuesta paginada de negocios por rol
/// </summary>
public record NegociosPorRolPaginadosRespuesta(
    List<CompaniaNegocioConCompaniaDto> Negocios,
    int TotalRegistros,
    int NumeroPagina,
    int TamanoPagina,
    int TotalPaginas
);