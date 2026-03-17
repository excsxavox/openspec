using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

/// <summary>
/// DTO para crear un nuevo usuario
/// </summary>
public record CrearUsuarioSolicitud(
    string Nombres,
    string Apellidos,
    string Identificacion,
    string Correo,
    bool? Estado, // Opcional, por defecto ACTIVO
    Guid IdPerfil,
    Guid? IdCompania, // Opcional, si no viene se toma del token del usuario autenticado. NOTA: Debe ser IdTenant de CompaniaNegocio
    Guid? IdZonaJerarquia, // Opcional, zona jerárquica a asignar al usuario
    List<LugarSolicitud>? Lugares, // Opcional, lista de lugares a asignar al usuario
    Guid TipoIdentificacion, // Requerido, tipo de identificación
    string CodigoIdentificacion, // Requerido, código de identificación (CED, PAS, RUC)
    string? CodigoUsuario = null // Opcional, código de usuario. Si no se proporciona, se usa el correo como fallback
);

/// <summary>
/// DTO para solicitud de lugar
/// </summary>
public record LugarSolicitud(
    Guid IdLugar
);

/// <summary>
/// DTO para actualizar un usuario existente
/// </summary>
public record ActualizarUsuarioSolicitud(
    Guid IdUsuario,
    string Nombres,
    string Apellidos,
    string Identificacion,
    bool Estado,
    Guid IdPerfil,
    Guid? IdZonaJerarquia, // Opcional, zona jerárquica a asignar al usuario
    List<LugarActualizacionSolicitud>? Lugares, // Opcional, lista de lugares con su estado de operación
    Guid TipoIdentificacion, // Requerido, tipo de identificación
    string CodigoIdentificacion, // Requerido, código de identificación (CED, PAS, RUC)
    string? CodigoUsuario = null // Opcional, código de usuario. Si no se proporciona, se usa el correo como fallback
);

/// <summary>
/// DTO para solicitud de actualización de lugar
/// </summary>
public record LugarActualizacionSolicitud(
    Guid IdLugar,
    string Estado // "CREAR" | "ELIMINAR"
);

/// <summary>
/// DTO de respuesta de usuario para listado
/// </summary>
public record UsuarioListadoRespuesta(
    Guid IdUsuario,
    int SecuencialUsuario,
    string Nombres,
    string Apellidos,
    string Identificacion,
    string Correo,
    string Estado,
    string? Perfil // Null si el usuario no tiene perfil asignado
);

/// <summary>
/// DTO de respuesta completa de usuario
/// </summary>
public record UsuarioRespuesta(
    Guid IdUsuario,
    string Correo,
    string Nombre,
    string Apellido,
    string NombreCompleto,
    string NombreUsuario, // Nombre de usuario (login)
    string Identificacion, // Documento de identificación
    TipoUsuario Tipo,
    string TipoDescripcion,
    Guid IdCompania, // NOTA: Este campo contiene IdTenant de CompaniaNegocio, no IdCompania directo de la tabla Companias
    Guid? IdPerfil, // ID del perfil activo del usuario (null si no tiene perfil)
    bool Activo,
    DateTime FechaCreacion,
    DateTime? FechaModificacion,
    ZonaJerarquiaDto? ZonaJerarquia, // Jerarquía de zona desde la hoja hacia arriba
    List<LugarJerarquiaDto> Lugares, // Lista de lugares con sus jerarquías hacia arriba
    Guid? TipoIdentificacion, // Tipo de identificación del usuario
    string? CodigoIdentificacion, // Código de identificación (CED, PAS, RUC, etc.)
    int? IdAffinity // IdAffinity del usuario (opcional)
);

/// <summary>
/// DTO de jerarquía de zona construida hacia arriba desde la hoja
/// </summary>
public record ZonaJerarquiaDto(
    Guid IdZona,
    string TipoZona,
    string NombreZona,
    string RutaZona,
    int Nivel,
    ZonaJerarquiaDto? ZonaPadre // null si es raíz
);

/// <summary>
/// DTO de jerarquía de lugar construida hacia arriba desde la hoja
/// </summary>
public record LugarJerarquiaDto(
    Guid IdLugar,
    Guid IdZona,
    string CodigoLugar,
    string NombreLugar,
    LugarJerarquiaDto? LugarPadre, // null si es raíz
    DateTime? FechaCreacion // Fecha de creación desde UsuarioLugares (solo en el nivel raíz, null en niveles anidados)
);

/// <summary>
/// DTO para consultar usuario por correo electrónico (usado por autenticación)
/// </summary>
public record ObtenerPorCorreoSolicitud(
    string Correo
);

/// <summary>
/// DTO base para solicitudes de usuarios con filtros comunes
/// </summary>
/// <param name="IdCompania">ID de compañía (obligatorio) - filtra usuarios y sus relaciones con perfiles</param>
/// <param name="IdPerfiles">Lista de IDs de perfiles para filtrar (opcional)</param>
/// <param name="Estado">Filtro por estado: ACTIVO o INACTIVO (opcional)</param>
/// <param name="Identificacion">Filtro por identificación - búsqueda parcial (opcional)</param>
/// <param name="Correo">Filtro por correo - búsqueda parcial (opcional)</param>
/// <param name="Busqueda">Búsqueda general que filtra por nombres, apellidos, identificación y correo (opcional)</param>
public record BaseUsuariosSolicitud(
    Guid IdCompania,  // MANDATORY - Required for Perfil table and PerfilUsuario table filtering (must be first)
    List<Guid>? IdPerfiles = null,  // Lista de IDs de perfiles para filtrar (opcional)
    string? Estado = null,
    string? Identificacion = null,
    string? Correo = null,
    string? Busqueda = null  // Búsqueda general que filtra por nombres, apellidos, identificación y correo (opcional)
);

/// <summary>
/// DTO para solicitud de listado de usuarios con paginación
/// </summary>
/// <param name="IdCompania">ID de compañía (obligatorio) - filtra usuarios y sus relaciones con perfiles</param>
/// <param name="Page">Número de página (mínimo 1)</param>
/// <param name="PageSize">Tamaño de página (entre 1 y 100)</param>
/// <param name="IdPerfiles">Lista de IDs de perfiles para filtrar (opcional)</param>
/// <param name="Estado">Filtro por estado: ACTIVO o INACTIVO (opcional)</param>
/// <param name="Identificacion">Filtro por identificación - búsqueda parcial (opcional)</param>
/// <param name="Correo">Filtro por correo - búsqueda parcial (opcional)</param>
/// <param name="Busqueda">Búsqueda general que filtra por nombres, apellidos, identificación y correo (opcional)</param>
public record ListarUsuariosSolicitud(
    Guid IdCompania,
    int Page = 1,
    int PageSize = 10,
    List<Guid>? IdPerfiles = null,
    string? Estado = null,
    string? Identificacion = null,
    string? Correo = null,
    string? Busqueda = null
) : BaseUsuariosSolicitud(IdCompania, IdPerfiles, Estado, Identificacion, Correo, Busqueda);

/// <summary>
/// DTO para solicitud de exportación de usuarios (mismos filtros que ListarUsuariosSolicitud pero sin paginación)
/// </summary>
/// <param name="IdCompania">ID de compañía (obligatorio) - filtra usuarios y sus relaciones con perfiles</param>
/// <param name="IdPerfiles">Lista de IDs de perfiles para filtrar (opcional)</param>
/// <param name="Estado">Filtro por estado: ACTIVO o INACTIVO (opcional)</param>
/// <param name="Identificacion">Filtro por identificación - búsqueda parcial (opcional)</param>
/// <param name="Correo">Filtro por correo - búsqueda parcial (opcional)</param>
/// <param name="Busqueda">Búsqueda general que filtra por nombres, apellidos, identificación y correo (opcional)</param>
public record ExportarUsuariosSolicitud(
    Guid IdCompania,
    List<Guid>? IdPerfiles = null,
    string? Estado = null,
    string? Identificacion = null,
    string? Correo = null,
    string? Busqueda = null
) : BaseUsuariosSolicitud(IdCompania, IdPerfiles, Estado, Identificacion, Correo, Busqueda);

/// <summary>
/// DTO de respuesta paginada de usuarios
/// </summary>
public record UsuariosPaginadosRespuesta(
    List<UsuarioListadoRespuesta> Usuarios,
    int TotalRegistros,
    int NumeroPagina,
    int TamanoPagina,
    int TotalPaginas
);

/// <summary>
/// DTO para cambiar el estado de un usuario
/// </summary>
public record CambiarEstadoUsuarioSolicitud(
    Guid IdUsuario,
    bool Activo // true para activar, false para inactivar
);

/// <summary>
/// DTO para obtener usuarios por jerarquía
/// </summary>
public record ObtenerUsuariosPorJerarquiaSolicitud(
    Guid? IdCompania, // Opcional, si no viene se toma del token
    int? IdAffinity // IdAffinity del lugar para obtener su jerarquía
);

/// <summary>
/// DTO de respuesta de usuario por jerarquía (solo campos básicos)
/// </summary>
public record UsuarioJerarquiaRespuesta(
    Guid IdUsuario,
    int? IdAffinity,
    string Nombres,
    string Apellidos
);

/// <summary>
/// Item de usuario para respuesta de filtro por compañía y zonificación (formato de salida del caso de uso).
/// </summary>
public record UsuarioJerarquiaItemResponse(
    string IdUsuario,
    int IdAffinity,
    string Nombres,
    string Apellidos
);

/// <summary>
/// Respuesta del caso de uso FiltrarUsuariosPorCompaniaYZonificacion: lugares enviados más sus hijos en la jerarquía (hexagonal: el adaptador gRPC solo copia estos datos).
/// </summary>
public record FiltrarUsuariosPorCompaniaYZonificacionResponse(
    IReadOnlyList<Guid> IdsLugares
);

/// <summary>
/// DTO para obtener usuarios por lugares
/// </summary>
public record ObtenerUsuariosPorLugaresSolicitud(
    Guid? IdCompania, // Opcional, si no viene se toma del token
    List<Guid> IdLugares, // Lista de IDs de lugares para filtrar usuarios
    string? CodigoComponenteUI = null // Si no es null ni vacío, filtra usuarios con perfil que tenga este ComponenteUI (CodigoComponente)
);

/// <summary>
/// DTO para obtener usuarios por perfil y lugares.
/// IdPerfiles: uno o varios IDs de perfil (cuando el front envía "Todos", envía la lista de todos los IDs).
/// </summary>
public record ObtenerUsuariosPorPerfilYLugaresSolicitud(
    List<Guid> IdPerfiles, // Uno o varios IDs de perfil para filtrar usuarios
    Guid? IdCompania, // Opcional, si no viene se toma del token
    List<Guid> IdLugares // Lista de IDs de lugares para filtrar usuarios
) : ObtenerUsuariosPorLugaresSolicitud(IdCompania, IdLugares);