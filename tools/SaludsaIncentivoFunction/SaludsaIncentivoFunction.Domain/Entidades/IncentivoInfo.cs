namespace SaludSa.IncentivoFunction.Domain.Entidades;

/// <summary>
/// Representa la información de un incentivo leída desde la base de datos.
/// </summary>
public class IncentivoInfo
{
    public int Id { get; init; }
    public int IdTipoIncentivo { get; init; }
    public int IdCompania { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public bool Activo { get; init; }
    public DateTime FechaCreacion { get; init; }
}
