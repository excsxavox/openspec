using SaludSa.IncentivoFunction.Application.Puertos;
using SaludSa.IncentivoFunction.Domain.Entidades;
using SaludSa.IncentivoFunction.Domain.Puertos;

namespace SaludSa.IncentivoFunction.Application.UseCases;

/// <summary>
/// Caso de uso que consulta el resumen de ventas Hunter: por vendedor, ventas Titular Solo, Titular+Familia y total.
/// </summary>
public class ConsultarVentasResumenHunterUseCase : IConsultarVentasResumenHunterUseCase
{
    private readonly IVentasHunterConsultaPort _port;

    /// <summary>
    /// Inicializa el caso de uso.
    /// </summary>
    public ConsultarVentasResumenHunterUseCase(IVentasHunterConsultaPort port)
    {
        _port = port ?? throw new ArgumentNullException(nameof(port));
    }

    /// <inheritdoc />
    public async Task<IEnumerable<VentaResumenHunterInfo>> EjecutarAsync(
        FiltroVentasResumen filtro,
        CancellationToken   cancellationToken = default)
    {
        return await _port.ConsultarResumenHunterAsync(filtro, cancellationToken);
    }
}
