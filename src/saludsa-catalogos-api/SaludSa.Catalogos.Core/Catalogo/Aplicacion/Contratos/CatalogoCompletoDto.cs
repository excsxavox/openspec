namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

/// <summary>
/// DTO para representar un catálogo completo con su maestro y detalles
/// </summary>
public record CatalogoCompletoDto
{
    public CatalogoMaestroDto Maestro { get; init; } = null!;
    public List<CatalogoDetalleDto> Detalles { get; init; } = new();
    public int TotalDetalles { get; init; }
}







