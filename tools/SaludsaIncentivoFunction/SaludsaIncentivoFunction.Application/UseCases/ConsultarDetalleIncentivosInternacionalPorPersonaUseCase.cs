using SaludSa.IncentivoFunction.Application.Puertos;
using SaludSa.IncentivoFunction.Domain.Entidades;
using SaludSa.IncentivoFunction.Domain.Puertos;

namespace SaludSa.IncentivoFunction.Application.UseCases;

/// <summary>
/// Caso de uso que consulta el detalle por plan y lo agrupa por persona (idVendedor/idGerente),
/// devolviendo un registro por persona con detallePorPlan y totales para que el orquestador no tenga que agregar.
/// Uso previsto: <b>como máximo un</b> id en <see cref="FiltroVentasResumen.IdsVendedores"/> o <b>como máximo un</b> id en
/// <see cref="FiltroVentasResumen.IdsGerentes"/> (el API Ventas lo valida en reporte; aquí se refuerza para llamadas directas a la Function).
/// </summary>
public class ConsultarDetalleIncentivosInternacionalPorPersonaUseCase : IConsultarDetalleIncentivosInternacionalPorPersonaUseCase
{
    private const string CodigoPerfilGerente = "GERENTE";

    /// <summary>Mensaje cuando hay más de un vendedor en el filtro.</summary>
    public const string MensajeVariosVendedores =
        "DetalleIncentivosInternacionalPorPersona admite como máximo un idVendedor en idVendedores.";

    /// <summary>Mensaje cuando hay más de un gerente en el filtro.</summary>
    public const string MensajeVariosGerentes =
        "DetalleIncentivosInternacionalPorPersona admite como máximo un idGerente en idGerentes.";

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
        ValidarFiltroUnSoloActorInternacionalPorPersona(filtro);

        var filasPorPlan = await _porPlanUseCase
            .EjecutarAsync(filtro, cancellationToken)
            .ConfigureAwait(false);

        var listaPorPlan = filasPorPlan.ToList();

        if (listaPorPlan.Count == 0)
            return Array.Empty<DetalleIncentivosInternacionalPorPersonaInfo>();

        IReadOnlyDictionary<Guid, int>? conteoComisionadosPorGerente = null;
        if (string.Equals(filtro.CodigoPerfil, CodigoPerfilGerente, StringComparison.OrdinalIgnoreCase))
        {
            conteoComisionadosPorGerente = await _ventasConsultaPort
                .ContarComisionadosEquipoPorGerenteAsync(filtro, cancellationToken)
                .ConfigureAwait(false);
        }

        var referenciasCatalogo = InternacionalMetadatoParametros.ConstruirReferenciasCatalogo(filtro.Parametros);

        var agrupado = listaPorPlan
            .GroupBy(f => f.IdVendedor)
            .Select(grupo =>
            {
                var idVendedor = grupo.Key;
                var detallePorPlan = grupo
                    .Select(f =>
                    {
                        var nombre = InternacionalMetadatoParametros.ResolverNombreProductoParametrizado(
                            f.IdPlan,
                            f.IdGrupoProducto,
                            f.IdProducto ?? 0,
                            filtro.Parametros);
                        return new DetallePorPlanItem
                    {
                        IdPlan = f.IdPlan,
                        IdGrupoProducto = f.IdGrupoProducto,
                        IdProducto = f.IdProducto,
                        EsAgregacionPorGrupoProducto = f.EsAgregacionPorGrupoProducto,
                        NombreProductoParametrizado = nombre,
                        VentasMesActualCobradas = f.VentasMesActualCobradas,
                        VentasMesesAnterioresCobradas = f.VentasMesesAnterioresCobradas,
                        VentasCobradasDigitalizadas = f.VentasCobradasDigitalizadas,
                        UpgradesMesActualCobradas = f.UpgradesMesActualCobradas,
                        UpgradesMesesAnterioresCobradas = f.UpgradesMesesAnterioresCobradas,
                        UpgradesCobradasDigitalizadas = f.UpgradesCobradasDigitalizadas,
                        PuntosGanadosVentas = f.PuntosGanadosVentas,
                        PuntosGanadosUpgrades = f.PuntosGanadosUpgrades,
                        PuntosGanadosPlan = f.PuntosGanadosPlan,
                        TotalPuntosDigitalizadosPlan = f.TotalPuntosDigitalizadosPlan,
                        HasUpgrade = f.HasUpgrade
                    };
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
                    ReferenciasCatalogoInternacional = referenciasCatalogo,
                    TotalPuntosGanados = totalPuntosGanados,
                    TotalPuntosDigitalizados = totalPuntosDigitalizados,
                    NumeroVendedores = numeroVendedores
                };
            })
            .ToList();

        return agrupado;
    }

    private static void ValidarFiltroUnSoloActorInternacionalPorPersona(FiltroVentasResumen filtro)
    {
        var nV = filtro.IdsVendedores?.Count ?? 0;
        if (nV > 1)
            throw new ArgumentException(MensajeVariosVendedores, nameof(filtro));

        var nG = filtro.IdsGerentes?.Count ?? 0;
        if (nG > 1)
            throw new ArgumentException(MensajeVariosGerentes, nameof(filtro));
    }
}
