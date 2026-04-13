namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Parámetros de meta en <c>Incentivos.IncentivoParametros</c> por <c>IdPerfil</c>, con tramos emparejados
/// (valor monetario + cantidad por el mismo índice en <c>Parametro</c>).
/// </summary>
public sealed class IncentivoParametrosMetaPorPerfilGrupoDto
{
    /// <summary>Perfil Nexsa; <c>null</c> agrupa filas sin perfil asignado.</summary>
    public Guid? IdPerfil { get; set; }

    /// <summary>
    /// Tramos de comisión/meta: cada elemento une <c>VALOR_MONETARIO</c> y <c>CANTIDAD</c> con el mismo sufijo numérico en <c>Parametro</c> (sin sufijo = 0).
    /// </summary>
    public List<IncentivoParametroMetaTramoPareadoDto> TramosMeta { get; set; } = new();
}
