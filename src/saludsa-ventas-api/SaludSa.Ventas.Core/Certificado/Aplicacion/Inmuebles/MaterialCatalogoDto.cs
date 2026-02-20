namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;

/// <summary>
/// DTO para representar un material del catálogo de Affinity
/// </summary>
public record MaterialCatalogoDto(
    int Id,
    string Name,
    string? Code);
