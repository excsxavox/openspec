using SaludSa.Ventas.Core.Incentivo.Aplicacion.CadenaResponsabilidad;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Infraestructura.Incentivos.ManejadoresTablaIncentivosPorAgencia;

/// <summary>
/// Eslabón reservado en la cadena del flujo internacional; la precarga ventas + CUB vive en
/// <see cref="IncentivosPorAgenciaVentasPrimeraCuotaCubPrecargaServicio"/> (caso de uso tras los flujos por cliente).
/// </summary>
public sealed class ManejadorCargaDatosFuenteIncentivosPorAgencia : IIncentivosPorAgenciaTablaManejador
{
    private const int OrdenEjecucion = 50;

    /// <inheritdoc />
    public int Orden => OrdenEjecucion;

    /// <inheritdoc />
    public Task ManejarAsync(
        ConsultaIncentivosPorAgenciaContextoConstruccion contexto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contexto);
        return Task.CompletedTask;
    }
}
