using SaludSa.Ventas.Core.Incentivo.Aplicacion.Modelos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Selección del vínculo API-regla vigente para una fecha de consulta de parametrización de incentivos.
/// </summary>
public static class ParametrizacionIncentivoApiReglaSeleccionHelper
{
    /// <summary>
    /// Elige el vínculo cuya regla aplica a <paramref name="fechaVigencia"/>, o en su defecto la regla abierta más reciente.
    /// </summary>
    public static ParametrizacionIncentivoCandidataApiReglaFila? SeleccionarPorVigenciaRegla(
        IReadOnlyList<ParametrizacionIncentivoCandidataApiReglaFila> filas,
        DateOnly fechaVigencia)
    {
        if (filas.Count == 0)
        {
            return null;
        }

        var enPeriodo = filas
            .Where(f => VigenciaCubreFecha(f.FechaInicioVigencia, f.FechaFinVigencia, fechaVigencia))
            .ToList();
        if (enPeriodo.Count > 0)
        {
            return enPeriodo
                .OrderByDescending(f => f.FechaInicioVigencia ?? DateOnly.MinValue)
                .First();
        }

        var reglasAbiertas = filas.Where(f => f.FechaFinVigencia == null).ToList();
        if (reglasAbiertas.Count == 0)
        {
            return null;
        }

        return reglasAbiertas
            .OrderByDescending(f => f.FechaInicioVigencia ?? DateOnly.MinValue)
            .First();
    }

    private static bool VigenciaCubreFecha(DateOnly? inicio, DateOnly? fin, DateOnly fecha)
    {
        var desdeOk = !inicio.HasValue || inicio.Value <= fecha;
        var hastaOk = !fin.HasValue || fin.Value >= fecha;
        return desdeOk && hastaOk;
    }
}
