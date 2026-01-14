namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para crear una nueva venta
/// </summary>
public record CrearVentaRequest(
    Guid? IdVentasPadre,
    Guid IdClienteTipoContratante,
    Guid IdClienteTipoTitular,
    Guid IdIntervinienteTipoFacturacion,
    int IdGrupoProducto,
    int IdProducto,
    int IdPlan,
    string IdCatPeriodicidadPago,
    decimal Monto,
    string IdCatFormaPago,
    string IdCatEtapa,
    string IdCatEstado,
    string IdCatTipoVenta,
    Guid IdVendedor,
    Guid IdJerarquiaZona,
    Guid IdLugar);
