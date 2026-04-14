using System.Globalization;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Selecciona el grupo de parámetros META por perfil y arma la tarjeta «Comisión de cumplimiento de meta mensual» (<see cref="IncentivosMisVentasTramoComisionMetaDto"/>).
/// </summary>
public static class IncentivosMisVentasTramosComisionMetaDesdeParametrosHelper
{
    private const string FORMATO_ETIQUETA_POR_CADA_PUNTOS = "Por cada {0} puntos";

    private static readonly CultureInfo CulturaEtiqueta = CultureInfo.GetCultureInfo("es-ES");

    /// <summary>
    /// Elige el grupo cuyo <c>IdPerfil</c> coincide con <paramref name="idPerfilUsuario"/>; si no hay coincidencia, el grupo con <c>IdPerfil</c> nulo;
    /// si tampoco existe, el primero de la lista.
    /// </summary>
    public static IncentivoParametrosMetaPorPerfilGrupoDto? SeleccionarGrupoPorIdPerfil(
        IReadOnlyList<IncentivoParametrosMetaPorPerfilGrupoDto>? grupos,
        Guid? idPerfilUsuario)
    {
        if (grupos == null || grupos.Count == 0)
        {
            return null;
        }

        if (idPerfilUsuario.HasValue && idPerfilUsuario.Value != Guid.Empty)
        {
            var porPerfil = grupos.FirstOrDefault(g => g.IdPerfil == idPerfilUsuario);
            if (porPerfil != null)
            {
                return porPerfil;
            }
        }

        return grupos.FirstOrDefault(g => g.IdPerfil == null) ?? grupos[0];
    }

    /// <summary>
    /// Convierte tramos emparejados (CANTIDAD + VALOR_MONETARIO) en filas de la tarjeta de comisión por meta mensual.
    /// Solo incluye tramos con ambos lados presentes y valores numéricos parseables.
    /// </summary>
    public static List<IncentivosMisVentasTramoComisionMetaDto> MapearDesdeTramosPareados(
        IReadOnlyList<IncentivoParametroMetaTramoPareadoDto>? tramosMeta)
    {
        if (tramosMeta == null || tramosMeta.Count == 0)
        {
            return new List<IncentivosMisVentasTramoComisionMetaDto>();
        }

        var orden = 0;
        var lista = new List<IncentivosMisVentasTramoComisionMetaDto>();
        foreach (var tramo in tramosMeta.OrderBy(t => t.IndiceTramo))
        {
            if (tramo.CantidadPuntos == null || tramo.ValorMonetario == null)
            {
                continue;
            }

            if (!IntentarParseDecimalFlexible(tramo.CantidadPuntos.Valor, out var puntos))
            {
                continue;
            }

            if (!IntentarParseDecimalFlexible(tramo.ValorMonetario.Valor, out var montoUsd))
            {
                continue;
            }

            var textoPuntos = puntos == decimal.Truncate(puntos)
                ? decimal.Truncate(puntos).ToString("0", CulturaEtiqueta)
                : puntos.ToString("0.##", CulturaEtiqueta);

            lista.Add(new IncentivosMisVentasTramoComisionMetaDto
            {
                Etiqueta = string.Format(CulturaEtiqueta, FORMATO_ETIQUETA_POR_CADA_PUNTOS, textoPuntos),
                PuntosPorTramo = puntos,
                MontoUsd = montoUsd,
                Orden = orden++
            });
        }

        return lista;
    }

    private static bool IntentarParseDecimalFlexible(string? texto, out decimal valor)
    {
        valor = 0;
        if (string.IsNullOrWhiteSpace(texto))
        {
            return false;
        }

        var t = texto.Trim();
        if (decimal.TryParse(t, NumberStyles.Number, CultureInfo.InvariantCulture, out valor))
        {
            return true;
        }

        return decimal.TryParse(t, NumberStyles.Number, CulturaEtiqueta, out valor);
    }
}
