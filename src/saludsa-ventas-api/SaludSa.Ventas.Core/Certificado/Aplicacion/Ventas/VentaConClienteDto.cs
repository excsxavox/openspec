namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// DTO simple para cliente en ventas pendientes
/// </summary>
public record ClienteVentaDto(
    Guid IdCliente,
    string? NombreCliente,
    string? RazonSocial,
    string? NumeroIdentificacion);

/// <summary>
/// DTO simple para vendedor en ventas pendientes.
/// Incluye Usuario (correo electrónico) resuelto vía gRPC de Usuarios para detalle en reportes.
/// </summary>
public record VendedorVentaDto(
    Guid IdVendedor,
    string? NombreVendedor,
    string? NumeroIdentificacion,
    string? Usuario = null);

/// <summary>
/// DTO con datos de zonificación por jerarquía (zona y ruta completa)
/// </summary>
public record ZonificacionVentaDto(
    Guid IdJerarquiaZona,
    string? NombreJerarquiaZona,
    string? JerarquiaZonificacion);

/// <summary>
/// DTO simple para lugar en ventas pendientes
/// Incluye jerarquía de zonificación (ruta completa, ej. "Región > Zona > Agencia")
/// </summary>
public record LugarVentaDto(
    Guid IdLugar,
    string? NombreLugar,
    Guid IdJerarquiaZona,
    string? NombreJerarquiaZona,
    string? JerarquiaZonificacion);

/// <summary>
/// Métricas de puntos/incentivos por ítem de venta (vista Ventas realizadas).
/// Flujo 1 (sin agencia en el filtro de consulta): ámbito sin restricción por <c>IdLugar</c> en el request;
/// los valores se calcularán con la misma línea de negocio que incentivos (planes, primera cuota, digitalización).
/// Flujo 2 (con agencia): pendiente; incluirá desglose por agencia/asignación.
/// </summary>
public record VentaRealizadaPuntosDto(
    decimal PuntosVendidos,
    decimal PuntosNoCobrados,
    decimal PuntosCobrados,
    decimal PuntosCobradosMesesAnteriores,
    decimal PuntosNoDigitalizados);

/// <summary>
/// DTO de venta con información de cliente para listados
/// Solo incluye los campos necesarios para la tabla de ventas
/// Ahora incluye objetos completos para cliente, vendedor y lugar
/// </summary>
public record VentaConClienteDto(
    Guid IdVentas,
    int? IdProducto,              // ID del catálogo Producto
    string? NombreProducto,        // Nombre del producto (obtenido del catálogo)
    DateTime? FechaVenta,          // Fecha de la venta
    DateTime? FechaCreacion,        // Fecha de creación (requerida por el frontend)
    int? IdGrupoProducto,          // ID del catálogo GrupoPlan
    string? NombreGrupoProducto,   // Nombre del grupo de producto (obtenido del catálogo)
    int? IdPlan,                   // ID del catálogo Plan
    string? NombrePlan,            // Nombre del plan (obtenido del catálogo)
    Guid IdVendedor,              // ID del vendedor (mantenido para compatibilidad)
    string? NombreVendedor,        // Nombre del vendedor (mantenido para compatibilidad)
    VendedorVentaDto? Vendedor,    // Objeto completo del vendedor
    Guid IdCliente,                // ID del cliente (mantenido para compatibilidad)
    string? NombreCliente,         // Nombre del cliente (mantenido para compatibilidad)
    ClienteVentaDto? Cliente,      // Objeto completo del cliente
    string IdCatEstado,           // Código o ID del catálogo estado de la venta
    string? Estado,                // Descripción del estado (merge desde catálogo)
    string? IdCatTipoMetodoPago,  // Código del catálogo tipo de método de pago (desde MetodosPago por IdMetodosPago)
    string? TipoDeCuenta,         // Descripción del tipo de cuenta (merge desde catálogo)
    string? IdCatTipoVenta,       // ID del detalle del catálogo tipo de venta (GUID)
    string? TipoDeVenta,          // Descripción del tipo de venta (merge desde catálogo)
    decimal? MontoPago,           // Monto de la venta (desde Monto)
    Guid IdJerarquiaZona,         // ID de jerarquía de zona (mantenido para compatibilidad)
    string? NombreJerarquiaZona,  // Nombre de jerarquía de zona (mantenido para compatibilidad)
    string? JerarquiaZonificacion, // Ruta completa de jerarquía (ej. "Región > Zona > Agencia")
    ZonificacionVentaDto? Zonificacion, // Objeto con datos de zonificación por jerarquía (parámetro específico para el front)
    Guid IdLugar,                 // ID de lugar (mantenido para compatibilidad)
    string? NombreLugar,          // Nombre del lugar (mantenido para compatibilidad)
    LugarVentaDto? Lugar,         // Objeto completo del lugar
    string? Sucursal,              // Nombre de la sucursal (alias de NombreLugar para compatibilidad con frontend)
    string? NumeroCertificado = null,   // Número de certificado del documento relacionado (para digitalización)
    int CantidadDocumentos = 0,         // Cantidad de documentos asociados a la venta (para digitalización)
    string Escaneado = "",              // Códigos CodigoDigitalizacion de la tabla Documentos de la venta, separados por coma (vacío si no hay)
    string? RazonSocialEmpresaContratante = null,  // Razón social de la empresa cuando el contratante es empresa (IdIntervinienteEmpresa)
    string? NumeroPoliza = null,
    DateTime? FechaCancelacion = null,
    VentaRealizadaPuntosDto? DetallePuntos = null);
