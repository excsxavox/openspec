namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para consultar ventas con filtros y paginación opcional
/// </summary>
public record ConsultarVentasRequest(
    Guid? IdCompania = null,
    Guid? IdVentas = null,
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
