using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Documentacion;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Determina si la solicitud debe ejecutar el flujo de tabla internacional (IdAffinity 9) u otros clientes (Hunter y futuros).
/// </summary>
/// <seealso cref="IncentivosPorAgenciaHunterAlcanceFuncional"/>
public static class IncentivosPorAgenciaFlujoClienteHelper
{
    /// <summary>
    /// Indica si aplica el flujo de tabla internacional existente (<see cref="IncentivosPorAgenciaIdAffinityConstantes.ID_AFFINITY_CLIENTE_FLUJO_TABLA_INCENTIVOS_INTERNACIONAL"/>).
    /// Prioridad: <c>idAffinity</c> numérico; si no está definido, <c>idTenant</c> solo si es entero (no GUID);
    /// si no se puede deducir, se asume flujo internacional por compatibilidad con clientes que solo envían GUID de compañía.
    /// </summary>
    public static bool EsFlujoTablaInternacionalIdAffinityNueve(ConsultarIncentivosPorAgenciaSolicitudDto solicitud)
    {
        ArgumentNullException.ThrowIfNull(solicitud);

        if (IntentarObtenerIdAffinityParaEnrutamiento(solicitud.IdAffinity, out var desdeAffinity))
        {
            return desdeAffinity == IncentivosPorAgenciaIdAffinityConstantes.ID_AFFINITY_CLIENTE_FLUJO_TABLA_INCENTIVOS_INTERNACIONAL;
        }

        if (IntentarObtenerIdAffinityParaEnrutamiento(solicitud.IdTenant, out var desdeTenant))
        {
            return desdeTenant == IncentivosPorAgenciaIdAffinityConstantes.ID_AFFINITY_CLIENTE_FLUJO_TABLA_INCENTIVOS_INTERNACIONAL;
        }

        return true;
    }

    private static bool IntentarObtenerIdAffinityParaEnrutamiento(string? texto, out int idAffinity)
    {
        idAffinity = 0;
        if (string.IsNullOrWhiteSpace(texto))
        {
            return false;
        }

        var trim = texto.Trim();
        if (Guid.TryParse(trim, out var g) && g != Guid.Empty)
        {
            return false;
        }

        return int.TryParse(trim, out idAffinity) && idAffinity > 0;
    }
}
