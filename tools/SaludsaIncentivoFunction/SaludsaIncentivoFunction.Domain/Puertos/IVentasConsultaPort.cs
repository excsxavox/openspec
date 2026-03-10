using SaludSa.IncentivoFunction.Domain.Entidades;

namespace SaludSa.IncentivoFunction.Domain.Puertos;

/// <summary>
/// Puerto de salida para consultas de ventas.
/// </summary>
public interface IVentasConsultaPort
{
    Task<IEnumerable<VentaResumenInfo>> ConsultarResumenAsync(
        FiltroVentasResumen filtro,
        CancellationToken   cancellationToken = default);
}
