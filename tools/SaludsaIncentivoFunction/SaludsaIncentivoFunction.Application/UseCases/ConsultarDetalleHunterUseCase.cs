using SaludSa.IncentivoFunction.Application.Puertos;
using SaludSa.IncentivoFunction.Domain.Entidades;
using SaludSa.IncentivoFunction.Domain.Puertos;

namespace SaludSa.IncentivoFunction.Application.UseCases;

/// <summary>
/// Caso de uso que consulta el detalle de incentivos Hunter: por vendedor (con/sin presupuesto) o por gerente (número de vendedores).
/// </summary>
public class ConsultarDetalleHunterUseCase : IConsultarDetalleHunterUseCase
{
    private readonly IVentasHunterConsultaPort _port;

    /// <summary>
    /// Inicializa el caso de uso.
    /// </summary>
    /// <param name="port">Puerto de consulta de ventas.</param>
    public ConsultarDetalleHunterUseCase(IVentasHunterConsultaPort port)
    {
        _port = port ?? throw new ArgumentNullException(nameof(port));
    }

    /// <inheritdoc />
    public async Task<IEnumerable<DetalleIncentivosHunterInfo>> EjecutarAsync(
        FiltroVentasResumen filtro,
        CancellationToken cancellationToken = default)
    {
        return await _port.ConsultarDetalleHunterAsync(filtro, cancellationToken);
    }
}
