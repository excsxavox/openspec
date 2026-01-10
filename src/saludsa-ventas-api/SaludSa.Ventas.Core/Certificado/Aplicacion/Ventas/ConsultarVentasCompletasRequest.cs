namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para consultar ventas completas con filtros y paginación opcional
/// </summary>
public record ConsultarVentasCompletasRequest(
    Guid IdCompania,  // Requerido
    Guid? IdVentas = null,
    Guid? IdPersona = null,  // Si se envía, busca en Clientes para obtener IdClienteTipoContratante e IdClienteTipoTitular, y también busca por IdPersonaTipoFacturacion
    Guid? IdClienteTipoContratante = null,
    Guid? IdClienteTipoTitular = null,
    Guid? IdCatEtapa = null,
    Guid? IdCatEstado = null,
    Guid? IdCatTipoVenta = null,
    Guid? IdVendedor = null,
    int? IdGrupoProducto = null,
    int? IdProducto = null,
    int? IdPlan = null,
    decimal? MontoMinimo = null,
    decimal? MontoMaximo = null,
    DateTime? FechaCreacionDesde = null,
    DateTime? FechaCreacionHasta = null);
