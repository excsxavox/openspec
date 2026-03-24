using SaludSa.IncentivoFunction.Application.Puertos;
using SaludSa.IncentivoFunction.Domain.Entidades;
using SaludSa.IncentivoFunction.Domain.Puertos;

namespace SaludSa.IncentivoFunction.Application.UseCases;

/// <summary>
/// Caso de uso que consulta el detalle por plan y lo agrupa por persona (idVendedor/idGerente),
/// devolviendo un registro por persona con detallePorPlan y totales para que el orquestador no tenga que agregar.
/// </summary>
public class ConsultarDetalleIncentivosInternacionalPorPersonaUseCase : IConsultarDetalleIncentivosInternacionalPorPersonaUseCase
{
    private const string CodigoPerfilGerente = "GERENTE";

    private readonly IConsultarDetalleIncentivosInternacionalPorPlanUseCase _porPlanUseCase;
    private readonly IVentasEquipoZonificacionConsultaPort _ventasConsultaPort;

    /// <summary>
    /// Inicializa el caso de uso.
    /// </summary>
    public ConsultarDetalleIncentivosInternacionalPorPersonaUseCase(
        IConsultarDetalleIncentivosInternacionalPorPlanUseCase porPlanUseCase,
        IVentasEquipoZonificacionConsultaPort ventasConsultaPort)
    {
        _porPlanUseCase = porPlanUseCase ?? throw new ArgumentNullException(nameof(porPlanUseCase));
        _ventasConsultaPort = ventasConsultaPort ?? throw new ArgumentNullException(nameof(ventasConsultaPort));
    }

    /// <inheritdoc />
    public async Task<IEnumerable<DetalleIncentivosInternacionalPorPersonaInfo>> EjecutarAsync(
        FiltroVentasResumen filtro,
        CancellationToken cancellationToken = default)
    {
        var filasPorPlan = await _porPlanUseCase
            .EjecutarAsync(filtro, cancellationToken)
            .ConfigureAwait(false);

        var listaPorPlan = filasPorPlan.ToList();
        if (listaPorPlan.Count == 0)
        {
            return Array.Empty<DetalleIncentivosInternacionalPorPersonaInfo>();
        }

        IReadOnlyDictionary<Guid, int>? conteoComisionadosPorGerente = null;
        if (string.Equals(filtro.CodigoPerfil, CodigoPerfilGerente, StringComparison.OrdinalIgnoreCase)
            && filtro.IdsGerentes is { Count: > 0 })
        {
            conteoComisionadosPorGerente = await _ventasConsultaPort
                .ContarComisionadosEquipoPorGerenteAsync(filtro, cancellationToken)
                .ConfigureAwait(false);
        }

        var agrupado = listaPorPlan
            .GroupBy(f => f.IdVendedor)
            .Select(grupo =>
            {
                var idVendedor = grupo.Key;
                var detallePorPlan = grupo
                    .Select(f => new DetallePorPlanItem
                    {
                        IdPlan = f.IdPlan,
                        VentasMesActualCobradas = f.VentasMesActualCobradas,
                        VentasMesesAnterioresCobradas = f.VentasMesesAnterioresCobradas,
                        VentasCobradasDigitalizadas = f.VentasCobradasDigitalizadas,
                        PuntosGanadosVentas = f.PuntosGanadosVentas,
                        PuntosGanadosUpgrades = f.PuntosGanadosUpgrades,
                        PuntosGanadosPlan = f.PuntosGanadosPlan,
                        TotalPuntosDigitalizadosPlan = f.TotalPuntosDigitalizadosPlan
                    })
                    .ToList();

                var totalPuntosGanados = grupo.Sum(f => f.PuntosGanadosPlan);
                var totalPuntosDigitalizados = grupo.Sum(f => f.TotalPuntosDigitalizadosPlan);

                int? numeroVendedores = null;
                if (conteoComisionadosPorGerente != null
                    && conteoComisionadosPorGerente.TryGetValue(idVendedor, out var nComisionados))
                {
                    numeroVendedores = nComisionados;
                }

                return new DetalleIncentivosInternacionalPorPersonaInfo
                {
                    IdVendedor = idVendedor,
                    DetallePorPlan = detallePorPlan,
                    TotalPuntosGanados = totalPuntosGanados,
                    TotalPuntosDigitalizados = totalPuntosDigitalizados,
                    NumeroVendedores = numeroVendedores
                };
            })
            .ToList();

        return agrupado;
    }
}
