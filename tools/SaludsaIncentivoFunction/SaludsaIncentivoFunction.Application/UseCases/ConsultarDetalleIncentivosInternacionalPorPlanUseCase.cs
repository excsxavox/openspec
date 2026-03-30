using SaludSa.IncentivoFunction.Application.Puertos;
using SaludSa.IncentivoFunction.Domain.Entidades;
using SaludSa.IncentivoFunction.Domain.Puertos;

namespace SaludSa.IncentivoFunction.Application.UseCases;

/// <summary>
/// Caso de uso que consulta el detalle de incentivos Internacional por (idVendedor o idGerente) y plan.
/// </summary>
public class ConsultarDetalleIncentivosInternacionalPorPlanUseCase : IConsultarDetalleIncentivosInternacionalPorPlanUseCase
{
    private readonly IVentasInternacionalConsultaPort _port;

    /// <summary>
    /// Inicializa el caso de uso.
    /// </summary>
    public ConsultarDetalleIncentivosInternacionalPorPlanUseCase(IVentasInternacionalConsultaPort port)
    {
        _port = port ?? throw new ArgumentNullException(nameof(port));
    }

    /// <inheritdoc />
    public async Task<IEnumerable<DetalleIncentivosInternacionalPorPlanInfo>> EjecutarAsync(
        FiltroVentasResumen filtro,
        CancellationToken cancellationToken = default)
    {
        return await _port.ConsultarDetalleInternacionalPorPlanAsync(filtro, cancellationToken)
            .ConfigureAwait(false);
    }
}
