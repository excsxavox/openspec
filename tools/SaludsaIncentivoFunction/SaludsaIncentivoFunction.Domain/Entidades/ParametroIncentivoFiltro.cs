namespace SaludSa.IncentivoFunction.Domain.Entidades;

/// <summary>
/// Value object que representa un ítem de filtro de parámetros de incentivo.
/// Agrupa los cuatro campos de IncentivoParametros usados como criterio de búsqueda.
/// </summary>
public class ParametroIncentivoFiltro
{
    public string? Valor         { get; }
    public string? Parametro     { get; }
    public string? TipoParametro { get; }
    public string? CalculoExtra  { get; }

    public ParametroIncentivoFiltro(
        string? valor         = null,
        string? parametro     = null,
        string? tipoParametro = null,
        string? calculoExtra  = null)
    {
        Valor         = valor;
        Parametro     = parametro;
        TipoParametro = tipoParametro;
        CalculoExtra  = calculoExtra;
    }
}
