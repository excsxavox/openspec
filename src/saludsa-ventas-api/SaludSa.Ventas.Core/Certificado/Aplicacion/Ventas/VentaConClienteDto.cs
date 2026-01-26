namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// DTO de venta con información de cliente para listados
/// Solo incluye los campos necesarios para la tabla de ventas
/// </summary>
public record VentaConClienteDto(
    Guid IdVentas,
    int? IdProducto,              // ID del catálogo Producto
    string? NombreProducto,        // Nombre del producto (obtenido del catálogo)
    DateTime? FechaVenta,          // Fecha de la venta
    DateTime FechaCreacion,        // Fecha de creación (requerida por el frontend)
    int? IdGrupoProducto,          // ID del catálogo GrupoPlan
    string? NombreGrupoProducto,   // Nombre del grupo de producto (obtenido del catálogo)
    int? IdPlan,                   // ID del catálogo Plan
    string? NombrePlan,            // Nombre del plan (obtenido del catálogo)
    Guid IdVendedor,              // ID del vendedor
    string? NombreVendedor,        // Nombre del vendedor (si existe relación)
    Guid IdCliente,                // ID del cliente
    string? NombreCliente,         // Nombre del cliente (si existe relación)
    string IdCatEstado,           // Estado de la venta
    Guid IdJerarquiaZona,         // ID de jerarquía de zona
    string? NombreJerarquiaZona,  // Nombre de jerarquía de zona (obtenido del servicio de usuarios)
    Guid IdLugar,                 // ID de lugar
    string? NombreLugar,          // Nombre del lugar (obtenido del servicio de usuarios)
    string? Sucursal);             // Nombre de la sucursal (alias de NombreLugar para compatibilidad con frontend)
