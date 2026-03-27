namespace SaludSa.IncentivoFunction.Domain.Entidades;

/// <summary>
/// Entrada del catálogo Internacional enviada en parámetros API (grupo de producto o exclusión por plan/producto).
/// </summary>
public class ReferenciaCatalogoInternacionalItem
{
    /// <summary>Identificador en parámetros: IdGrupoProducto (catálogo) o IdProducto (exclusión grupo 3).</summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>Nombre legible (Descripcion o Valor según BDD).</summary>
    public string Nombre { get; init; } = string.Empty;

    /// <summary><see cref="InternacionalMetadatoParametros.TipoParametroCatalogoGrupoProducto"/> u otro tipo metadato.</summary>
    public string TipoParametro { get; init; } = string.Empty;
}
