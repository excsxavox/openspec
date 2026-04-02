using SaludSa.IncentivoFunction.Application.Puertos;
using SaludSa.IncentivoFunction.Domain.Entidades;
using SaludSa.IncentivoFunction.Domain.Puertos;

namespace SaludSa.IncentivoFunction.Application.UseCases;

/// <summary>
/// Caso de uso que consulta el resumen de ventas agrupado por año, mes y vendedor.
/// </summary>
public class ConsultarVentasResumenUseCase : IConsultarVentasResumenUseCase
{
    private readonly IVentasResumenConsultaPort _port;

    /// <summary>
    /// Inicializa el caso de uso.
    /// </summary>
    public ConsultarVentasResumenUseCase(IVentasResumenConsultaPort port)
    {
        _port = port ?? throw new ArgumentNullException(nameof(port));
    }

    /// <inheritdoc />
    public async Task<IEnumerable<VentaResumenInfo>> EjecutarAsync(
        FiltroVentasResumen filtro,
        CancellationToken   cancellationToken = default)
    {
        return await _port.ConsultarResumenAsync(filtro, cancellationToken);
    }
}
