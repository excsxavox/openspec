using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Infraestructura.Incentivos;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Incentivos;

/// <summary>
/// Pruebas unitarias para <see cref="ConstruirVariablesGraphQL"/>.
/// </summary>
public class ConstruirVariablesGraphQLPruebasUnitarias
{
    private readonly ConstruirVariablesGraphQL _sut = new(Mock.Of<ILoggerPort>());

    [Fact]
    public void ConstruirVariables_ConContextoNull_DeberiaRetornarDiccionarioVacio()
    {
        var resultado = _sut.ConstruirVariables("idCompania,fechaInicio", null!);
        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public void ConstruirVariables_ConParametrosEntradaVaciosYContextoConClaves_DeberiaRetornarVacio()
    {
        var contexto = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["idCompania"] = Guid.NewGuid().ToString(),
            ["fechaInicio"] = DateTime.UtcNow
        };
        var resultado = _sut.ConstruirVariables("", contexto);
        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public void ConstruirVariables_ConNombresEnParametrosEntradaYValoresEnContexto_DeberiaMapearCorrectamente()
    {
        var idCompania = Guid.NewGuid().ToString();
        var fechaInicio = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var contexto = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["idCompania"] = idCompania,
            ["fechaInicio"] = fechaInicio,
            ["fechaFin"] = new DateTime(2025, 1, 31, 23, 59, 59, DateTimeKind.Utc)
        };
        var resultado = _sut.ConstruirVariables("idCompania, fechaInicio, fechaFin", contexto);

        Assert.NotNull(resultado);
        Assert.Equal(3, resultado.Count);
        Assert.Equal(idCompania, resultado["idCompania"]);
        Assert.Equal(fechaInicio, resultado["fechaInicio"]);
        Assert.NotNull(resultado["fechaFin"]);
    }

    [Fact]
    public void ConstruirVariables_ConClavesEnContextoInsensiblesAMayusculas_DeberiaEncontrarValores()
    {
        var contexto = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["IDCOMPANIA"] = "guid-123",
            ["Fechainicio"] = DateTime.UtcNow
        };
        var resultado = _sut.ConstruirVariables("idCompania,fechaInicio", contexto);

        Assert.Equal(2, resultado.Count);
        Assert.Equal("guid-123", resultado["idCompania"]);
        Assert.NotNull(resultado["fechaInicio"]);
    }

    [Fact]
    public void ConstruirVariables_ConVariableParametrosYListaEnContexto_DeberiaFormatearEnCamelCase()
    {
        var parametros = new List<Dictionary<string, object?>>
        {
            new(StringComparer.OrdinalIgnoreCase) { ["Valor"] = "100", ["Parametro"] = "META", ["TipoParametro"] = "int" }
        };
        var contexto = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["Parametros"] = parametros,
            ["idCompania"] = Guid.NewGuid().ToString()
        };
        var resultado = _sut.ConstruirVariables("parametros,idCompania", contexto);

        Assert.NotNull(resultado);
        Assert.True(resultado.ContainsKey("parametros"));
        Assert.True(resultado.ContainsKey("idCompania"));
        var listaParametros = resultado["parametros"] as IList<Dictionary<string, object?>>;
        Assert.NotNull(listaParametros);
        Assert.Single(listaParametros);
        Assert.True(listaParametros[0].ContainsKey("valor"));
        Assert.Equal("100", listaParametros[0]["valor"]?.ToString());
        Assert.True(listaParametros[0].ContainsKey("parametro"));
        Assert.Equal("META", listaParametros[0]["parametro"]?.ToString());
    }

    [Fact]
    public void ConstruirVariables_ConParametrosNoListaEnContexto_DeberiaRetornarListaVaciaParaParametros()
    {
        var contexto = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["parametros"] = "no-es-lista",
            ["idCompania"] = Guid.NewGuid().ToString()
        };
        var resultado = _sut.ConstruirVariables("parametros,idCompania", contexto);

        Assert.NotNull(resultado);
        Assert.True(resultado.ContainsKey("parametros"));
        var lista = resultado["parametros"] as IList<Dictionary<string, object?>>;
        Assert.NotNull(lista);
        Assert.Empty(lista);
    }
}
