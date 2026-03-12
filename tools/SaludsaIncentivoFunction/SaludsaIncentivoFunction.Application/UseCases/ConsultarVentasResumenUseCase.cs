using Microsoft.Extensions.Logging;
using SaludSa.IncentivoFunction.Application.Puertos;
using SaludSa.IncentivoFunction.Domain.Entidades;
using SaludSa.IncentivoFunction.Domain.Puertos;

namespace SaludSa.IncentivoFunction.Application.UseCases;

/// <summary>
/// Caso de uso que consulta el resumen de ventas agrupado por año, mes y vendedor.
/// </summary>
public class ConsultarVentasResumenUseCase : IConsultarVentasResumenUseCase
{
    private readonly IVentasConsultaPort                  _port;
    private readonly ILogger<ConsultarVentasResumenUseCase> _logger;

    public ConsultarVentasResumenUseCase(
        IVentasConsultaPort                  port,
        ILogger<ConsultarVentasResumenUseCase> logger)
    {
        _port   = port   ?? throw new ArgumentNullException(nameof(port));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<IEnumerable<VentaResumenInfo>> EjecutarAsync(
        FiltroVentasResumen filtro,
        CancellationToken   cancellationToken = default)
    {
        _logger.LogInformation(
            "Consultando resumen ventas IdCompania={IdCompania} Período={Inicio:yyyy-MM-dd}/{Fin:yyyy-MM-dd} IdsVendedores={Count} IdsLugares={LugaresCount}",
            filtro.IdCompania, filtro.FechaInicio, filtro.FechaFin,
            filtro.IdsVendedores?.Count ?? 0, filtro.IdsLugares?.Count ?? 0);

        return await _port.ConsultarResumenAsync(filtro, cancellationToken);
    }
}
