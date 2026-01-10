namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;

/// <summary>
/// Request para consultar documentos con filtros y paginación opcional
/// </summary>
public record ConsultarDocumentosRequest(
    int? IdVentas = null,
    Guid? IdCatTipoDocumento = null,
    Guid? IdCatEstadoDocumento = null,
    string? NumeroCertificado = null,
    Guid? IdGeneradoPorUsuario = null,
    DateTime? FechaGeneracionDesde = null,
    DateTime? FechaGeneracionHasta = null);
