namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// DTO de venta con información de cliente para listados
/// Solo incluye los campos necesarios para la tabla de ventas
/// </summary>
public record VentaConClienteDto(
    Guid IdVentas,
    int? IdProducto,              // ID del catálogo Producto
    DateTime? FechaVenta,          // Fecha de la venta
    int? IdGrupoProducto,          // ID del catálogo GrupoPlan
    int? IdPlan,                   // ID del catálogo Plan
    Guid IdVendedor,              // ID del vendedor
    string? NombreVendedor,        // Nombre del vendedor (si existe relación)
    Guid IdCliente,                // ID del cliente
    string? NombreCliente,         // Nombre del cliente (si existe relación)
    string IdCatEstado);           // Estado de la venta
