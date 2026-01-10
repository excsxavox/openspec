namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para actualizar una venta existente
/// </summary>
public record ActualizarVentaRequest(
    Guid IdVentas,
    Guid? IdVentasPadre,
    Guid IdClienteTipoContratante,
    Guid IdClienteTipoTitular,
    Guid IdPersonaTipoFacturacion,
    int IdGrupoProducto,
    int IdProducto,
    int IdPlan,
    Guid IdCatPeriodicidadPago,
    decimal Monto,
    Guid IdCatFormaPago,
    Guid IdCatEtapa,
    Guid IdCatEstado,
    Guid IdCatTipoVenta,
    Guid IdVendedor,
    Guid IdJerarquiaZona,
    Guid IdLugar);
