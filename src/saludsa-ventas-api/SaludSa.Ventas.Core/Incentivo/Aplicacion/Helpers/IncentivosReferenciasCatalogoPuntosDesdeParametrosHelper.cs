using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Discriminador para elegir filas de catálogo de agrupación dentro de <see cref="ParametroIncentivoDto"/>.
/// </summary>
public enum FiltroTipoFilaCatalogoAgrupacionPuntos
{
    /// <summary><c>Tipo</c> igual a <see cref="IncentivosPuntosParametrizacionConstantes.TipoParametroIncentivoAgrupacion"/> (informe detalle por puntos).</summary>
    TipoCoincideAgrupacion,

    /// <summary><c>Tipo</c> como <c>LIKE '%agrupa%'</c> (tarjeta valor por producto en mis ventas).</summary>
    TipoContieneAgrupa
}

/// <summary>
/// Construye el catálogo de referencias (nombre + multiplicador vía <c>RelacionId</c>) a partir de filas de <c>IncentivoParametros</c>,
/// alineado a <see cref="IncentivosPuntosReferenciasCatalogoMultiplicadorHelper"/>.
/// </summary>
public static class IncentivosReferenciasCatalogoPuntosDesdeParametrosHelper
{
    /// <summary>
    /// Recorre <paramref name="parametros"/> y devuelve una fila por cada parámetro de agrupación que cumpla <paramref name="filtroTipo"/>;
    /// el multiplicador se resuelve con filas <c>PUNTO</c>, <c>Parametro=CANTIDAD</c> (<c>NUMERO_PUNTOS</c> primero, si no <c>NUMERO_PUNTOS_UPGRADE</c>) de la misma lista, por orden de ids en <c>RelacionId</c> de la agrupación.
    /// </summary>
    /// <param name="parametros">Parámetros del incentivo (agrupación + filas punto enlazadas).</param>
    /// <param name="filtroTipo">Criterio sobre la columna <c>Tipo</c> de la fila de agrupación.</param>
    /// <returns>Lista ordenada según el orden de aparición en <paramref name="parametros"/>.</returns>
    public static List<ReferenciasCatalogoPuntosDto> ConstruirLista(
        IReadOnlyList<ParametroIncentivoDto> parametros,
        FiltroTipoFilaCatalogoAgrupacionPuntos filtroTipo)
    {
        var lista = new List<ReferenciasCatalogoPuntosDto>();
        if (parametros == null || parametros.Count == 0)
        {
            return lista;
        }

        foreach (var p in parametros)
        {
            if (!EsFilaAgrupacionCatalogoSegunFiltro(p, filtroTipo))
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(p.Parametro) && string.IsNullOrWhiteSpace(p.Valor))
            {
                continue;
            }

            var idParametro = (p.Parametro ?? string.Empty).Trim();
            var nombreValor = (p.Valor ?? string.Empty).Trim();
            var tipoParametro = string.IsNullOrWhiteSpace(p.TipoParametro)
                ? (p.Tipo ?? string.Empty).Trim()
                : p.TipoParametro.Trim();

            var multiplicador = IncentivosPuntosReferenciasCatalogoMultiplicadorHelper.ResolverMultiplicadorDesdeRelacionIdsPuntos(
                p.RelacionId,
                parametros);

            lista.Add(new ReferenciasCatalogoPuntosDto
            {
                Id = string.IsNullOrEmpty(idParametro) ? p.Id.ToString() : idParametro,
                Nombre = nombreValor,
                TipoParametro = tipoParametro,
                Multiplicador = multiplicador
            });
        }

        return lista;
    }

    private static bool EsFilaAgrupacionCatalogoSegunFiltro(
        ParametroIncentivoDto p,
        FiltroTipoFilaCatalogoAgrupacionPuntos filtroTipo)
    {
        if (string.IsNullOrEmpty(p.Tipo))
        {
            return false;
        }

        return filtroTipo switch
        {
            FiltroTipoFilaCatalogoAgrupacionPuntos.TipoCoincideAgrupacion => string.Equals(
                p.Tipo,
                IncentivosPuntosParametrizacionConstantes.TipoParametroIncentivoAgrupacion,
                StringComparison.OrdinalIgnoreCase),
            FiltroTipoFilaCatalogoAgrupacionPuntos.TipoContieneAgrupa => p.Tipo.Contains(
                "agrupa",
                StringComparison.OrdinalIgnoreCase),
            _ => false
        };
    }
}
