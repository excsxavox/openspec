using Microsoft.Extensions.DependencyInjection;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Infraestructura.Incentivos;

/// <summary>
/// Resuelve el caso de uso mensual en un <see cref="IServiceScope"/> nuevo para permitir ejecución en paralelo sin compartir <c>DbContext</c>.
/// </summary>
public sealed class ConsultarResumenIncentivosVentasMensualEnAmbitoAisladoEjecutor
    : IConsultarResumenIncentivosVentasMensualEnAmbitoAisladoCasoDeUso
{
    private readonly IServiceScopeFactory _scopeFactory;

    /// <summary>
    /// Constructor.
    /// </summary>
    public ConsultarResumenIncentivosVentasMensualEnAmbitoAisladoEjecutor(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
    }

    /// <inheritdoc />
    public async Task<RespuestaConsultaRepositorio<ResumenIncentivosVentasMensualFilaDto>> EjecutarAsync(
        ConsultarResumenIncentivosVentasMensualSolicitudDto solicitud,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        await using var scope = _scopeFactory.CreateAsyncScope();
        var casoDeUso = scope.ServiceProvider.GetRequiredService<IConsultarResumenIncentivosVentasMensualCasoDeUso>();
        return await casoDeUso.EjecutarAsync(solicitud, cancellationToken).ConfigureAwait(false);
    }
}
