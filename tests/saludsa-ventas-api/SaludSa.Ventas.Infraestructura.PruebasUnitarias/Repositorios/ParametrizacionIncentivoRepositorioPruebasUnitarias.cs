using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;
using SaludSa.Ventas.Core.Incentivo.Dominio.Entidades;
using SaludSa.Ventas.Infraestructura.DbContext;
using SaludSa.Ventas.Infraestructura.Repositorios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="ParametrizacionIncentivoRepositorio"/>.
/// </summary>
public class ParametrizacionIncentivoRepositorioPruebasUnitarias
{
    private static VentasDbContext CrearContextoInMemory()
    {
        var options = new DbContextOptionsBuilder<VentasDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new VentasDbContext(options);
    }

    /// <summary>
    /// Establece XStageCode y XPlan en una Regla (propiedades con private set) para datos de prueba.
    /// </summary>
    private static void EstablecerXStageCodeYXPlan(Regla regla, string? xStageCode, string? xPlan)
    {
        typeof(Regla).GetProperty("XStageCode")?.SetValue(regla, xStageCode);
        typeof(Regla).GetProperty("XPlan")?.SetValue(regla, xPlan);
    }

    [Fact]
    public void Constructor_ConContextoNull_DeberiaLanzarArgumentNullException()
    {
        var logger = Mock.Of<ILoggerPort>();
        Assert.Throws<ArgumentNullException>(() =>
            new ParametrizacionIncentivoRepositorio(null!, logger));
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        using var contexto = CrearContextoInMemory();
        Assert.Throws<ArgumentNullException>(() =>
            new ParametrizacionIncentivoRepositorio(contexto, null!));
    }

    [Fact]
    public async Task ObtenerPorCodigoAsync_ConCodigoVacio_DeberiaRetornarNull()
    {
        using var contexto = CrearContextoInMemory();
        var sut = new ParametrizacionIncentivoRepositorio(contexto, Mock.Of<ILoggerPort>());

        var resultado = await sut.ObtenerPorCodigoAsync("", null, DateOnly.FromDateTime(DateTime.UtcNow));

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerPorCodigoAsync_ConCodigoSoloEspacios_DeberiaRetornarNull()
    {
        using var contexto = CrearContextoInMemory();
        var sut = new ParametrizacionIncentivoRepositorio(contexto, Mock.Of<ILoggerPort>());

        var resultado = await sut.ObtenerPorCodigoAsync("   ", null, DateOnly.FromDateTime(DateTime.UtcNow));

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerPorCodigoAsync_ConCodigoInexistente_DeberiaRetornarNull()
    {
        using var contexto = CrearContextoInMemory();
        var sut = new ParametrizacionIncentivoRepositorio(contexto, Mock.Of<ILoggerPort>());

        var resultado = await sut.ObtenerPorCodigoAsync("NoExiste", Guid.NewGuid(), DateOnly.FromDateTime(DateTime.UtcNow));

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerPorCodigoAsync_ConDatosMinimos_DeberiaRetornarParametrizacionCorrecta()
    {
        var idCompania = Guid.NewGuid();
        var usuario = "test";
        var fechaVigencia = new DateOnly(2025, 6, 15);

        using var contexto = CrearContextoInMemory();

        var incentivo = new Incentivo(idCompania, "ResumenIncentivosTest", usuario, "Desc");
        contexto.Incentivos.Add(incentivo);

        var api = new Api("api/resumen-incentivos", "query", usuario, "idCompania,fechaInicio", "data", "query Resumen { data }");
        contexto.Apis.Add(api);

        var regla = new Regla(usuario, null, "{\"incentivo\":\"number\"}");
        EstablecerXStageCodeYXPlan(regla, "stage1", "plan1");
        contexto.Reglas.Add(regla);

        contexto.SaveChanges();

        var iar = new IncentivoApiRegla(incentivo.IdIncentivo, api.IdApi, regla.IdRegla, usuario);
        contexto.IncentivoApiReglas.Add(iar);
        contexto.SaveChanges();

        var entrada = new ApiReglaEntrada(iar.IdIncentivoApiRegla, "idCompania", "idCompania", usuario);
        contexto.ApiReglaEntradas.Add(entrada);

        var datosParam = new DatosIncentivoParametros(
            "REGLA",
            fechaVigencia,
            "Nivel 0",
            "100",
            "META",
            "int",
            IdCompania: idCompania);
        var param = new IncentivoParametros(datosParam, usuario);
        contexto.IncentivoParametros.Add(param);
        contexto.SaveChanges();

        contexto.IncentivoParametroIncentivos.Add(
            new IncentivoParametroIncentivo(incentivo.IdIncentivo, param.IdIncentivoParametros));
        contexto.SaveChanges();

        var sut = new ParametrizacionIncentivoRepositorio(contexto, Mock.Of<ILoggerPort>());

        var resultado = await sut.ObtenerPorCodigoAsync("ResumenIncentivosTest", idCompania, fechaVigencia);

        Assert.NotNull(resultado);
        Assert.Equal(incentivo.IdIncentivo, resultado.IdIncentivo);
        Assert.Equal("api/resumen-incentivos", resultado.ApiRuta);
        Assert.Equal("query", resultado.ApiTipo);
        Assert.NotNull(resultado.ApiQuery);
        Assert.Equal("stage1", resultado.XStageCode);
        Assert.Equal("plan1", resultado.XPlan);
        Assert.NotNull(resultado.MapeoApiRegla);
        Assert.Single(resultado.MapeoApiRegla);
        Assert.Equal("idCompania", resultado.MapeoApiRegla[0].ParametroApi);
        Assert.Equal("idCompania", resultado.MapeoApiRegla[0].ParametroRegla);
        Assert.NotNull(resultado.Parametros);
        Assert.Single(resultado.Parametros);
        Assert.Equal("META", resultado.Parametros[0].Parametro);
        Assert.Equal("100", resultado.Parametros[0].Valor);
    }

    [Fact]
    public async Task ObtenerPorCodigoAsync_ConIdCompaniaNull_DeberiaEncontrarIncentivoDeCualquierCompania()
    {
        var idCompania = Guid.NewGuid();
        var usuario = "test";
        var fechaVigencia = new DateOnly(2025, 6, 15);

        using var contexto = CrearContextoInMemory();

        var incentivo = new Incentivo(idCompania, "IncentivoSinFiltroCompania", usuario);
        contexto.Incentivos.Add(incentivo);
        var api = new Api("ruta", "query", usuario);
        contexto.Apis.Add(api);
        var regla = new Regla(usuario);
        contexto.Reglas.Add(regla);
        contexto.SaveChanges();

        var iar = new IncentivoApiRegla(incentivo.IdIncentivo, api.IdApi, regla.IdRegla, usuario);
        contexto.IncentivoApiReglas.Add(iar);
        contexto.SaveChanges();

        var sut = new ParametrizacionIncentivoRepositorio(contexto, Mock.Of<ILoggerPort>());

        var resultado = await sut.ObtenerPorCodigoAsync("IncentivoSinFiltroCompania", null, fechaVigencia);

        Assert.NotNull(resultado);
        Assert.Equal(incentivo.IdIncentivo, resultado.IdIncentivo);
    }

    [Fact]
    public async Task ObtenerParametrosPresupuestoMetaPorEjecutivo_ConMetaPuntosGerenteNivel1YTipoPunto_DeberiaIncluirLaFila()
    {
        var idCompania = Guid.NewGuid();
        const string usuario = "test";
        var inicio = new DateOnly(2025, 9, 1);
        var fin = new DateOnly(2025, 12, 31);

        using var contexto = CrearContextoInMemory();
        var datos = new DatosIncentivoParametros(
            IncentivosPorAgenciaParametrizacionConstantes.TipoParametroPunto,
            inicio,
            Valor: "15",
            Parametro: IncentivosPorAgenciaParametrizacionConstantes.ParametroMetaPuntosGerenteNivel1,
            IdCompania: idCompania);
        contexto.IncentivoParametros.Add(new IncentivoParametros(datos, usuario));
        await contexto.SaveChangesAsync();

        var sut = new ParametrizacionIncentivoRepositorio(contexto, Mock.Of<ILoggerPort>());
        var resultado = await sut.ObtenerParametrosPresupuestoMetaPorEjecutivoPorCompaniaYRangoAsync(
            idCompania, inicio, fin, CancellationToken.None);

        Assert.Single(resultado);
        Assert.Equal(IncentivosPorAgenciaParametrizacionConstantes.ParametroMetaPuntosGerenteNivel1, resultado[0].Parametro);
        Assert.Equal("15", resultado[0].Valor);
    }

    [Fact]
    public async Task ObtenerParametrosPresupuestoMetaPorEjecutivo_ConMetaVentasPorEjecutivoYTipoPunto_NoDeberiaIncluirLaFila()
    {
        var idCompania = Guid.NewGuid();
        const string usuario = "test";
        var inicio = new DateOnly(2025, 9, 1);
        var fin = new DateOnly(2025, 12, 31);

        using var contexto = CrearContextoInMemory();
        var datos = new DatosIncentivoParametros(
            IncentivosPorAgenciaParametrizacionConstantes.TipoParametroPunto,
            inicio,
            Valor: "99",
            Parametro: IncentivosPorAgenciaParametrizacionConstantes.ParametroMetaVentasPorEjecutivo,
            IdCompania: idCompania);
        contexto.IncentivoParametros.Add(new IncentivoParametros(datos, usuario));
        await contexto.SaveChangesAsync();

        var sut = new ParametrizacionIncentivoRepositorio(contexto, Mock.Of<ILoggerPort>());
        var resultado = await sut.ObtenerParametrosPresupuestoMetaPorEjecutivoPorCompaniaYRangoAsync(
            idCompania, inicio, fin, CancellationToken.None);

        Assert.Empty(resultado);
    }
}
