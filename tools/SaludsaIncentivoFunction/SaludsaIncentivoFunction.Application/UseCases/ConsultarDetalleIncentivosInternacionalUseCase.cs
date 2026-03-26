using SaludSa.IncentivoFunction.Application.Puertos;
using SaludSa.IncentivoFunction.Domain.Entidades;
using SaludSa.IncentivoFunction.Domain.Puertos;

namespace SaludSa.IncentivoFunction.Application.UseCases;

/// <summary>
/// Caso de uso que consulta el detalle de incentivos Internacional: total de puntos por vendedor en el período (sin agrupación por mes).
/// </summary>
public class ConsultarDetalleIncentivosInternacionalUseCase : IConsultarDetalleIncentivosInternacionalUseCase
{
    private readonly IVentasInternacionalConsultaPort _port;

    /// <summary>
    /// Inicializa el caso de uso.
    /// </summary>
    public ConsultarDetalleIncentivosInternacionalUseCase(IVentasInternacionalConsultaPort port)
    {
        _port = port ?? throw new ArgumentNullException(nameof(port));
    }

    /// <inheritdoc />
    public async Task<IEnumerable<DetalleIncentivosInternacionalInfo>> EjecutarAsync(
        FiltroVentasResumen filtro,
        CancellationToken cancellationToken = default)
    {
        return await _port.ConsultarDetalleInternacionalAsync(filtro, cancellationToken);
    }
}
