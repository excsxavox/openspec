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
/// DTO que representa un producto de requerimiento (alineado con plan_name de la API).
/// </summary>
public record ProductoRequerimientoItemDto(
    int ProductId,
    string ProductName,
    int ProductGroupId,
    string ProductGroupName,
    int PlanId,
    string PlanName,
    int ClientId,
    string StartDate,
    string EndDate,
    int ContractId,
    string CertificateNumber,
    string StateContractName
);

#endregion

#region DTOs para Generar Requerimiento

/// <summary>
/// Solicitud para crear un requerimiento en Affinity API (cuerpo del endpoint POST requerimientos).
/// </summary>
/// <param name="IdCliente">ID del cliente en Affinity (obtenido del endpoint GET productos).</param>
/// <param name="Identificacion">Número de identificación del cliente.</param>
/// <param name="IdCatTipoSolicitud">ID del tipo de requerimiento (catálogo).</param>
/// <param name="IdCatTipoSolicitante">ID del tipo de solicitante (catálogo).</param>
/// <param name="ContractId">ID del contrato en Affinity (obtenido del endpoint GET productos).</param>
/// <param name="NombreSolicitante">Nombre del solicitante.</param>
/// <param name="RelacionConTitular">Relación del solicitante con el titular.</param>
/// <param name="Observacion">Observaciones opcionales.</param>
/// <param name="TelefonosContacto">Lista de teléfonos de contacto (mínimo uno; se usa el principal).</param>
public record CrearRequerimientoSolicitud(
    int IdCliente,
    string Identificacion,
    int IdCatTipoSolicitud,
    int IdCatTipoSolicitante,
    int ContractId,
    string NombreSolicitante,
    string RelacionConTitular,
    string? Observacion,
    List<TelefonoContactoDto> TelefonosContacto
);

/// <summary>
/// DTO para respuesta de requerimiento generado en Affinity API
/// </summary>
public record RequerimientoGeneradoDto(
    int RequirementFlowEventId
);

#endregion
