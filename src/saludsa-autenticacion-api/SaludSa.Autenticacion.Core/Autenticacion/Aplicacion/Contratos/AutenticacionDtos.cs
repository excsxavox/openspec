namespace SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Contratos;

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
    Guid? IdCompania, // NOTA: Este campo contiene IdTenant de CompaniaNegocio, no IdCompania directo de la tabla Companias
    int? IdAffinity, // IdAffinity de la compañía negocio (opcional)
    Guid? IdCodigoRol, // IdCodigoRol de CompaniaNegocio (opcional)
    string? CodigoRol, // CodigoRol de CompaniaNegocio (opcional)
    string? NombreCompania // Nombre de la compañía (RazonSocial) (opcional)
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

