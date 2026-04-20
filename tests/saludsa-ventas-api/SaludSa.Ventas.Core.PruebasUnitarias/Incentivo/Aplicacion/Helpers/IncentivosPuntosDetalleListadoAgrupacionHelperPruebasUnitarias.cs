using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Pruebas para <see cref="IncentivosPuntosDetalleListadoAgrupacionHelper"/>.
/// </summary>
public sealed class IncentivosPuntosDetalleListadoAgrupacionHelperPruebasUnitarias
{
    [Fact]
    public void AgruparPorIdVendedorPreservandoOrden_MismoVendedorDosFilas_SumaTotalesYUneListas()
    {
        var idV = Guid.Parse("00000000-0000-0000-0000-0000000000aa");
        var idLugar = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var p1 = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var p2 = Guid.Parse("33333333-3333-3333-3333-333333333333");

        var filas = new List<IncentivosPuntosDetalleListadoFilaDto>
        {
            new()
            {
                IdVendedor = idV,
                IdPerfil = p1,
                IdLugaresConcatenados = "11111111-1111-1111-1111-111111111111",
                NombrePerfil = "A",
                NombresLugaresConcatenados = "L1",
                TotalPuntosGanados = 3,
                TotalPuntosDigitalizados = 1,
                TotalPuntosReglaMotor = 2,
                NumeroVendedores = 1,
                Comision = 10,
                LugaresConVigenciaZonificacion = new List<IncentivoPuntosLugarVigenciaDto>
                {
                    new() { IdLugar = idLugar, NombreLugar = "N1" }
                },
                DetallePorPlan = new List<IncentivosPuntosDetallePlanDto> { new() { IdPlan = 1, PuntosGanadosPlan = 3 } },
                ReferenciasCatalogo = new List<ReferenciasCatalogoPuntosDto>
                {
                    new() { Id = "r1", Nombre = "Ref1", TipoParametro = "T" }
                }
            },
            new()
            {
                IdVendedor = idV,
                IdPerfil = p2,
                IdLugaresConcatenados = "11111111-1111-1111-1111-111111111111, 44444444-4444-4444-4444-444444444444",
                NombrePerfil = "B",
                NombresLugaresConcatenados = "L2",
                TotalPuntosGanados = 5,
                TotalPuntosDigitalizados = 2,
                TotalPuntosReglaMotor = 1,
                NumeroVendedores = 2,
                Comision = 7,
                LugaresConVigenciaZonificacion = new List<IncentivoPuntosLugarVigenciaDto>
                {
                    new() { IdLugar = Guid.Parse("55555555-5555-5555-5555-555555555555"), NombreLugar = "N2" }
                },
                DetallePorPlan = new List<IncentivosPuntosDetallePlanDto> { new() { IdPlan = 2, PuntosGanadosPlan = 5 } },
                ReferenciasCatalogo = new List<ReferenciasCatalogoPuntosDto>
                {
                    new() { Id = "r2", Nombre = "Ignorado", TipoParametro = "X" }
                }
            }
        };

        var resultado = IncentivosPuntosDetalleListadoAgrupacionHelper.AgruparPorIdVendedorPreservandoOrden(filas);

        Assert.Single(resultado);
        var u = resultado[0];
        Assert.Equal(idV, u.IdVendedor);
        Assert.Null(u.IdPerfil);
        Assert.Equal($"{p1:D}, {p2:D}", u.IdsPerfilConcatenados);
        Assert.Equal(8, u.TotalPuntosGanados);
        Assert.Equal(3, u.TotalPuntosDigitalizados);
        Assert.Equal(3, u.TotalPuntosReglaMotor);
        Assert.Equal(3, u.NumeroVendedores);
        Assert.Equal(17, u.Comision);
        Assert.Contains("44444444-4444-4444-4444-444444444444", u.IdLugaresConcatenados, StringComparison.Ordinal);
        Assert.Contains("A", u.NombrePerfil, StringComparison.Ordinal);
        Assert.Contains("B", u.NombrePerfil, StringComparison.Ordinal);
        Assert.Equal(2, u.LugaresConVigenciaZonificacion.Count);
        Assert.Equal(2, u.DetallePorPlan.Count);
        Assert.Single(u.ReferenciasCatalogo);
        Assert.Equal("r1", u.ReferenciasCatalogo[0].Id);
    }

    [Fact]
    public void AgruparPorIdVendedorPreservandoOrden_DosVendedores_OrdenPrimeraAparicion()
    {
        var idA = Guid.Parse("00000000-0000-0000-0000-000000000001");
        var idB = Guid.Parse("00000000-0000-0000-0000-000000000002");
        var filas = new List<IncentivosPuntosDetalleListadoFilaDto>
        {
            new() { IdVendedor = idB },
            new() { IdVendedor = idA },
            new() { IdVendedor = idB }
        };

        var resultado = IncentivosPuntosDetalleListadoAgrupacionHelper.AgruparPorIdVendedorPreservandoOrden(filas);

        Assert.Equal(2, resultado.Count);
        Assert.Equal(idB, resultado[0].IdVendedor);
        Assert.Equal(idA, resultado[1].IdVendedor);
    }

    [Fact]
    public void AgruparPorIdVendedorPreservandoOrden_MismoIdParametroAgrupacionEnPlanes_SumaContadoresYDejaMetadatosDeLaPrimera()
    {
        var idV = Guid.Parse("00000000-0000-0000-0000-0000000000bb");
        var idAgr = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

        var filas = new List<IncentivosPuntosDetalleListadoFilaDto>
        {
            new()
            {
                IdVendedor = idV,
                DetallePorPlan = new List<IncentivosPuntosDetallePlanDto>
                {
                    new()
                    {
                        IdPlan = 10,
                        IdGrupoProducto = 2,
                        IdProducto = 3,
                        EsAgregacionPorGrupoProducto = false,
                        IdParametroAgrupacion = idAgr,
                        NombreProductoParametrizado = "NombreA",
                        VentasNuevasCobradas = 1,
                        UpgradesMesActualCobradas = 0,
                        UpgradesMesesAnterioresCobradas = 1,
                        UpgradesCobradasDigitalizadas = 0,
                        VentasCobradasMesesAnteriores = 0,
                        VentasCobradasDigitalizadas = 1,
                        PuntosGanadosVentas = 2,
                        PuntosGanadosUpgrades = 0,
                        PuntosGanadosPlan = 2,
                        TotalPuntosDigitalizadosPlan = 1
                    }
                }
            },
            new()
            {
                IdVendedor = idV,
                DetallePorPlan = new List<IncentivosPuntosDetallePlanDto>
                {
                    new()
                    {
                        IdPlan = 99,
                        IdGrupoProducto = 9,
                        IdProducto = 9,
                        EsAgregacionPorGrupoProducto = true,
                        IdParametroAgrupacion = idAgr,
                        NombreProductoParametrizado = "Ignorado",
                        VentasNuevasCobradas = 2,
                        UpgradesMesActualCobradas = 1,
                        UpgradesMesesAnterioresCobradas = 0,
                        UpgradesCobradasDigitalizadas = 1,
                        VentasCobradasMesesAnteriores = 2,
                        VentasCobradasDigitalizadas = 0,
                        PuntosGanadosVentas = 3,
                        PuntosGanadosUpgrades = 1,
                        PuntosGanadosPlan = 4,
                        TotalPuntosDigitalizadosPlan = 2
                    }
                }
            }
        };

        var resultado = IncentivosPuntosDetalleListadoAgrupacionHelper.AgruparPorIdVendedorPreservandoOrden(filas);

        Assert.Single(resultado);
        var planes = resultado[0].DetallePorPlan;
        Assert.Single(planes);
        var p = planes[0];
        Assert.Equal(idAgr, p.IdParametroAgrupacion);
        Assert.Equal(10, p.IdPlan);
        Assert.Equal(2, p.IdGrupoProducto);
        Assert.Equal(3, p.IdProducto);
        Assert.False(p.EsAgregacionPorGrupoProducto);
        Assert.Equal("NombreA", p.NombreProductoParametrizado);
        Assert.Equal(3, p.VentasNuevasCobradas);
        Assert.Equal(1, p.UpgradesMesActualCobradas);
        Assert.Equal(1, p.UpgradesMesesAnterioresCobradas);
        Assert.Equal(1, p.UpgradesCobradasDigitalizadas);
        Assert.Equal(2, p.VentasCobradasMesesAnteriores);
        Assert.Equal(1, p.VentasCobradasDigitalizadas);
        Assert.Equal(5, p.PuntosGanadosVentas);
        Assert.Equal(1, p.PuntosGanadosUpgrades);
        Assert.Equal(6, p.PuntosGanadosPlan);
        Assert.Equal(3, p.TotalPuntosDigitalizadosPlan);
    }

    [Fact]
    public void AgruparPorIdVendedorPreservandoOrden_FusionaDetallePorAgenciaPorMismoParametroAgrupacion()
    {
        var idV = Guid.Parse("00000000-0000-0000-0000-0000000000cc");
        var idAgr = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

        var filas = new List<IncentivosPuntosDetalleListadoFilaDto>
        {
            new()
            {
                IdVendedor = idV,
                TotalPuntosGanados = 4,
                DetallePorAgencia =
                [
                    new IncentivosPuntosDetallePlanDto
                    {
                        IdParametroAgrupacion = idAgr,
                        VentasNuevasCobradas = 1,
                        PuntosGanadosPlan = 4
                    }
                ]
            },
            new()
            {
                IdVendedor = idV,
                TotalPuntosGanados = 6,
                DetallePorAgencia =
                [
                    new IncentivosPuntosDetallePlanDto
                    {
                        IdParametroAgrupacion = idAgr,
                        VentasNuevasCobradas = 3,
                        PuntosGanadosPlan = 6
                    }
                ]
            }
        };

        var resultado = IncentivosPuntosDetalleListadoAgrupacionHelper.AgruparPorIdVendedorPreservandoOrden(filas);

        Assert.Single(resultado);
        Assert.Single(resultado[0].DetallePorAgencia);
        Assert.Equal(idAgr, resultado[0].DetallePorAgencia[0].IdParametroAgrupacion);
        Assert.Equal(4, resultado[0].DetallePorAgencia[0].VentasNuevasCobradas);
        Assert.Equal(10, resultado[0].DetallePorAgencia[0].PuntosGanadosPlan);
        Assert.Equal(10, resultado[0].TotalPuntosGanados);
    }

}
