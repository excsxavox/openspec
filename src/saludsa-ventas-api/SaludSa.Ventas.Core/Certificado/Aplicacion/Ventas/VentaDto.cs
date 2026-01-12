namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// DTO de venta para respuestas
/// </summary>
public record VentaDto(
    Guid IdVentas,
    Guid? IdVentasPadre,
    Guid IdCompania,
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
    Guid IdLugar,
    bool Activo,
    DateTime FechaCreacion,
    DateTime? FechaModificacion,
    DateTime? FechaEliminacion,
    string UsuarioCreacion,
    string? UsuarioModificacion,
    string? UsuarioEliminacion);
