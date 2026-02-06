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
    /// Fecha de venta (formateada como "dd-MM-yyyy")
    /// </summary>
    public string FechaVenta { get; init; } = string.Empty;

    /// <summary>
    /// Fecha de creación (formateada como "dd-MM-yyyy")
    /// </summary>
    public string? FechaCreacion { get; init; } = string.Empty;

    /// <summary>
    /// Indica si el producto está activo
    /// </summary>
    public bool Activo { get; init; }

    /// <summary>
    /// Rol del cliente en esta venta (Titular, Contratante)
    /// </summary>
    public string Rol { get; init; } = string.Empty;

    /// <summary>
    /// Nombre de la provincia del cliente (desde catálogo)
    /// </summary>
    public string Provincia { get; init; } = string.Empty;

    /// <summary>
    /// Nombre de la ciudad del cliente (desde catálogo)
    /// </summary>
    public string Ciudad { get; init; } = string.Empty;

    /// <summary>
    /// Lista de dependientes asociados al producto
    /// </summary>
    public List<DependienteDto> Dependientes { get; init; } = new();
}

/// <summary>
/// DTO que representa un dependiente asociado a un producto
/// </summary>
public record DependienteDto
{
    /// <summary>
    /// Nombres del dependiente
    /// </summary>
    public string Nombres { get; init; } = string.Empty;

    /// <summary>
    /// Apellidos del dependiente
    /// </summary>
    public string Apellidos { get; init; } = string.Empty;

    /// <summary>
    /// Parentesco con el titular (Hijo/a, Cónyuge, etc.)
    /// </summary>
    public string Parentesco { get; init; } = string.Empty;

    /// <summary>
    /// Género del dependiente
    /// </summary>
    public string Genero { get; init; } = string.Empty;

    /// <summary>
    /// Tipo de documento de identificación
    /// </summary>
    public string TipoDocumento { get; init; } = string.Empty;

    /// <summary>
    /// Número de identificación
    /// </summary>
    public string Identificacion { get; init; } = string.Empty;

    /// <summary>
    /// Edad del dependiente
    /// </summary>
    public int Edad { get; init; }

    /// <summary>
    /// Fecha de nacimiento (formateada como "dd-MM-yyyy")
    /// </summary>
    public string FechaNacimiento { get; init; } = string.Empty;

    /// <summary>
    /// Fecha de inclusión en el plan (formateada como "dd-MM-yyyy")
    /// </summary>
    public string FechaInclusion { get; init; } = string.Empty;
}
