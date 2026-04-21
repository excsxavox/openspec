using System.Globalization;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Catálogo de filas <c>Tipo=AGRUPACION</c>: filtra ventas permitidas y resuelve la fila de agrupación para acumular el detalle del informe.
/// </summary>
public sealed class IncentivosPuntosAgrupacionCatalogo
{
    private readonly List<ParametroIncentivoDto> _porProducto;
    private readonly List<ParametroIncentivoDto> _porGrupo;

    private IncentivosPuntosAgrupacionCatalogo(
        List<ParametroIncentivoDto> porProducto,
        List<ParametroIncentivoDto> porGrupo)
    {
        _porProducto = porProducto;
        _porGrupo = porGrupo;
    }

    /// <summary>
    /// Construye el catálogo vigente en el mes calendario indicado.
    /// </summary>
    public static IncentivosPuntosAgrupacionCatalogo Crear(
        IReadOnlyList<ParametroIncentivoDto> parametros,
        Guid idCompania,
        DateOnly primerDiaMesCalendario,
        DateOnly ultimoDiaMesCalendario)
    {
        bool SolapaMes(ParametroIncentivoDto p) =>
            p.VigenciaDesde <= ultimoDiaMesCalendario
            && (!p.VigenciaHasta.HasValue || p.VigenciaHasta.Value >= primerDiaMesCalendario);

        bool CompaniaCoincide(ParametroIncentivoDto p) =>
            !p.IdCompania.HasValue || p.IdCompania.Value == Guid.Empty || p.IdCompania.Value == idCompania;

        IEnumerable<ParametroIncentivoDto> Base() =>
            parametros.Where(p =>
                string.Equals(
                    p.Tipo,
                    IncentivosPuntosParametrizacionConstantes.TipoParametroIncentivoAgrupacion,
                    StringComparison.OrdinalIgnoreCase)
                && CompaniaCoincide(p)
                && SolapaMes(p)
                && !string.IsNullOrWhiteSpace(p.Parametro));

        var porProducto = Base()
            .Where(p => string.Equals(
                p.TipoParametro,
                IncentivosPuntosParametrizacionConstantes.TipoParametroAgrupacionPorProducto,
                StringComparison.OrdinalIgnoreCase))
            .ToList();

        var porGrupo = Base()
            .Where(p => string.Equals(
                p.TipoParametro,
                IncentivosPuntosParametrizacionConstantes.TipoParametroAgrupacionPorGrupoProducto,
                StringComparison.OrdinalIgnoreCase))
            .ToList();

        return new IncentivosPuntosAgrupacionCatalogo(porProducto, porGrupo);
    }

    /// <summary>
    /// Cantidad de reglas vigentes por producto cargadas en el catálogo (tras filtros de compañía, vigencia y <c>TipoParametro</c>).
    /// </summary>
    public int CantidadReglasPorProducto => _porProducto.Count;

    /// <summary>
    /// Cantidad de reglas vigentes por grupo de producto cargadas en el catálogo.
    /// </summary>
    public int CantidadReglasPorGrupo => _porGrupo.Count;

    /// <summary>
    /// La venta entra al cómputo si coincide el <c>Parametro</c> o algún id en <c>RelacionId</c> con <c>IdProducto</c> (por producto) o <c>IdGrupoProducto</c> (por grupo).
    /// </summary>
    public bool PermiteVenta(Venta venta)
    {
        ArgumentNullException.ThrowIfNull(venta);
        return MejorCoincidenciaPorProducto(venta) != null
            || MejorCoincidenciaPorGrupo(venta) != null;
    }

    /// <summary>
    /// Fila de agrupación para acumular: prioriza coincidencia por producto; si no hay, por grupo de producto.
    /// </summary>
    public ParametroIncentivoDto? ResolverAgrupacionParaVenta(Venta venta)
    {
        ArgumentNullException.ThrowIfNull(venta);
        return MejorCoincidenciaPorProducto(venta)
            ?? MejorCoincidenciaPorGrupo(venta);
    }

    private ParametroIncentivoDto? MejorCoincidenciaPorProducto(Venta venta)
    {
        return _porProducto
            .Where(p => CoincideFilaAgrupacionProducto(p, venta))
            .OrderByDescending(p => p.VigenciaDesde)
            .FirstOrDefault();
    }

    private ParametroIncentivoDto? MejorCoincidenciaPorGrupo(Venta venta)
    {
        return _porGrupo
            .Where(p => CoincideFilaAgrupacionGrupo(p, venta))
            .OrderByDescending(p => p.VigenciaDesde)
            .FirstOrDefault();
    }

    private static bool CoincideFilaAgrupacionProducto(ParametroIncentivoDto p, Venta venta)
    {
        var paramId = IntentarParsearId(p.Parametro);
        if (paramId.HasValue && paramId.Value == venta.IdProducto && venta.IdProducto > 0)
        {
            return true;
        }

        return CoincideRelacionIdConIdProducto(p.RelacionId, venta.IdProducto);
    }

    private static bool CoincideFilaAgrupacionGrupo(ParametroIncentivoDto p, Venta venta)
    {
        var paramId = IntentarParsearId(p.Parametro);
        if (paramId.HasValue && paramId.Value == venta.IdGrupoProducto && venta.IdGrupoProducto > 0)
        {
            return true;
        }

        return CoincideRelacionIdConIdGrupoProducto(p.RelacionId, venta.IdGrupoProducto);
    }

    private static bool CoincideRelacionIdConIdProducto(string? relacionId, int idProducto)
    {
        if (idProducto <= 0)
        {
            return false;
        }

        var rel = IncentivoParametrosRelacionIdParser.ObtenerIdsNumericosRelacionId(relacionId);
        return rel.Count > 0 && rel.Contains(idProducto);
    }

    private static bool CoincideRelacionIdConIdGrupoProducto(string? relacionId, int idGrupoProducto)
    {
        if (idGrupoProducto <= 0)
        {
            return false;
        }

        var rel = IncentivoParametrosRelacionIdParser.ObtenerIdsNumericosRelacionId(relacionId);
        return rel.Count > 0 && rel.Contains(idGrupoProducto);
    }

    private static int? IntentarParsearId(string? parametro)
    {
        if (string.IsNullOrWhiteSpace(parametro))
        {
            return null;
        }

        return int.TryParse(parametro.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var id)
            ? id
            : null;
    }
}
