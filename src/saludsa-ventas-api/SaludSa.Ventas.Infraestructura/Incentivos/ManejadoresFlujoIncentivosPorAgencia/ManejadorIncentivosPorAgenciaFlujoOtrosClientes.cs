using SaludSa.Ventas.Core.Incentivo.Aplicacion.CadenaResponsabilidad;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Documentacion;
using SaludSa.Ventas.Infraestructura.Incentivos.ManejadoresTablaIncentivosPorAgencia;

namespace SaludSa.Ventas.Infraestructura.Incentivos.ManejadoresFlujoIncentivosPorAgencia;

/// <summary>
/// Flujo para clientes distintos de IdAffinity 9 (p. ej. Hunter). Hoy solo arma la grilla mensual y totales en cero; la lógica de negocio completa
/// debe alinearse con <see cref="IncentivosPorAgenciaHunterAlcanceFuncional"/> (zonificación, carga masiva, motores, reportes, catálogos, ventas, validaciones).
/// </summary>
/// <seealso cref="IncentivosPorAgenciaHunterAlcanceFuncional"/>
public sealed class ManejadorIncentivosPorAgenciaFlujoOtrosClientes : IIncentivosPorAgenciaFlujoClienteManejador
{
    private const int OrdenEjecucion = 20;

    private readonly ManejadorGenerarFilasMensualesIncentivosPorAgencia _generadorFilasMensuales;
    private readonly ManejadorAgregarFilaTotalesIncentivosPorAgencia _agregarFilaTotales;

    /// <summary>
    /// Inicializa el manejador con los eslabones de tabla reutilizables (solo generación y totales).
    /// </summary>
    public ManejadorIncentivosPorAgenciaFlujoOtrosClientes(
        ManejadorGenerarFilasMensualesIncentivosPorAgencia generadorFilasMensuales,
        ManejadorAgregarFilaTotalesIncentivosPorAgencia agregarFilaTotales)
    {
        _generadorFilasMensuales = generadorFilasMensuales
            ?? throw new ArgumentNullException(nameof(generadorFilasMensuales));
        _agregarFilaTotales = agregarFilaTotales ?? throw new ArgumentNullException(nameof(agregarFilaTotales));
    }

    /// <inheritdoc />
    public int Orden => OrdenEjecucion;

    /// <inheritdoc />
    public async Task<bool> IntentarManejarAsync(
        ConsultaIncentivosPorAgenciaContextoConstruccion contexto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contexto);

        if (IncentivosPorAgenciaFlujoClienteHelper.EsFlujoTablaInternacionalIdAffinityNueve(contexto.Solicitud))
        {
            return false;
        }

        // Placeholder: sustituir por cadena interna Hunter (carga desde tablas históricas, motores ejecutivo/jefatura, etc.) según IncentivosPorAgenciaHunterAlcanceFuncional.
        await _generadorFilasMensuales.ManejarAsync(contexto, cancellationToken).ConfigureAwait(false);
        await _agregarFilaTotales.ManejarAsync(contexto, cancellationToken).ConfigureAwait(false);
        return true;
    }
}
