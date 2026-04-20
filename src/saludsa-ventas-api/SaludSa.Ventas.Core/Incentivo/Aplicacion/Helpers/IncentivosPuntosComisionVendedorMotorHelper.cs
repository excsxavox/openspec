using System.Globalization;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;
using ZonificacionVentaEntidad = SaludSa.Ventas.Core.ZonificacionVenta.Entidades.ZonificacionVenta;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Arma listas META (cantidad / valor monetario) y resuelve perfil desde zonificación para comisión vendedor vía motor de reglas.
/// </summary>
public static class IncentivosPuntosComisionVendedorMotorHelper
{
    /// <summary>
    /// Obtiene el <c>IdPerfil</c> más reciente (por <c>FechaInicioCambio</c> en zonificación) entre filas
    /// del usuario que solapan el intervalo del informe (sin filtrar por <c>Activo</c> ni <c>FechaEliminacion</c>).
    /// </summary>
    public static Guid? ResolverIdPerfilUsuarioEnPeriodo(
        Guid idUsuario,
        Guid idCompania,
        DateTime fechaInicioReporte,
        DateTime fechaFinReporteExclusivo,
        IReadOnlyList<ZonificacionVentaEntidad> zonas)
    {
        ZonificacionVentaEntidad? elegida = null;
        foreach (var z in zonas)
        {
            if (z.IdCompania != idCompania || z.IdUsuario != idUsuario)
                continue;
            if (!z.IdPerfil.HasValue || z.IdPerfil.Value == Guid.Empty)
                continue;
            if (!IncentivosVentasZonificacionHelper.IntervaloReporteSolapaFila(
                    fechaInicioReporte, fechaFinReporteExclusivo, z))
                continue;

            var inicio = z.FechaInicioCambio ?? DateTime.MinValue;
            if (elegida == null)
            {
                elegida = z;
                continue;
            }

            var inicioElegida = elegida.FechaInicioCambio ?? DateTime.MinValue;
            if (inicio >= inicioElegida)
                elegida = z;
        }

        return elegida?.IdPerfil;
    }

    /// <summary>
    /// Filtra parámetros <see cref="IncentivosPuntosParametrizacionConstantes.TipoParametroIncentivoMeta"/> por compañía, perfil y vigencia
    /// respecto al mes calendario, y construye listas ordenadas por <c>Parametro</c>.
    /// </summary>
    /// <returns><c>true</c> si ambas listas tienen la misma longitud y al menos un tramo.</returns>
    public static bool IntentarObtenerListasMetaVendedor(
        IReadOnlyList<ParametroIncentivoDto> parametros,
        Guid idCompania,
        Guid idPerfilVendedor,
        DateOnly primerDiaMesCalendario,
        DateOnly ultimoDiaMesCalendario,
        out List<decimal> cantidades,
        out List<decimal> valoresMonetarios)
    {
        cantidades = new List<decimal>();
        valoresMonetarios = new List<decimal>();

        bool SolapaMes(ParametroIncentivoDto p) =>
            p.VigenciaDesde <= ultimoDiaMesCalendario
            && (!p.VigenciaHasta.HasValue || p.VigenciaHasta.Value >= primerDiaMesCalendario);

        bool PerfilCoincide(ParametroIncentivoDto p) =>
            !p.IdPerfil.HasValue || p.IdPerfil.Value == Guid.Empty || p.IdPerfil.Value == idPerfilVendedor;

        bool CompaniaCoincide(ParametroIncentivoDto p) =>
            !p.IdCompania.HasValue || p.IdCompania.Value == Guid.Empty || p.IdCompania.Value == idCompania;

        IEnumerable<ParametroIncentivoDto> MetaBase() =>
            parametros.Where(p =>
                string.Equals(p.Tipo, IncentivosPuntosParametrizacionConstantes.TipoParametroIncentivoMeta, StringComparison.OrdinalIgnoreCase)
                && CompaniaCoincide(p)
                && PerfilCoincide(p)
                && SolapaMes(p));

        var cantidadFilas = MetaBase()
            .Where(p => string.Equals(
                p.TipoParametro,
                IncentivosPuntosParametrizacionConstantes.TipoParametroMetaCantidad,
                StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => p.Parametro ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var valorFilas = MetaBase()
            .Where(p => string.Equals(
                p.TipoParametro,
                IncentivosPuntosParametrizacionConstantes.TipoParametroMetaValorMonetario,
                StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => p.Parametro ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var p in cantidadFilas)
        {
            if (decimal.TryParse((p.Valor ?? string.Empty).Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var c))
                cantidades.Add(c);
        }

        foreach (var p in valorFilas)
        {
            if (decimal.TryParse((p.Valor ?? string.Empty).Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var v))
                valoresMonetarios.Add(v);
        }

        return cantidades.Count > 0 && cantidades.Count == valoresMonetarios.Count;
    }
}
