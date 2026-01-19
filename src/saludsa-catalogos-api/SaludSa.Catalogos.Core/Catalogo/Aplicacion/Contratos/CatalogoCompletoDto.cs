namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

/// <summary>
/// DTO para representar un catálogo completo con sus detalles
/// </summary>
public record CatalogoCompletoDto
{
    public CatalogoDto Catalogo { get; init; } = null!;
    public List<CatalogoDetalleDto> Detalles { get; init; } = new();
    public int TotalDetalles { get; init; }
}







