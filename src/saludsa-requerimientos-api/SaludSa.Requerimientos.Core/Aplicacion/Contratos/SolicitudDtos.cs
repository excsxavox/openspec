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
/// DTO para construcción de la entidad Solicitud
/// Utilizado internamente para reducir el número de parámetros del constructor
/// </summary>
public record SolicitudDatosCreacion
{
    public required Guid IdClientes { get; init; }
    public required string IdCatTipoSolicitud { get; init; }
    public required string IdCatTipoSolicitante { get; init; }
    public required string IdCatEstadoSolicitud { get; init; }
    public required string UsuarioAuditoria { get; init; }
    public string? NombreSolicitante { get; init; }
    public string? RelacionConTitular { get; init; }
    public string? Observacion { get; init; }
    public Guid? IdUsuarioAsignado { get; init; }
}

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
