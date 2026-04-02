using SaludSa.IncentivoFunction.Application.Diagnostico;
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

    /// <summary>Fuerza la rama COMISIONA del detalle por plan (ventas propias o agregado por lugares, sin promedio gerente).</summary>
    private const string CodigoPerfilComisiona = "COMISIONA";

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
        try
        {
        ValidarFiltroUnSoloActorInternacionalPorPersona(filtro);

        if (DetalleInternacionalTrazas.Habilitada)
        {
            Console.WriteLine(
                $"[NEXSA_TRACE] PorPersona.IN compania={filtro.IdCompania} perfil={filtro.CodigoPerfil ?? "null"} " +
                $"v={filtro.IdsVendedores?.Count ?? 0} g={filtro.IdsGerentes?.Count ?? 0} lugares={filtro.IdsLugares?.Count ?? 0} " +
                $"parametros={filtro.Parametros.Count}");
        }

        var esGerenteConIdUnico = string.Equals(filtro.CodigoPerfil, CodigoPerfilGerente, StringComparison.OrdinalIgnoreCase)
            && filtro.IdsGerentes is { Count: 1 };

        List<DetalleIncentivosInternacionalPorPlanInfo> listaPorPlan;
        IReadOnlyList<DetallePorPlanItem> detalleVentasLugaresGerencia = Array.Empty<DetallePorPlanItem>();

        if (esGerenteConIdUnico)
        {
            var idGerente = filtro.IdsGerentes![0];
            if (DetalleInternacionalTrazas.Habilitada)
                Console.WriteLine($"[NEXSA_TRACE] PorPersona rama GERENTE idGerente={idGerente}");

            var filtroVentasPropiasGerente = new FiltroVentasResumen(
                filtro.IdCompania,
                filtro.FechaInicio,
                filtro.FechaFin,
                idsVendedores: new[] { idGerente },
                idsLugares: filtro.IdsLugares,
                parametros: filtro.Parametros,
                codigoPerfil: CodigoPerfilComisiona,
                idsGerentes: null);

            listaPorPlan = (await _porPlanUseCase
                .EjecutarAsync(filtroVentasPropiasGerente, cancellationToken)
                .ConfigureAwait(false)).ToList();

            if (DetalleInternacionalTrazas.Habilitada)
                Console.WriteLine($"[NEXSA_TRACE] PorPersona tras ventas propias gerente: filasPorPlan={listaPorPlan.Count}");

            var lugaresDondeEsGerente = await _ventasConsultaPort
                .ObtenerIdsLugaresDondeUsuarioEsGerenteEnPeriodoAsync(filtro, idGerente, cancellationToken)
                .ConfigureAwait(false);

            if (DetalleInternacionalTrazas.Habilitada)
            {
                Console.WriteLine(
                    $"[NEXSA_TRACE] PorPersona lugaresDondeEsGerente count={lugaresDondeEsGerente.Count} " +
                    $"primeros=[{string.Join(",", lugaresDondeEsGerente.Take(5))}]");
            }

            var lugaresAgencia = FiltrarLugaresGerenciaPorAlcanceInforme(lugaresDondeEsGerente, filtro.IdsLugares);
            if (DetalleInternacionalTrazas.Habilitada)
                Console.WriteLine($"[NEXSA_TRACE] PorPersona lugaresAgencia count={lugaresAgencia.Count}");

            if (lugaresAgencia.Count > 0)
            {
                var filtroVentasEnLugaresGerencia = new FiltroVentasResumen(
                    filtro.IdCompania,
                    filtro.FechaInicio,
                    filtro.FechaFin,
                    idsVendedores: null,
                    idsLugares: lugaresAgencia,
                    parametros: filtro.Parametros,
                    codigoPerfil: CodigoPerfilComisiona,
                    idsGerentes: null);

                var filasMultiplesVendedores = await _porPlanUseCase
                    .EjecutarAsync(filtroVentasEnLugaresGerencia, cancellationToken)
                    .ConfigureAwait(false);

                detalleVentasLugaresGerencia = FusionarFilasPorPlanEnDetallePorPlanUnico(
                    filasMultiplesVendedores,
                    filtro.Parametros);

                if (DetalleInternacionalTrazas.Habilitada)
                {
                    var n = filasMultiplesVendedores is ICollection<DetalleIncentivosInternacionalPorPlanInfo> c
                        ? c.Count
                        : filasMultiplesVendedores.Count();
                    Console.WriteLine(
                        $"[NEXSA_TRACE] PorPersona tras 2ª PorPlan: filasRaw={n} " +
                        $"itemsFusionados={detalleVentasLugaresGerencia.Count}");
                }
            }
        }
        else
        {
            listaPorPlan = (await _porPlanUseCase
                .EjecutarAsync(filtro, cancellationToken)
                .ConfigureAwait(false)).ToList();
        }

        var referenciasCatalogo = InternacionalMetadatoParametros.ConstruirReferenciasCatalogo(filtro.Parametros);

        var retornoSoloAgenciaGerente = esGerenteConIdUnico
            && listaPorPlan.Count == 0
            && detalleVentasLugaresGerencia.Count > 0;

        if (listaPorPlan.Count == 0 && !retornoSoloAgenciaGerente)
        {
            if (DetalleInternacionalTrazas.Habilitada)
                Console.WriteLine("[NEXSA_TRACE] PorPersona.OUT vacío (sin filas por plan ni solo-agencia)");
            return Array.Empty<DetalleIncentivosInternacionalPorPersonaInfo>();
        }

        IReadOnlyDictionary<Guid, int>? conteoComisionadosPorGerente = null;
        if (string.Equals(filtro.CodigoPerfil, CodigoPerfilGerente, StringComparison.OrdinalIgnoreCase))
        {
            conteoComisionadosPorGerente = await _ventasConsultaPort
                .ContarComisionadosEquipoPorGerenteAsync(filtro, cancellationToken)
                .ConfigureAwait(false);
        }

        if (retornoSoloAgenciaGerente)
        {
            var idG = filtro.IdsGerentes![0];
            int? nVen = null;
            if (conteoComisionadosPorGerente != null
                && conteoComisionadosPorGerente.TryGetValue(idG, out var nComisionados))
            {
                nVen = nComisionados;
            }

            if (DetalleInternacionalTrazas.Habilitada)
                Console.WriteLine("[NEXSA_TRACE] PorPersona.OUT solo-agencia-gerente (sin ventas propias)");

            return new[]
            {
                new DetalleIncentivosInternacionalPorPersonaInfo
                {
                    IdVendedor = idG,
                    DetallePorPlan = Array.Empty<DetallePorPlanItem>(),
                    DetallePorPlanVentasLugaresGerencia = detalleVentasLugaresGerencia,
                    ReferenciasCatalogoInternacional = referenciasCatalogo,
                    TotalPuntosGanados = 0,
                    TotalPuntosDigitalizados = 0,
                    NumeroVendedores = nVen
                }
            };
        }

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
                    DetallePorPlanVentasLugaresGerencia = esGerenteConIdUnico
                        ? detalleVentasLugaresGerencia
                        : Array.Empty<DetallePorPlanItem>(),
                    ReferenciasCatalogoInternacional = referenciasCatalogo,
                    TotalPuntosGanados = totalPuntosGanados,
                    TotalPuntosDigitalizados = totalPuntosDigitalizados,
                    NumeroVendedores = numeroVendedores
                };
            })
            .ToList();

        if (DetalleInternacionalTrazas.Habilitada)
            Console.WriteLine($"[NEXSA_TRACE] PorPersona.OUT personas={agrupado.Count}");

        return agrupado;
        }
        catch (Exception ex)
        {
            if (DetalleInternacionalTrazas.Habilitada)
                Console.WriteLine($"[NEXSA_TRACE] PorPersona.ERROR {ex.GetType().Name}: {ex.Message}\n{ex}");
            throw;
        }
    }

    /// <summary>
    /// Si el informe trae <c>idLugares</c>, restringe los lugares de gerencia a esa intersección; si no, devuelve todos los de gerencia.
    /// </summary>
    private static List<Guid> FiltrarLugaresGerenciaPorAlcanceInforme(
        IReadOnlyList<Guid> lugaresDondeEsGerente,
        IReadOnlyList<Guid>? lugaresInforme)
    {
        if (lugaresInforme is not { Count: > 0 })
            return lugaresDondeEsGerente.Distinct().OrderBy(static x => x).ToList();

        var permitidos = lugaresInforme.Where(static x => x != Guid.Empty).ToHashSet();
        return lugaresDondeEsGerente.Where(permitidos.Contains).Distinct().OrderBy(static x => x).ToList();
    }

    /// <summary>
    /// Une filas de distintos vendedores con la misma clave de plan/grupo/producto en una sola lista al estilo <see cref="DetallePorPlanItem"/>.
    /// </summary>
    private static List<DetallePorPlanItem> FusionarFilasPorPlanEnDetallePorPlanUnico(
        IEnumerable<DetalleIncentivosInternacionalPorPlanInfo> filas,
        IReadOnlyList<ParametroIncentivoFiltro> parametros)
    {
        return filas
            .GroupBy(f => (f.IdPlan, f.IdGrupoProducto, f.IdProducto, f.EsAgregacionPorGrupoProducto))
            .Select(g =>
            {
                var muestra = g.First();
                var nombre = InternacionalMetadatoParametros.ResolverNombreProductoParametrizado(
                    muestra.IdPlan,
                    muestra.IdGrupoProducto,
                    muestra.IdProducto ?? 0,
                    parametros);
                return new DetallePorPlanItem
                {
                    IdPlan = muestra.IdPlan,
                    IdGrupoProducto = muestra.IdGrupoProducto,
                    IdProducto = muestra.IdProducto,
                    EsAgregacionPorGrupoProducto = muestra.EsAgregacionPorGrupoProducto,
                    NombreProductoParametrizado = nombre,
                    VentasMesActualCobradas = g.Sum(x => x.VentasMesActualCobradas),
                    VentasMesesAnterioresCobradas = g.Sum(x => x.VentasMesesAnterioresCobradas),
                    VentasCobradasDigitalizadas = g.Sum(x => x.VentasCobradasDigitalizadas),
                    UpgradesMesActualCobradas = g.Sum(x => x.UpgradesMesActualCobradas),
                    UpgradesMesesAnterioresCobradas = g.Sum(x => x.UpgradesMesesAnterioresCobradas),
                    UpgradesCobradasDigitalizadas = g.Sum(x => x.UpgradesCobradasDigitalizadas),
                    PuntosGanadosVentas = g.Sum(x => x.PuntosGanadosVentas),
                    PuntosGanadosUpgrades = g.Sum(x => x.PuntosGanadosUpgrades),
                    PuntosGanadosPlan = g.Sum(x => x.PuntosGanadosPlan),
                    TotalPuntosDigitalizadosPlan = g.Sum(x => x.TotalPuntosDigitalizadosPlan),
                    HasUpgrade = g.Any(x => x.HasUpgrade)
                };
            })
            .OrderBy(x => x.EsAgregacionPorGrupoProducto ? 1 : 0)
            .ThenBy(x => x.IdPlan)
            .ThenBy(x => x.IdGrupoProducto)
            .ThenBy(x => x.IdProducto ?? 0)
            .ToList();
    }

    /// <summary>
    /// Exige como máximo un vendedor y como máximo un gerente en el filtro (contrato del incentivo por persona).
    /// </summary>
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
