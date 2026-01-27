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
    string? IdMetodosPago,  // JSON array de IDs de métodos de pago
    string IdCatEtapa,
    string IdCatTipoVenta,
    Guid IdVendedor,
    Guid IdJerarquiaZona,
    Guid IdLugar,
    Guid? IdIntervinienteEmpresa = null,
    string? IdCatEstado = null);  // Opcional: si no se envía, se establece "PENDIENTE" por defecto
