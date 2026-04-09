using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso principal de incentivos por puntos. Implementación inicial con datos de ejemplo hasta conectar repositorios y agregación.
/// </summary>
public sealed class ConsultarIncentivosPuntosCasoDeUso : IConsultarIncentivosPuntosCasoDeUso
{
    private static readonly Guid IdVendedorDummy = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid IdLugarDummy = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid IdPerfilDummy = Guid.Parse("33333333-3333-3333-3333-333333333333");

    /// <inheritdoc />
    public Task<RespuestaConsultaRepositorio<IncentivosPuntosResumenMesFilaDto>> ConsultarResumenPorMesAsync(
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        cancellationToken.ThrowIfCancellationRequested();

        var filas = new List<IncentivosPuntosResumenMesFilaDto>
        {
            new()
            {
                Anio = 2026,
                Mes = 4,
                EtiquetaMes = "ABR - 2026",
                IdVendedor = IdVendedorDummy,
                TotalPuntosGanados = 12.5m,
                TotalPuntosDigitalizados = 3m,
                NumeroVendedores = 0
            },
            new()
            {
                Anio = 2026,
                Mes = 5,
                EtiquetaMes = "MAY - 2026",
                IdVendedor = IdVendedorDummy,
                TotalPuntosGanados = 8m,
                TotalPuntosDigitalizados = 2m,
                NumeroVendedores = 0
            }
        };

        return Task.FromResult(AplicarPaginacionSiCorresponde(filas, solicitud));
    }

    /// <inheritdoc />
    public Task<RespuestaConsultaRepositorio<IncentivosPuntosDetalleListadoFilaDto>> ConsultarDetalleListadoAsync(
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        cancellationToken.ThrowIfCancellationRequested();

        var plan = CrearDetallePlanDummy();
        var filas = new List<IncentivosPuntosDetalleListadoFilaDto>
        {
            new()
            {
                IdVendedor = IdVendedorDummy,
                IdPerfil = IdPerfilDummy,
                IdLugaresConcatenados = $"{IdLugarDummy}",
                LugaresConVigenciaZonificacion = new List<IncentivoPuntosLugarVigenciaDto>
                {
                    new()
                    {
                        IdLugar = IdLugarDummy,
                        FechaInicioCambio = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                        FechaFinCambio = null
                    }
                },
                DetallePorPlan = new List<IncentivosPuntosDetallePlanDto> { plan },
                ReferenciasCatalogo = new List<ReferenciasCatalogoPuntosDto>
                {
                    new() { Id = "1", Nombre = "Catálogo demo", TipoParametro = "DEMO" }
                },
                TotalPuntosGanados = plan.PuntosGanadosPlan,
                TotalPuntosDigitalizados = plan.TotalPuntosDigitalizadosPlan,
                NumeroVendedores = 0,
                NombreCompleto = "Usuario demo puntos",
                NumeroIdentificacion = "0000000000",
                NombrePerfil = "Perfil demo",
                NombresLugaresConcatenados = "Agencia demo"
            }
        };

        return Task.FromResult(AplicarPaginacionSiCorresponde(filas, solicitud));
    }

    /// <inheritdoc />
    public Task<RespuestaConsultaRepositorio<IncentivosPuntosDetallePorPersonaDto>> ConsultarDetallePorPersonaAsync(
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        cancellationToken.ThrowIfCancellationRequested();

        var plan = CrearDetallePlanDummy();
        var filas = new List<IncentivosPuntosDetallePorPersonaDto>
        {
            new()
            {
                IdVendedor = IdVendedorDummy,
                DetallePorPlan = new List<IncentivosPuntosDetallePlanDto> { plan },
                ReferenciasCatalogo = new List<ReferenciasCatalogoPuntosDto>
                {
                    new() { Id = "1", Nombre = "Catálogo demo persona", TipoParametro = "DEMO" }
                },
                TotalPuntosGanados = plan.PuntosGanadosPlan,
                TotalPuntosDigitalizados = plan.TotalPuntosDigitalizadosPlan,
                NumeroVendedores = 0,
                NombreCompleto = "Usuario demo persona",
                NumeroIdentificacion = "1111111111",
                NombrePerfil = "Perfil demo"
            }
        };

        return Task.FromResult(AplicarPaginacionSiCorresponde(filas, solicitud));
    }

    private static IncentivosPuntosDetallePlanDto CrearDetallePlanDummy() =>
        new()
        {
            IdPlan = 101,
            IdGrupoProducto = 3,
            IdProducto = 5001,
            EsAgregacionPorGrupoProducto = false,
            NombreProductoParametrizado = "Plan demo",
            VentasNuevasCobradas = 2,
            UpgradesMesActualCobradas = 1,
            UpgradesMesesAnterioresCobradas = 0,
            UpgradesCobradasDigitalizadas = 1,
            PuntosGanadosVentas = 4m,
            PuntosGanadosUpgrades = 1m,
            PuntosGanadosPlan = 5m,
            TotalPuntosDigitalizadosPlan = 1.5m
        };

    private static RespuestaConsultaRepositorio<T> AplicarPaginacionSiCorresponde<T>(
        List<T> filasCompletas,
        ConsultarIncentivosPuntosSolicitudDto solicitud)
    {
        if (solicitud.Pagina is not { } pagina || solicitud.TamanoPagina is not { } tamanoPagina)
        {
            return RespuestaConsultaRepositorio<T>.SinPaginacion(filasCompletas);
        }

        var total = filasCompletas.Count;
        var indiceBaseCero = pagina < 1 ? 0 : pagina - 1;
        var slice = filasCompletas
            .Skip(indiceBaseCero * tamanoPagina)
            .Take(tamanoPagina)
            .ToList();

        return RespuestaConsultaRepositorio<T>.ConPaginacion(slice, total, pagina, tamanoPagina);
    }
}
