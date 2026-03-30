namespace SaludSa.IncentivoFunction.Domain.Entidades;

/// <summary>
/// Value object que representa un ítem de filtro de parámetros de incentivo.
/// Incluye campos alineados con <c>IncentivoParametros</c> usados en GraphQL y metadatos Internacional.
/// </summary>
public class ParametroIncentivoFiltro
{
    public string? Valor         { get; }
    public string? Parametro     { get; }
    public string? TipoParametro { get; }
    public string? CalculoExtra  { get; }

    /// <summary>Descripción en BDD (ej. nombre comercial del producto en exclusiones).</summary>
    public string? Descripcion   { get; }

    public ParametroIncentivoFiltro(
        string? valor         = null,
        string? parametro     = null,
        string? tipoParametro = null,
        string? calculoExtra  = null,
        string? descripcion   = null)
    {
        Valor         = valor;
        Parametro     = parametro;
        TipoParametro = tipoParametro;
        CalculoExtra  = calculoExtra;
        Descripcion   = descripcion;
    }
}
