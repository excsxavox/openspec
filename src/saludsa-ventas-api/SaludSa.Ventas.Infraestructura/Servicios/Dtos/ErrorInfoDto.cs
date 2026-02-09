namespace SaludSa.Ventas.Infraestructura.Servicios.Dtos;

/// <summary>
/// DTO que representa información de error de las APIs externas
/// </summary>
internal record ErrorInfoDto
{
    /// <summary>
    /// Código de error
    /// </summary>
    public int Code { get; init; }

    /// <summary>
    /// Título del error
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// Mensaje de error
    /// </summary>
    public string? Message { get; init; }

    /// <summary>
    /// Mensaje de debug
    /// </summary>
    public string? DebugMessage { get; init; }
}
