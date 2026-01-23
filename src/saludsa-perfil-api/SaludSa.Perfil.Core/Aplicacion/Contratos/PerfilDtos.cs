namespace SaludSa.Perfil.Core.Aplicacion.Contratos;

/// <summary>
/// DTO para el listado de perfiles del sistema
/// </summary>
public record PerfilItemDto(
    Guid IdPerfil,
    string CodigoPerfil,
    string NombrePerfil,
    string? DescripcionPerfil,
    bool Activo,
    Guid IdCompania, // NOTA: Este campo contiene IdTenant de CompaniaNegocio, no IdCompania directo de la tabla Companias
    int? IdAffinity
);

/// <summary>
/// DTO para componente UI relacionado con perfil
/// Combina datos del ComponenteUI (obtenido vía gRPC) con la relación PerfilComponenteUI
/// </summary>
public record PerfilComponenteUIDto(
    Guid IdPerfilComponente,        // ID de la relación PerfilComponenteUI
    Guid IdComponenteUI,             // ID del componente
    string CodigoComponente,         // Del ComponenteMenuVO (gRPC)
    string NombreComponente,         // Del ComponenteMenuVO (gRPC)
    string? Ruta,                    // Del ComponenteMenuVO (gRPC)
    string? Icono,                   // Del ComponenteMenuVO (gRPC)
    int Orden,                       // Del ComponenteMenuVO (gRPC)
    bool EsVisibleComponente,        // Del ComponenteMenuVO (gRPC)
    Guid? IdComponentePadre,         // Del ComponenteMenuVO (gRPC)
    bool EsVisiblePerfil,            // De PerfilComponenteUI (relación)
    bool Activo                      // De PerfilComponenteUI (relación activa)
);

/// <summary>
/// DTO para el detalle completo del perfil con sus componentes UI relacionados
/// </summary>
public record PerfilDetalleCompletoDto(
    Guid IdPerfil,
    string CodigoPerfil,
    string NombrePerfil,
    string? DescripcionPerfil,
    Guid IdCompania, // NOTA: Este campo contiene IdTenant de CompaniaNegocio, no IdCompania directo de la tabla Companias
    bool Activo,
    List<PerfilComponenteUIDto> ComponentesUI
);

/// <summary>
/// DTO para componente UI en la solicitud de creación
/// </summary>
public record ComponenteUICrearDto(
    Guid IdComponenteUI,
    bool EsVisible
);

/// <summary>
/// DTO para solicitud de creación de perfil
/// </summary>
public record CrearPerfilSolicitud(
    string CodigoPerfil,
    string NombrePerfil,
    string? DescripcionPerfil,
    Guid? IdCompania,  // Opcional: si no viene, se toma del token JWT. NOTA: Debe ser IdTenant de CompaniaNegocio
    bool Activo,
    List<ComponenteUICrearDto> ComponentesUI
);

/// <summary>
/// DTO para respuesta de creación de perfil
/// </summary>
public record PerfilCreadoDto(
    Guid IdPerfil,
    string CodigoPerfil,
    string NombrePerfil,
    Guid IdCompania, // NOTA: Este campo contiene IdTenant de CompaniaNegocio, no IdCompania directo de la tabla Companias
    bool Activo,
    int TotalComponentesAsignados
);

/// <summary>
/// DTO para solicitud de actualización de perfil
/// </summary>
public record ActualizarPerfilSolicitud(
    Guid IdPerfil,                    // ID del perfil a actualizar
    string NombrePerfil,
    string? DescripcionPerfil,
    bool Activo,
    List<ComponenteUICrearDto> ComponentesUI
);

/// <summary>
/// DTO para respuesta de actualización de perfil
/// </summary>
public record PerfilActualizadoDto(
    Guid IdPerfil,
    string CodigoPerfil,
    string NombrePerfil,
    Guid IdCompania, // NOTA: Este campo contiene IdTenant de CompaniaNegocio, no IdCompania directo de la tabla Companias
    bool Activo,
    int TotalComponentesAsignados,
    int ComponentesCreados,           // Nuevas relaciones creadas
    int ComponentesActualizados       // Relaciones modificadas
);

/// <summary>
/// DTO para solicitud de cambio de estado de perfil
/// </summary>
public record CambiarEstadoPerfilSolicitud(
    bool Activo
);

/// <summary>
/// DTO para respuesta de cambio de estado de perfil
/// </summary>
public record PerfilEstadoCambiadoDto(
    Guid IdPerfil,
    string CodigoPerfil,
    string NombrePerfil,
    Guid IdCompania, // NOTA: Este campo contiene IdTenant de CompaniaNegocio, no IdCompania directo de la tabla Companias
    bool Activo
);

