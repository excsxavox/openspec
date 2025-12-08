namespace SaludSa.Autenticacion.Nucleo.Autenticacion.Aplicacion.Contratos;

/// <summary>
/// Solicitud para validar un correo electrónico
/// </summary>
public record ValidarCorreoSolicitud(
    string Correo
);

/// <summary>
/// Respuesta de validación de correo con URL de OAuth
/// </summary>
public record ValidarCorreoRespuesta(
    string UrlAutenticacion,
    string Tipo,
    string Correo,
    int ExpiraEn
);

/// <summary>
/// Solicitud de devolución de llamada OAuth
/// </summary>
public record DevolucionLlamadaSolicitud(
    string Code,
    string State
);

/// <summary>
/// Respuesta con tokens de autenticación
/// </summary>
public record TokenRespuesta(
    string AccessToken,
    string RefreshToken,
    string TokenType,
    int ExpiresIn,
    UsuarioInfoRespuesta Usuario
);

/// <summary>
/// Información del usuario autenticado
/// </summary>
public record UsuarioInfoRespuesta(
    Guid IdUsuario,
    string Correo,
    string? Nombre,
    string? Apellido,
    string? NombreCompleto,
    string TipoUsuario,
    Guid? IdEmpresa
);

/// <summary>
/// Solicitud para refrescar token
/// </summary>
public record RefrescarTokenSolicitud(
    string RefreshToken
);

/// <summary>
/// Solicitud para autenticación por trama (SHA-512)
/// </summary>
public record TramaAutenticacionSolicitud(
    string Trama,
    long Timestamp
);

/// <summary>
/// Solicitud para cerrar sesión
/// </summary>
public record CerrarSesionSolicitud(
    string AccessToken
);
