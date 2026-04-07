using SaludSa.Ventas.Core.Incentivo.Aplicacion.CadenaResponsabilidad;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Documentacion;
using SaludSa.Ventas.Infraestructura.Incentivos.ManejadoresTablaIncentivosPorAgencia;

namespace SaludSa.Ventas.Infraestructura.Incentivos.ManejadoresFlujoIncentivosPorAgencia;

/// <summary>
/// Flujo para clientes distintos de IdAffinity 9 (Hunter): arma la grilla mensual y totales; el conteo de ventas por periodo lo resuelve la precarga
/// con <c>Ventas.IdVendedor</c> = <c>ZonificacionVenta.IdUsuario</c> (sin CUB ni digitalización). Otros ítems de
/// <see cref="IncentivosPorAgenciaHunterAlcanceFuncional"/> (motores de comisión, históricos Hunter, etc.) son extensión futura.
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

        contexto.EsFlujoHunterIncentivosPorAgencia = true;
        await _generadorFilasMensuales.ManejarAsync(contexto, cancellationToken).ConfigureAwait(false);
        await _agregarFilaTotales.ManejarAsync(contexto, cancellationToken).ConfigureAwait(false);
        return true;
    }
}
