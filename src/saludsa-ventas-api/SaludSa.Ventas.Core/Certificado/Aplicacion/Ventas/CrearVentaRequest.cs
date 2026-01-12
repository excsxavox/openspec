namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para crear una nueva venta
/// </summary>
public record CrearVentaRequest(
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
