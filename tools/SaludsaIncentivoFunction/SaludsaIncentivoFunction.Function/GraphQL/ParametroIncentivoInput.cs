using HotChocolate;

namespace SaludSa.IncentivoFunction.Function.GraphQL;

/// <summary>
/// Tipo input de GraphQL que agrupa los cuatro campos de IncentivoParametros
/// para ser enviados como lista en la query getVentasResumen.
/// </summary>
public class ParametroIncentivoInput
{
    [GraphQLDescription("Valor del parámetro de incentivo — IncentivoParametros.Valor.")]
    public string? Valor { get; set; }

    [GraphQLDescription("Nombre del parámetro de incentivo — IncentivoParametros.Parametro.")]
    public string? Parametro { get; set; }

    [GraphQLDescription("Tipo del parámetro de incentivo — IncentivoParametros.TipoParametro.")]
    public string? TipoParametro { get; set; }

    [GraphQLDescription("Información de cálculo extra — IncentivoParametros.CalculoExtra (JSON opcional).")]
    public string? CalculoExtra { get; set; }

    [GraphQLDescription("Descripción en BDD — IncentivoParametros.Descripcion (ej. nombre comercial en exclusiones Internacional).")]
    public string? Descripcion { get; set; }
}
