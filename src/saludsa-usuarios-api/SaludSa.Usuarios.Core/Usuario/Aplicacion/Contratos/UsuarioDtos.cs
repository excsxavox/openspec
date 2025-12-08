using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

/// <summary>
/// DTO para crear un nuevo usuario
/// </summary>
public record CrearUsuarioSolicitud(
    string Correo,
    string Nombre,
    string Apellido,
    TipoUsuario Tipo,
    Guid IdEmpresa
);

/// <summary>
/// DTO para actualizar un usuario existente
/// </summary>
public record ActualizarUsuarioSolicitud(
    Guid IdUsuario,
    string Nombre,
    string Apellido,
    Guid IdEmpresa
);

/// <summary>
/// DTO de respuesta de usuario
/// </summary>
public record UsuarioRespuesta(
    Guid IdUsuario,
    string Correo,
    string HashCorreo,
    string Nombre,
    string Apellido,
    string NombreCompleto,
    TipoUsuario Tipo,
    string TipoDescripcion,
    Guid IdEmpresa,
    bool EsActivo,
    DateTime FechaCreacion,
    DateTime FechaModificacion
);

/// <summary>
/// DTO para consultar usuario por hash de correo (usado por autenticación)
/// </summary>
public record ObtenerPorHashCorreoSolicitud(
    string HashCorreo
);

/// <summary>
/// DTO para listar usuarios con paginación
/// </summary>
public record ListarUsuariosSolicitud(
    int NumeroPagina = 1,
    int TamanoPagina = 10,
    string? TerminoBusqueda = null,
    TipoUsuario? Tipo = null,
    bool? SoloActivos = true
);

/// <summary>
/// DTO de respuesta paginada de usuarios
/// </summary>
public record UsuariosPaginadosRespuesta(
    List<UsuarioRespuesta> Usuarios,
    int TotalRegistros,
    int NumeroPagina,
    int TamanoPagina,
    int TotalPaginas
);
