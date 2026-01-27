namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para actualizar una venta existente
/// </summary>
public record ActualizarVentaRequest(
    Guid IdVentas,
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
    string IdCatEstado,
    string IdCatTipoVenta,
    Guid IdVendedor,
    Guid IdJerarquiaZona,
    Guid IdLugar,
    Guid? IdIntervinienteEmpresa = null);
