using System.Text.Json.Serialization;

namespace SaludSa.Requerimientos.Core.Aplicacion.Contratos;

/// <summary>
/// DTO para teléfono de contacto en la solicitud
/// </summary>
public record TelefonoContactoDto(
    string IdCatTipoContacto,
    string IdCatCodigoPais,
    string NumeroTelefono,
    bool EsPrincipal
);

/// <summary>
/// DTO para solicitud de creación de solicitud
/// </summary>
public record CrearSolicitudSolicitud(
    Guid IdClientes,
    int IdCatTipoSolicitud,
    int IdCatTipoSolicitante,
    string? NombreSolicitante,
    string? RelacionConTitular,
    string? Observacion,
    string? IdCatEstadoSolicitud,
    Guid? IdUsuarioAsignado,
    Guid? IdVenta,
    Guid? IdEjecutivoCallCenter,
    string? IdEjecutivoCallCenterAffinity,
    int? IdAffinity,
    List<TelefonoContactoDto> TelefonosContacto,
    string? Identificacion,
    [property: JsonPropertyName("idCliente")]
    int? ClientId,
    int? ContractId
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
    public string? IdCatEstadoSolicitud { get; init; }
    public required string UsuarioAuditoria { get; init; }
    public string? NombreSolicitante { get; init; }
    public string? RelacionConTitular { get; init; }
    public string? Observacion { get; init; }
    public Guid? IdUsuarioAsignado { get; init; }
    public Guid? IdVenta { get; init; }
    public Guid? IdEjecutivoCallCenter { get; init; }
    public string? IdEjecutivoCallCenterAffinity { get; init; }
    public int? IdAffinity { get; init; }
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

/// <summary>
/// DTO para respuesta completa de solicitud con todos sus datos
/// </summary>
public record SolicitudDetalleDto(
    Guid IdSolicitudes,
    Guid IdClientes,
    string IdCatTipoSolicitud,
    string IdCatTipoSolicitante,
    string? NombreSolicitante,
    string? RelacionConTitular,
    string? Observacion,
    string IdCatEstadoSolicitud,
    Guid? IdUsuarioAsignado,
    Guid? IdVenta,
    Guid? IdEjecutivoCallCenter,
    string? IdEjecutivoCallCenterAffinity,
    int? IdAffinity,
    DateTime? FechaResolucion,
    string? ObservacionResolucion,
    DateTime FechaCreacion,
    DateTime? FechaModificacion,
    string? UsuarioCreacion,
    string? UsuarioModificacion,
    List<TelefonoContactoDetalleDto> TelefonosContacto
);

/// <summary>
/// DTO para teléfono de contacto con todos sus datos
/// </summary>
public record TelefonoContactoDetalleDto(
    Guid IdTelefonosContacto,
    Guid IdSolicitudes,
    string IdCatTipoContacto,
    string IdCatCodigoPais,
    string NumeroTelefono,
    bool EsPrincipal,
    DateTime FechaCreacion,
    DateTime? FechaModificacion,
    string? UsuarioCreacion,
    string? UsuarioModificacion
);

#region DTOs para Reporte de Requerimientos

/// <summary>
/// Request para consultar requerimientos con filtros (solo filtros, sin paginación)
/// La paginación se maneja mediante query parameters en la URL (?pagina=1&tamanoPagina=25)
/// </summary>
public record ConsultarRequerimientosRequest(
    Guid? IdSolicitudes = null,                // Filtro opcional: ID de la solicitud
    string? IdCatEstadoSolicitud = null,      // Filtro opcional: estado de la solicitud
    string? FechaDesde = null,                 // Filtro opcional: fecha desde (formato: dd/MM/yyyy)
    string? FechaHasta = null,                // Filtro opcional: fecha hasta (formato: dd/MM/yyyy)
    Guid? IdClientes = null,                   // Filtro opcional: ID del cliente
    string? IdCatTipoSolicitud = null,         // Filtro opcional: tipo de solicitud
    Guid? IdUsuarioAsignado = null             // Filtro opcional: usuario asignado
);

/// <summary>
/// Item individual de resultado de Reporte de Requerimientos
/// Contiene los campos necesarios para el reporte
/// </summary>
public record RequerimientoReporteItemDto(
    Guid IdSolicitudes,
    Guid IdClientes,
    string IdCatTipoSolicitud,
    string IdCatTipoSolicitante,
    string? NombreSolicitante,
    string? RelacionConTitular,
    string? Observacion,
    string IdCatEstadoSolicitud,
    Guid? IdUsuarioAsignado,
    Guid? IdVenta,
    Guid? IdEjecutivoCallCenter,
    string? IdEjecutivoCallCenterAffinity,
    int? IdAffinity,
    DateTime? FechaResolucion,
    string? ObservacionResolucion,
    DateTime FechaCreacion,
    DateTime? FechaModificacion,
    string? UsuarioCreacion,
    string? UsuarioModificacion,
    List<TelefonoContactoDto> TelefonosContacto
);

#endregion

#region DTOs para Obtener Productos Requerimiento

/// <summary>
/// Solicitud para obtener productos de requerimiento
/// </summary>
public record ObtenerProductosRequerimientoSolicitud(
    string Identificacion,
    Guid IdTenant
);

/// <summary>
/// DTO que representa un producto de requerimiento (todos los campos de Affinity)
/// </summary>
public record ProductoRequerimientoItemDto(
    string Plan,
    int ClientId,
    string StartDate,
    string EndDate,
    int ContractId,
    string CertificateNumber,
    int ProductId,
    string ProductName,
    int ProductGroupId,
    string ProductGroupName,
    int PlanId,
    string PlanName,
    string StateContractName
);

#endregion

#region DTOs para Generar Requerimiento

/// <summary>
/// DTO para respuesta de requerimiento generado en Affinity API
/// </summary>
public record RequerimientoGeneradoDto(
    int RequirementFlowEventId
);

#endregion
