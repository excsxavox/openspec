using System.Globalization;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Construye el total de puntos (<c>parametrosRegla.totalPuntos</c>) desde <c>IncentivoParametros</c> con <c>Tipo = PUNTO</c>,
/// emparejando <see cref="ParametroIncentivoDto.RelacionId"/> con <see cref="Venta.IdProducto"/> y distinguiendo upgrade con <see cref="Venta.IdVentasPadre"/>.
/// </summary>
public static class IncentivosPuntosReglaTotalPuntosHelper
{
    /// <summary>
    /// Indica si la venta se considera upgrade para puntos de regla (tiene venta padre con GUID no vacío).
    /// </summary>
    public static bool EsVentaUpgradeParaRegla(Venta venta)
    {
        ArgumentNullException.ThrowIfNull(venta);
        return venta.IdVentasPadre.HasValue && venta.IdVentasPadre.Value != Guid.Empty;
    }

    /// <summary>
    /// Construye mapas IdProducto → puntos para filas <c>Tipo = PUNTO</c> vigentes en el mes calendario.
    /// Si hay varias filas para el mismo producto y tipo de parámetro, prevalece la de <see cref="ParametroIncentivoDto.VigenciaDesde"/> más reciente.
    /// </summary>
    /// <param name="parametros">Parámetros de incentivo (p. ej. cargados con el incentivo).</param>
    /// <param name="idCompania">Compañía del informe.</param>
    /// <param name="primerDiaMesCalendario">Primer día del mes imputado.</param>
    /// <param name="ultimoDiaMesCalendario">Último día del mes imputado.</param>
    /// <returns>Mapas para <see cref="IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntos"/> y <see cref="IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntosUpgrade"/>.</returns>
    public static (
        Dictionary<int, decimal> PuntosPorIdProducto,
        Dictionary<int, decimal> PuntosUpgradePorIdProducto) ConstruirMapasPuntosPorProducto(
        IReadOnlyList<ParametroIncentivoDto> parametros,
        Guid idCompania,
        DateOnly primerDiaMesCalendario,
        DateOnly ultimoDiaMesCalendario)
    {
        var normales = ConstruirMapaInterno(
            parametros,
            idCompania,
            primerDiaMesCalendario,
            ultimoDiaMesCalendario,
            IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntos);
        var upgrades = ConstruirMapaInterno(
            parametros,
            idCompania,
            primerDiaMesCalendario,
            ultimoDiaMesCalendario,
            IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntosUpgrade);
        return (PuntosPorIdProducto: normales, PuntosUpgradePorIdProducto: upgrades);
    }

    /// <summary>
    /// Obtiene los puntos de una venta según mapas precalculados: upgrade usa solo upgrade; venta nueva usa solo puntos normales.
    /// Si no hay valor para el producto, devuelve <c>0</c>.
    /// </summary>
    public static decimal ObtenerPuntosVentaParaReglaMotor(
        Venta venta,
        IReadOnlyDictionary<int, decimal> puntosPorIdProducto,
        IReadOnlyDictionary<int, decimal> puntosUpgradePorIdProducto)
    {
        ArgumentNullException.ThrowIfNull(venta);
        ArgumentNullException.ThrowIfNull(puntosPorIdProducto);
        ArgumentNullException.ThrowIfNull(puntosUpgradePorIdProducto);

        var idProducto = venta.IdProducto;
        if (EsVentaUpgradeParaRegla(venta))
        {
            return puntosUpgradePorIdProducto.TryGetValue(idProducto, out var u) ? u : 0m;
        }

        return puntosPorIdProducto.TryGetValue(idProducto, out var n) ? n : 0m;
    }

    private static Dictionary<int, decimal> ConstruirMapaInterno(
        IReadOnlyList<ParametroIncentivoDto> parametros,
        Guid idCompania,
        DateOnly primerDiaMesCalendario,
        DateOnly ultimoDiaMesCalendario,
        string tipoParametroFila)
    {
        var resultado = new Dictionary<int, decimal>();

        bool SolapaMes(ParametroIncentivoDto p) =>
            p.VigenciaDesde <= ultimoDiaMesCalendario
            && (!p.VigenciaHasta.HasValue || p.VigenciaHasta.Value >= primerDiaMesCalendario);

        bool CompaniaCoincide(ParametroIncentivoDto p) =>
            !p.IdCompania.HasValue || p.IdCompania.Value == Guid.Empty || p.IdCompania.Value == idCompania;

        var filtrados = parametros
            .Where(p =>
                string.Equals(
                    p.Tipo,
                    IncentivosPuntosParametrizacionConstantes.TipoParametroIncentivoPunto,
                    StringComparison.OrdinalIgnoreCase)
                && string.Equals(p.TipoParametro, tipoParametroFila, StringComparison.OrdinalIgnoreCase)
                && CompaniaCoincide(p)
                && SolapaMes(p))
            .Select(p => (Param: p, IdProducto: IntentarParsearRelacionIdProducto(p.RelacionId)))
            .Where(x => x.IdProducto.HasValue)
            .Select(x => (x.Param, x.IdProducto!.Value))
            .ToList();

        foreach (var grupo in filtrados.GroupBy(x => x.Item2))
        {
            var mejor = grupo.MaxBy(x => x.Param.VigenciaDesde);
            if (decimal.TryParse(
                    (mejor.Param.Valor ?? string.Empty).Trim(),
                    NumberStyles.Number,
                    CultureInfo.InvariantCulture,
                    out var valor))
            {
                resultado[grupo.Key] = valor;
            }
        }

        return resultado;
    }

    private static int? IntentarParsearRelacionIdProducto(string? relacionId)
    {
        if (string.IsNullOrWhiteSpace(relacionId))
        {
            return null;
        }

        return int.TryParse(relacionId.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var id)
            ? id
            : null;
    }
}
