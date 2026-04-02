using SaludSa.IncentivoFunction.Application.Puertos;
using SaludSa.IncentivoFunction.Domain.Entidades;
using SaludSa.IncentivoFunction.Domain.Puertos;

namespace SaludSa.IncentivoFunction.Application.UseCases;

/// <summary>
/// Caso de uso: detalle Internacional por mes calendario para informes tipo columnas mensuales.
/// </summary>
public class ConsultarDetalleIncentivosInternacionalPorMesUseCase : IConsultarDetalleIncentivosInternacionalPorMesUseCase
{
    private readonly IVentasInternacionalConsultaPort _port;

    /// <summary>
    /// Inicializa el caso de uso.
    /// </summary>
    public ConsultarDetalleIncentivosInternacionalPorMesUseCase(IVentasInternacionalConsultaPort port)
    {
        _port = port ?? throw new ArgumentNullException(nameof(port));
    }

    /// <inheritdoc />
    public async Task<IEnumerable<DetalleIncentivosInternacionalPorMesInfo>> EjecutarAsync(
        FiltroVentasResumen filtro,
        CancellationToken cancellationToken = default)
    {
        return await _port.ConsultarDetalleInternacionalPorMesAsync(filtro, cancellationToken);
    }
}
