using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Consolida filas del resumen mensual por usuario (suma de métricas y fusión de textos de geografía).
/// </summary>
public static class ResumenIncentivosVentasMensualFilasFusionHelper
{
    /// <summary>
    /// Agrupa por <see cref="ResumenIncentivosVentasMensualFilaDto.IdUsuario"/> y acumula totales.
    /// </summary>
    /// <param name="filasPorMes">Listas de filas por cada mes (orden de iteración conservado al unir).</param>
    /// <returns>Filas ordenadas por <see cref="ResumenIncentivosVentasMensualFilaDto.IdUsuario"/>.</returns>
    public static List<ResumenIncentivosVentasMensualFilaDto> FusionarPorUsuario(
        IReadOnlyList<IReadOnlyList<ResumenIncentivosVentasMensualFilaDto>> filasPorMes)
    {
        ArgumentNullException.ThrowIfNull(filasPorMes);
        var acumuladoPorUsuario = new Dictionary<Guid, ResumenIncentivosVentasMensualFilaDto>();

        foreach (var mes in filasPorMes)
        {
            if (mes == null || mes.Count == 0)
                continue;

            foreach (var fila in mes)
            {
                if (!acumuladoPorUsuario.TryGetValue(fila.IdUsuario, out var destino))
                {
                    acumuladoPorUsuario[fila.IdUsuario] = ClonarFilaBase(fila);
                    continue;
                }

                AcumularEnDestino(destino, fila);
            }
        }

        return acumuladoPorUsuario.Values.OrderBy(x => x.IdUsuario).ToList();
    }

    private static ResumenIncentivosVentasMensualFilaDto ClonarFilaBase(ResumenIncentivosVentasMensualFilaDto origen) =>
        new()
        {
            IdUsuario = origen.IdUsuario,
            Identificacion = origen.Identificacion,
            Nombre = origen.Nombre,
            Perfil = origen.Perfil,
            Ciudad = origen.Ciudad ?? string.Empty,
            Departamento = origen.Departamento ?? string.Empty,
            ConPresupuesto = origen.ConPresupuesto,
            NumeroVendedores = origen.NumeroVendedores,
            TotalVentas = origen.TotalVentas,
            VentasTitularSolo = origen.VentasTitularSolo,
            VentasTitularFamilia = origen.VentasTitularFamilia,
            TotalComision = origen.TotalComision
        };

    private static void AcumularEnDestino(ResumenIncentivosVentasMensualFilaDto destino, ResumenIncentivosVentasMensualFilaDto adicion)
    {
        destino.Identificacion = ElegirTextoPreferenteNoVacio(destino.Identificacion, adicion.Identificacion);
        destino.Nombre = ElegirTextoPreferenteNoVacio(destino.Nombre, adicion.Nombre);
        destino.Perfil = ElegirTextoPreferenteNoVacio(destino.Perfil, adicion.Perfil);
        destino.Ciudad = FusionarTextoGeografia(destino.Ciudad, adicion.Ciudad);
        destino.Departamento = FusionarTextoGeografia(destino.Departamento, adicion.Departamento);
        destino.ConPresupuesto = FusionarConPresupuesto(destino.ConPresupuesto, adicion.ConPresupuesto);
        destino.NumeroVendedores += adicion.NumeroVendedores;
        destino.TotalVentas += adicion.TotalVentas;
        destino.VentasTitularSolo += adicion.VentasTitularSolo;
        destino.VentasTitularFamilia += adicion.VentasTitularFamilia;
        destino.TotalComision += adicion.TotalComision;
    }

    private static string? ElegirTextoPreferenteNoVacio(string? actual, string? candidato)
    {
        if (!string.IsNullOrWhiteSpace(actual))
            return actual;
        return string.IsNullOrWhiteSpace(candidato) ? actual : candidato;
    }

    private static bool? FusionarConPresupuesto(bool? a, bool? b)
    {
        if (a == true || b == true)
            return true;
        if (a == null && b == null)
            return null;
        return false;
    }

    private static string FusionarTextoGeografia(string acumulado, string? nuevo)
    {
        if (string.IsNullOrWhiteSpace(nuevo))
            return acumulado;

        var sep = ResumenIncentivosVentasMensualConstantes.SeparadorTextoMultiLugar;
        if (string.IsNullOrWhiteSpace(acumulado))
            return nuevo.Trim();

        if (string.Equals(acumulado.Trim(), nuevo.Trim(), StringComparison.Ordinal))
            return acumulado;

        var partes = new HashSet<string>(StringComparer.Ordinal);
        foreach (var p in acumulado.Split(sep, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            partes.Add(p);
        foreach (var p in nuevo.Split(sep, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            partes.Add(p);

        return string.Join(sep, partes.OrderBy(x => x, StringComparer.Ordinal));
    }
}
