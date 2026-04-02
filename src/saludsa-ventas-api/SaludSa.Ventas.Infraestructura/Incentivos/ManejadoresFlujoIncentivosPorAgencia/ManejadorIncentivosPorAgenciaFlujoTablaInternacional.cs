using System.Linq;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.CadenaResponsabilidad;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

namespace SaludSa.Ventas.Infraestructura.Incentivos.ManejadoresFlujoIncentivosPorAgencia;

/// <summary>
/// Flujo cliente IdAffinity 9: ejecuta la cadena completa de construcción de tabla (mensual, carga fuente, totales).
/// </summary>
public sealed class ManejadorIncentivosPorAgenciaFlujoTablaInternacional : IIncentivosPorAgenciaFlujoClienteManejador
{
    private const int OrdenEjecucion = 10;

    private readonly IEnumerable<IIncentivosPorAgenciaTablaManejador> _manejadoresTabla;

    /// <summary>
    /// Inicializa el manejador con los eslabones de tabla registrados en infraestructura.
    /// </summary>
    public ManejadorIncentivosPorAgenciaFlujoTablaInternacional(
        IEnumerable<IIncentivosPorAgenciaTablaManejador> manejadoresTabla)
    {
        _manejadoresTabla = manejadoresTabla ?? throw new ArgumentNullException(nameof(manejadoresTabla));
    }

    /// <inheritdoc />
    public int Orden => OrdenEjecucion;

    /// <inheritdoc />
    public async Task<bool> IntentarManejarAsync(
        ConsultaIncentivosPorAgenciaContextoConstruccion contexto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contexto);

        if (!IncentivosPorAgenciaFlujoClienteHelper.EsFlujoTablaInternacionalIdAffinityNueve(contexto.Solicitud))
        {
            return false;
        }

        foreach (var manejador in _manejadoresTabla.OrderBy(m => m.Orden))
        {
            cancellationToken.ThrowIfCancellationRequested();
            await manejador.ManejarAsync(contexto, cancellationToken).ConfigureAwait(false);
        }

        return true;
    }
}
