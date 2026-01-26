namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para orquestar la consulta de ventas completas con validaciones y paginación
/// </summary>
public record ConsultarVentasCompletasOrquestadoRequest(
    ConsultarVentasCompletasRequest? Filtros,
    Guid IdCompaniaUsuario,  // IdCompania del usuario autenticado
    int? Pagina = null,
    int? TamanoPagina = null);
