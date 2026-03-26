using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Helpers;
using Reportes.Infraestructura.Repositorios;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="TotalRepositorioProyeccionHelper"/>.
/// </summary>
public class TotalRepositorioProyeccionHelperPruebasUnitarias
{
    #region ProyectarJoinResultADatosMaterializados

    [Fact]
    public void ProyectarJoinResultADatosMaterializados_ConDatosCompletos_DeberiaProyectarCorrectamente()
    {
        var joinResult = CrearJoinResultCompleto();

        var resultado = TotalRepositorioProyeccionHelper.ProyectarJoinResultADatosMaterializados(joinResult);

        Assert.NotNull(resultado);
        Assert.Equal("CED", resultado.TipoIdentificacion);
        Assert.Equal("1234567890", resultado.Identificacion);
        Assert.Equal("Juan Pérez", resultado.NombresApellidos);
        // NacionalidadTitular is converted to string using ToString(), so 1 becomes "1"
        Assert.Equal("1", resultado.Nacionalidad);
        Assert.Equal("CERT001", resultado.NumeroCertificado);
        Assert.Equal(10L, resultado.CuotasCobradas);
        Assert.Equal(2L, resultado.CuotasDevueltas);
        Assert.Equal(new DateTime(2024, 1, 15), resultado.FechaRealPrimerPago);
        Assert.Equal(new DateTime(2024, 2, 15), resultado.FechaRealUltimoPago);
        Assert.Equal(5L, resultado.Citas);
        Assert.Equal(1L, resultado.Quejas);
        Assert.Equal("9876543210", resultado.CedulaTitularPagador);
        Assert.Equal("María García", resultado.TitularPagador);
        Assert.Equal("Producto Test", resultado.Producto);
        Assert.Equal("Plan Test", resultado.PlanProducto);
        Assert.Equal(1000.50m, resultado.ValoresDevueltos);
        Assert.Equal(new DateTime(2024, 3, 1), resultado.UltimaFechaDevolucion);
    }

    [Fact]
    public void ProyectarJoinResultADatosMaterializados_ConPagosNull_DeberiaUsarValoresPorDefecto()
    {
        var joinResult = CrearJoinResultCompleto();
        joinResult.pag = null;

        var resultado = TotalRepositorioProyeccionHelper.ProyectarJoinResultADatosMaterializados(joinResult);

        Assert.Equal(0L, resultado.CuotasCobradas);
        Assert.Equal(0L, resultado.CuotasDevueltas);
        Assert.Null(resultado.FechaRealPrimerPago);
        Assert.Null(resultado.FechaRealUltimoPago);
    }

    [Fact]
    public void ProyectarJoinResultADatosMaterializados_ConServiciosNull_DeberiaUsarValoresPorDefecto()
    {
        var joinResult = CrearJoinResultCompleto();
        joinResult.serv = null;

        var resultado = TotalRepositorioProyeccionHelper.ProyectarJoinResultADatosMaterializados(joinResult);

        Assert.Equal(0L, resultado.Citas);
        Assert.Equal(0L, resultado.Quejas);
    }

    [Fact]
    public void ProyectarJoinResultADatosMaterializados_ConDevolucionesNull_DeberiaRetornarNullParaCamposDevolucion()
    {
        var joinResult = CrearJoinResultCompleto();
        joinResult.dev = null;

        var resultado = TotalRepositorioProyeccionHelper.ProyectarJoinResultADatosMaterializados(joinResult);

        Assert.Null(resultado.ValoresDevueltos);
        Assert.Null(resultado.UltimaFechaDevolucion);
    }

    [Fact]
    public void ProyectarJoinResultADatosMaterializados_ConNacionalidadNull_DeberiaRetornarNull()
    {
        var joinResult = CrearJoinResultCompleto();
        joinResult.hechos.NacionalidadTitular = null;
        joinResult.hechos.NacionalidadNombre = null;

        var resultado = TotalRepositorioProyeccionHelper.ProyectarJoinResultADatosMaterializados(joinResult);

        Assert.Null(resultado.Nacionalidad);
    }

    [Fact]
    public void ProyectarJoinResultADatosMaterializados_ConNacionalidadNombre_DeberiaPriorizarNombreSobreCodigo()
    {
        var joinResult = CrearJoinResultCompleto();
        joinResult.hechos.NacionalidadNombre = "ECUADOR";
        joinResult.hechos.NacionalidadTitular = 593;

        var resultado = TotalRepositorioProyeccionHelper.ProyectarJoinResultADatosMaterializados(joinResult);

        Assert.Equal("ECUADOR", resultado.Nacionalidad);
    }

    [Fact]
    public void ProyectarJoinResultADatosMaterializados_ConNacionalidadNombreNull_DeberiaUsarNacionalidadTitularComoFallback()
    {
        var joinResult = CrearJoinResultCompleto();
        joinResult.hechos.NacionalidadNombre = null;
        joinResult.hechos.NacionalidadTitular = 593;

        var resultado = TotalRepositorioProyeccionHelper.ProyectarJoinResultADatosMaterializados(joinResult);

        Assert.Equal("593", resultado.Nacionalidad);
    }

    [Fact]
    public void ProyectarJoinResultADatosMaterializados_ConFormaPagoNull_DeberiaRetornarStringVacio()
    {
        var joinResult = CrearJoinResultCompleto();
        joinResult.hechos.FormaPago = null;

        var resultado = TotalRepositorioProyeccionHelper.ProyectarJoinResultADatosMaterializados(joinResult);

        Assert.Equal(string.Empty, resultado.FormaPago);
    }

    [Fact]
    public void ProyectarJoinResultADatosMaterializados_ConIdGrupoProducto_DeberiaConvertirShortAInt()
    {
        var joinResult = CrearJoinResultCompleto();
        joinResult.hechos.IdGrupoProducto = 5;

        var resultado = TotalRepositorioProyeccionHelper.ProyectarJoinResultADatosMaterializados(joinResult);

        Assert.Equal(5, resultado.IdGrupoProducto);
    }

    [Fact]
    public void ProyectarJoinResultADatosMaterializados_ConIdGrupoProductoNull_DeberiaRetornarNull()
    {
        var joinResult = CrearJoinResultCompleto();
        joinResult.hechos.IdGrupoProducto = null;

        var resultado = TotalRepositorioProyeccionHelper.ProyectarJoinResultADatosMaterializados(joinResult);

        Assert.Null(resultado.IdGrupoProducto);
    }

    #endregion

    #region ConvertirDatosConJsonADtos

    [Fact]
    public void ConvertirDatosConJsonADtos_ConListaVacia_DeberiaRetornarListaVacia()
    {
        var datos = new List<TotalRepositorioProyeccionHelper.DatosMaterializados>();

        var resultado = TotalRepositorioProyeccionHelper.ConvertirDatosConJsonADtos(datos);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public void ConvertirDatosConJsonADtos_ConDatosValidos_DeberiaConvertirADtos()
    {
        var datos = new List<TotalRepositorioProyeccionHelper.DatosMaterializados>
        {
            CrearDatosMaterializadosCompletos(),
            CrearDatosMaterializadosMinimos()
        };

        var resultado = TotalRepositorioProyeccionHelper.ConvertirDatosConJsonADtos(datos);

        Assert.NotNull(resultado);
        Assert.Equal(2, resultado.Count);
        Assert.All(resultado, dto => Assert.NotNull(dto));
    }

    [Fact]
    public void ConvertirDatosConJsonADtos_ConFechasNull_DeberiaFormatearComoNull()
    {
        var datos = new List<TotalRepositorioProyeccionHelper.DatosMaterializados>
        {
            new()
            {
                FechaRealPrimerPago = null,
                FechaRealUltimoPago = null,
                FechaActivacionPlan = null,
                UltimaFechaDevolucion = null
            }
        };

        var resultado = TotalRepositorioProyeccionHelper.ConvertirDatosConJsonADtos(datos);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Null(resultado[0].FechaRealPrimerPago);
        Assert.Null(resultado[0].FechaRealUltimoPago);
        Assert.Null(resultado[0].FechaActivacionPlan);
        Assert.Null(resultado[0].UltimaFechaDevolucion);
    }

    [Fact]
    public void ConvertirDatosConJsonADtos_ConFechasValidas_DeberiaFormatearCorrectamente()
    {
        var fecha = new DateTime(2024, 3, 15);
        var datos = new List<TotalRepositorioProyeccionHelper.DatosMaterializados>
        {
            new()
            {
                FechaRealPrimerPago = fecha,
                FechaRealUltimoPago = fecha,
                FechaActivacionPlan = fecha,
                UltimaFechaDevolucion = fecha
            }
        };

        var resultado = TotalRepositorioProyeccionHelper.ConvertirDatosConJsonADtos(datos);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.NotNull(resultado[0].FechaRealPrimerPago);
        Assert.NotNull(resultado[0].FechaRealUltimoPago);
        Assert.NotNull(resultado[0].FechaActivacionPlan);
        Assert.NotNull(resultado[0].UltimaFechaDevolucion);
    }

    [Fact]
    public void ConvertirDatosConJsonADtos_ConDescripcionJson_DeberiaParsearCamposDinamicos()
    {
        var datos = new List<TotalRepositorioProyeccionHelper.DatosMaterializados>
        {
            new()
            {
                DescripcionJson = "{\"campo1\":\"valor1\",\"campo2\":\"valor2\"}"
            }
        };

        var resultado = TotalRepositorioProyeccionHelper.ConvertirDatosConJsonADtos(datos);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.NotNull(resultado[0].CamposDinamicos);
    }

    [Fact]
    public void ConvertirDatosConJsonADtos_ConDescripcionJsonNull_DeberiaManejarGracefully()
    {
        var datos = new List<TotalRepositorioProyeccionHelper.DatosMaterializados>
        {
            new()
            {
                DescripcionJson = null
            }
        };

        var resultado = TotalRepositorioProyeccionHelper.ConvertirDatosConJsonADtos(datos);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
    }

    #endregion

    #region Helpers

    private static TotalRepositorio.JoinResult CrearJoinResultCompleto()
    {
        return new TotalRepositorio.JoinResult
        {
            hechos = new TotalRepositorio.HechoContratoProyectado
            {
                TipoIdentificacion = "CED",
                IdentificacionTitular = "1234567890",
                NombreTitular = "Juan Pérez",
                NacionalidadTitular = 1, // EC
                NumeroCertificado = "CERT001",
                FormaPago = "Mensual",
                IdSucursal = 1,
                Sucursal = "Sucursal Test",
                IdentificacionVendedor = "1111111111",
                NombreVendedor = "Vendedor Test",
                CargoVendedor = "Asesor",
                IdentificacionContratante = "9876543210",
                NombreContratante = "María García",
                Producto = "Producto Test",
                Plan = "Plan Test",
                FechaActivacionPlan = new DateTime(2024, 1, 1),
                IdGrupoProducto = 10,
                GrupoProducto = "Grupo Test",
                Sponsor = "Sponsor Test",
                CmpFechaVenta = new DateTime(2024, 1, 1),
                IdSponsor = 1,
                IdProducto = 100,
                IdPlan = 200,
                IdVendedor = 50,
                FechaCoberturaDesde = new DateTime(2024, 1, 1),
                FechaCoberturaHasta = new DateTime(2024, 12, 31),
                Estado = "Activo",
                FechaCancelacion = null,
                MotivoCancelacion = null,
                TipoVenta = "Nueva",
                FechaDigitalizacion = new DateTime(2024, 1, 2),
                DescripcionJson = "{\"test\":\"value\"}"
            },
            pag = new MetricaPago
            {
                CuotasCobradas = 10,
                CuotasDevueltas = 2,
                FechaRealPrimerPago = new DateTime(2024, 1, 15),
                FechaRealUltimoPago = new DateTime(2024, 2, 15)
            },
            serv = new MetricaServicio
            {
                Citas = 5,
                Quejas = 1
            },
            dev = new MetricaDevolucion
            {
                ValoresDevueltos = 1000.50m,
                UltimaFechaDevolucion = new DateTime(2024, 3, 1)
            }
        };
    }

    private static TotalRepositorioProyeccionHelper.DatosMaterializados CrearDatosMaterializadosCompletos()
    {
        return new TotalRepositorioProyeccionHelper.DatosMaterializados
        {
            TipoIdentificacion = "CED",
            Identificacion = "1234567890",
            NombresApellidos = "Juan Pérez",
            NumeroCertificado = "CERT001",
            Nacionalidad = "EC",
            FormaPago = "Mensual",
            IdSucursal = 1,
            Sucursal = "Sucursal Test",
            CedulaEjecutivo = "1111111111",
            EjecutivoSponsor = "Vendedor Test",
            CargoEjecutivo = "Asesor",
            CuotasCobradas = 10,
            CuotasDevueltas = 2,
            FechaCoberturaDesde = new DateTime(2024, 1, 1),
            FechaRealPrimerPago = new DateTime(2024, 1, 15),
            FechaRealUltimoPago = new DateTime(2024, 2, 15),
            Estado = "Activo",
            Citas = 5,
            Quejas = 1,
            FechaCoberturaHasta = new DateTime(2024, 12, 31),
            FechaCancelacion = null,
            MotivoCancelacion = null,
            TipoVenta = "Nueva",
            CedulaTitularPagador = "9876543210",
            TitularPagador = "María García",
            Producto = "Producto Test",
            PlanProducto = "Plan Test",
            FechaActivacionPlan = new DateTime(2024, 1, 1),
            IdGrupoProducto = 10,
            CmpNombreGrupoProducto = "Grupo Test",
            Sponsor = "Sponsor Test",
            CmpFechaVenta = new DateTime(2024, 1, 1),
            IdSponsor = 1,
            IdProducto = 100,
            IdPlanProducto = 200,
            IdVendedor = 50,
            FechaDigitalizacion = new DateTime(2024, 1, 2),
            ValoresDevueltos = 1000.50m,
            UltimaFechaDevolucion = new DateTime(2024, 3, 1),
            DescripcionJson = "{\"test\":\"value\"}"
        };
    }

    private static TotalRepositorioProyeccionHelper.DatosMaterializados CrearDatosMaterializadosMinimos()
    {
        return new TotalRepositorioProyeccionHelper.DatosMaterializados
        {
            TipoIdentificacion = "PAS",
            Identificacion = "9999999999",
            NombresApellidos = "Test User"
        };
    }

    #endregion
}
