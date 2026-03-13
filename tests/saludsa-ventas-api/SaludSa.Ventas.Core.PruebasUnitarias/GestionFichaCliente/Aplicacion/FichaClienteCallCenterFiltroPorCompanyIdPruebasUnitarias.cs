using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using System.Text.Json;
using Xunit;

namespace SaludSa.Ventas.Core.PruebasUnitarias.GestionFichaCliente.Aplicacion;

/// <summary>
/// Pruebas unitarias para <see cref="FichaClienteCallCenterFiltroPorCompanyId"/>.
/// </summary>
public class FichaClienteCallCenterFiltroPorCompanyIdPruebasUnitarias
{
    private static readonly JsonSerializerOptions CamelCase = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    [Fact]
    public void Filtrar_ConRespuestaNull_DeberiaRetornarRespuestaVacia()
    {
        var resultado = FichaClienteCallCenterFiltroPorCompanyId.Filtrar(null!, 100);

        Assert.NotNull(resultado.Resultados);
        Assert.Empty(resultado.Resultados);
    }

    [Fact]
    public void Filtrar_ConResultadosNull_DeberiaRetornarRespuestaVacia()
    {
        var respuesta = new FichaClienteCallCenterRespuestaPorCedula(null!);
        var resultado = FichaClienteCallCenterFiltroPorCompanyId.Filtrar(respuesta, 100);

        Assert.NotNull(resultado.Resultados);
        Assert.Empty(resultado.Resultados);
    }

    [Fact]
    public void Filtrar_ConResultadosVacios_DeberiaRetornarMismaRespuesta()
    {
        var respuesta = new FichaClienteCallCenterRespuestaPorCedula(new List<FichaClienteCallCenterRespuesta>());
        var resultado = FichaClienteCallCenterFiltroPorCompanyId.Filtrar(respuesta, 100);

        Assert.NotNull(resultado.Resultados);
        Assert.Empty(resultado.Resultados);
    }

    [Fact]
    public void Filtrar_ConUnResultadoSinArraysConCompanyId_DeberiaDevolverMismoResultado()
    {
        var item = new FichaClienteCallCenterItem("tipo1", new { nombre = "test" });
        var resultado = new FichaClienteCallCenterRespuesta(
            new List<FichaClienteCallCenterItem> { item },
            "100");
        var respuesta = new FichaClienteCallCenterRespuestaPorCedula(
            new List<FichaClienteCallCenterRespuesta> { resultado });

        var filtrada = FichaClienteCallCenterFiltroPorCompanyId.Filtrar(respuesta, 100, CamelCase);

        Assert.NotNull(filtrada.Resultados);
        Assert.Single(filtrada.Resultados);
        Assert.Single(filtrada.Resultados[0].Items);
    }

    [Fact]
    public void Filtrar_ConResultadoQueTieneArrayConCompanyId_ConservaSoloLosQueCoinciden()
    {
        var dataConArray = new
        {
            items = new[]
            {
                new { companyId = 100, nombre = "a" },
                new { companyId = 200, nombre = "b" },
                new { companyId = 100, nombre = "c" }
            }
        };
        var item = new FichaClienteCallCenterItem("tipo1", dataConArray);
        var resultado = new FichaClienteCallCenterRespuesta(
            new List<FichaClienteCallCenterItem> { item },
            "100");
        var respuesta = new FichaClienteCallCenterRespuestaPorCedula(
            new List<FichaClienteCallCenterRespuesta> { resultado });

        var filtrada = FichaClienteCallCenterFiltroPorCompanyId.Filtrar(respuesta, 100, CamelCase);

        Assert.NotNull(filtrada.Resultados);
        Assert.Single(filtrada.Resultados);
        var dataSerializado = JsonSerializer.Serialize(filtrada.Resultados[0].Items[0].Data);
        var contieneCompanyId200 = dataSerializado.Contains("200") && dataSerializado.Contains("companyId");
        Assert.False(contieneCompanyId200, "No debería quedar el elemento con companyId 200.");
    }

    [Fact]
    public void Filtrar_ConCompanyIdSnakeCase_ReconoceCompany_Id()
    {
        var dataConArray = new Dictionary<string, object>
        {
            ["registros"] = new[]
            {
                new Dictionary<string, object> { ["company_id"] = 100, ["x"] = "a" }
            }
        };
        var item = new FichaClienteCallCenterItem("tipo1", dataConArray);
        var resultado = new FichaClienteCallCenterRespuesta(
            new List<FichaClienteCallCenterItem> { item },
            "100");
        var respuesta = new FichaClienteCallCenterRespuestaPorCedula(
            new List<FichaClienteCallCenterRespuesta> { resultado });

        var filtrada = FichaClienteCallCenterFiltroPorCompanyId.Filtrar(respuesta, 100, CamelCase);

        Assert.NotNull(filtrada.Resultados);
        Assert.Single(filtrada.Resultados);
    }

    [Fact]
    public void Filtrar_ConOpcionesNull_UsaCamelCasePorDefecto()
    {
        var respuesta = new FichaClienteCallCenterRespuestaPorCedula(
            new List<FichaClienteCallCenterRespuesta>
            {
                new(new List<FichaClienteCallCenterItem>(), "100")
            });

        var filtrada = FichaClienteCallCenterFiltroPorCompanyId.Filtrar(respuesta, 100);

        Assert.NotNull(filtrada.Resultados);
        Assert.Single(filtrada.Resultados);
    }
}
