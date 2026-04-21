namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Un tramo de meta: empareja la fila <c>VALOR_MONETARIO</c> con la de <c>CANTIDAD</c> que comparten el mismo índice
/// (dígitos finales de <c>Parametro</c>; sin sufijo numérico = índice 0).
/// </summary>
public sealed class IncentivoParametroMetaTramoPareadoDto
{
    /// <summary>
    /// Índice del tramo: <c>0</c> si <c>Parametro</c> no termina en dígitos (p. ej. <c>CMP_VALOR_METAS</c> con <c>CMP_NUMERO_METAS</c>);
    /// en caso contrario el número final (p. ej. <c>1</c> para <c>CMP_VALOR_METAS1</c> y <c>CMP_NUMERO_METAS1</c>).
    /// </summary>
    public int IndiceTramo { get; set; }

    /// <summary>Fila con <c>TipoParametro</c> <c>VALOR_MONETARIO</c>; <c>null</c> si no hay fila para este índice.</summary>
    public ParametroIncentivoDto? ValorMonetario { get; set; }

    /// <summary>Fila con <c>TipoParametro</c> <c>CANTIDAD</c>; <c>null</c> si no hay fila para este índice.</summary>
    public ParametroIncentivoDto? CantidadPuntos { get; set; }
}
