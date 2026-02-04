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
    Guid IdIntervinienteTipoFacturacion,
    Guid? IdIntervinienteEmpresa,
    int IdGrupoProducto,
    int IdProducto,
    int IdPlan,
    string IdCatPeriodicidadPago,
    decimal Monto,
    List<Guid>? IdMetodosPago,  // Lista de IDs de métodos de pago (parseada desde GUID string o JSON array para compatibilidad)
    string IdCatEtapa,
    string IdCatEstado,
    string IdCatTipoVenta,
    Guid IdVendedor,
    Guid IdJerarquiaZona,
    Guid IdLugar,
    DateTime? FechaVenta,
    bool Activo,
    DateTime? FechaCreacion,
    DateTime? FechaModificacion,
    DateTime? FechaEliminacion,
    string? UsuarioCreacion,
    string? UsuarioModificacion,
    string? UsuarioEliminacion);
