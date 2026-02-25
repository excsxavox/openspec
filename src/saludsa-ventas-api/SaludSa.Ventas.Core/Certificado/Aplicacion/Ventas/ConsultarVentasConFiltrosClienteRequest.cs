namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para consultar ventas con filtros incluyendo búsqueda por cliente
/// </summary>
public record ConsultarVentasConFiltrosClienteRequest(
    Guid IdCompania,
    string? IdCatEstado = null,
    DateTime? FechaVentaDesde = null,
    DateTime? FechaVentaHasta = null,
    string? NumeroIdentificacion = null,
    string? NombreCliente = null,
    Guid? IdVendedor = null,
    Guid? IdCliente = null,
    int? IdPlan = null,
    IEnumerable<Guid>? IdsJerarquiaZona = null,
    Guid? IdLugar = null,
    IEnumerable<Guid>? IdsLugares = null,
    int? Pagina = null,
    int? TamanoPagina = null);
