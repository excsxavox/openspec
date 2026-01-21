namespace SaludSa.Requerimientos.Core.Aplicacion.Contratos;

/// <summary>
/// DTO para teléfono de contacto en la solicitud
/// </summary>
public record TelefonoContactoDto(
    string IdCatTipoContacto,
    string CodigoPais,
    string NumeroTelefono,
    bool EsPrincipal
);

/// <summary>
/// DTO para solicitud de creación de solicitud
/// </summary>
public record CrearSolicitudSolicitud(
    Guid IdClientes,
    string IdCatTipoSolicitud,
    string IdCatTipoSolicitante,
    string? NombreSolicitante,
    string? RelacionConTitular,
    string? Observacion,
    string IdCatEstadoSolicitud,
    Guid? IdUsuarioAsignado,
    List<TelefonoContactoDto> TelefonosContacto
);

/// <summary>
/// DTO para respuesta de creación de solicitud
/// </summary>
public record SolicitudCreadaDto(
    Guid IdSolicitud,
    Guid IdClientes,
    string IdCatTipoSolicitud,
    DateTime FechaCreacion,
    int TotalTelefonosContacto
);
