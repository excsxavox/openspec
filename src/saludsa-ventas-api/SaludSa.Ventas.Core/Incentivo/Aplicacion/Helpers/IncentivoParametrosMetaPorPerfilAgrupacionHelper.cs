using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Une dos listas de <see cref="ParametroIncentivoDto"/> (valor monetario y cantidad) en grupos por <c>IdPerfil</c>
/// y empareja por índice de tramo en <c>Parametro</c>.
/// El filtro por <c>IdCompania</c> del front se aplica en <c>ParametrizacionIncentivoRepositorio</c> antes de invocar este helper.
/// </summary>
public static class IncentivoParametrosMetaPorPerfilAgrupacionHelper
{
    /// <summary>
    /// Construye grupos por <c>IdPerfil</c> y, en cada uno, <see cref="IncentivoParametrosMetaPorPerfilGrupoDto.TramosMeta"/>
    /// vía <see cref="IncentivoParametroMetaTramoEmparejamientoHelper.EmparejarValorMonetarioYCantidadPorIndiceTramo"/>.
    /// </summary>
    /// <param name="parametrosMetaValorMonetario">Filas <c>VALOR_MONETARIO</c> (meta en tipo).</param>
    /// <param name="parametrosMetaCantidad">Filas <c>CANTIDAD</c> (meta en tipo).</param>
    /// <returns>Grupos ordenados: primero <c>IdPerfil</c> informado (por GUID), al final <c>null</c> si aplica.</returns>
    public static List<IncentivoParametrosMetaPorPerfilGrupoDto> AgruparPorIdPerfil(
        IEnumerable<ParametroIncentivoDto>? parametrosMetaValorMonetario,
        IEnumerable<ParametroIncentivoDto>? parametrosMetaCantidad)
    {
        var monetarios = parametrosMetaValorMonetario?.ToList() ?? new List<ParametroIncentivoDto>();
        var cantidades = parametrosMetaCantidad?.ToList() ?? new List<ParametroIncentivoDto>();

        var clavesPerfil = monetarios
            .Select(m => m.IdPerfil)
            .Concat(cantidades.Select(c => c.IdPerfil))
            .Distinct()
            .OrderBy(id => id.HasValue ? 0 : 1)
            .ThenBy(id => id)
            .ToList();

        var resultado = new List<IncentivoParametrosMetaPorPerfilGrupoDto>(clavesPerfil.Count);
        foreach (var idPerfil in clavesPerfil)
        {
            var monPerfil = monetarios.Where(m => m.IdPerfil == idPerfil).ToList();
            var canPerfil = cantidades.Where(c => c.IdPerfil == idPerfil).ToList();
            resultado.Add(new IncentivoParametrosMetaPorPerfilGrupoDto
            {
                IdPerfil = idPerfil,
                TramosMeta = IncentivoParametroMetaTramoEmparejamientoHelper.EmparejarValorMonetarioYCantidadPorIndiceTramo(
                    monPerfil,
                    canPerfil)
            });
        }

        return resultado;
    }
}
