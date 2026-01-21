using System.Collections.Generic;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Response con productos del cliente
/// </summary>
public record ConsultarProductosClienteResponse
{
    public List<ProductoClienteDto> Productos { get; init; } = new();
    public int TotalRegistros { get; init; }
}

/// <summary>
/// DTO que representa un producto (plan/póliza) del cliente
/// </summary>
public record ProductoClienteDto
{
    /// <summary>
    /// ID del producto (ID de la venta)
    /// </summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>
    /// Nombre del plan/producto
    /// </summary>
    public string Nombre { get; init; } = string.Empty;

    /// <summary>
    /// ID de la póliza (ID de la venta formateado o número de póliza si existe)
    /// </summary>
    public string IdPoliza { get; init; } = string.Empty;

    /// <summary>
    /// Número de certificado
    /// </summary>
    public string Certificado { get; init; } = string.Empty;

    /// <summary>
    /// Tarifa formateada (ej: "$20.00")
    /// </summary>
    public string Tarifa { get; init; } = string.Empty;

    /// <summary>
    /// Fecha de cobertura hasta (formateada como "dd-MM-yyyy")
    /// </summary>
    public string FechaCoberturaHasta { get; init; } = string.Empty;

    /// <summary>
    /// Indica si el producto está activo
    /// </summary>
    public bool Activo { get; init; }

    /// <summary>
    /// Rol del cliente en esta venta (Titular, Contratante)
    /// </summary>
    public string Rol { get; init; } = string.Empty;
}
