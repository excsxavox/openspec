namespace Reportes.Aplicacion.Contratos;

/// <summary>
/// Definición de una columna de grupo según <c>referenciasCatalogoInternacional</c> (solo catálogo de grupo de producto).
/// </summary>
public sealed class ColumnaGrupoCatalogoInternacional
{
    /// <summary>Inicializa la columna de catálogo.</summary>
    /// <param name="idCatalogo">Identificador de catálogo (p. ej. id de grupo de producto).</param>
    /// <param name="tituloGrupo">Texto del encabezado fusionado del bloque.</param>
    public ColumnaGrupoCatalogoInternacional(string idCatalogo, string tituloGrupo)
    {
        IdCatalogo = idCatalogo;
        TituloGrupo = tituloGrupo;
    }

    /// <summary>Identificador de catálogo (p. ej. id de grupo de producto).</summary>
    public string IdCatalogo { get; }

    /// <summary>Texto del encabezado fusionado del bloque.</summary>
    public string TituloGrupo { get; }
}
