using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Compartido.PruebasUnitarias.Dominio.Resultados;

/// <summary>
/// Pruebas unitarias para <see cref="Resultado"/> y <see cref="Resultado{T}"/>.
/// </summary>
public class ResultadoPruebasUnitarias
{
    #region Resultado - Exito

    [Fact]
    public void Resultado_Exito_DeberiaCrearResultadoExitoso()
    {
        // Act
        var resultado = Resultado.Exito();

        // Assert
        Assert.NotNull(resultado);
        Assert.True(resultado.EsExitoso);
        Assert.False(resultado.EsFallido);
        Assert.Empty(resultado.Error);
        Assert.Empty(resultado.Errores);
    }

    #endregion

    #region Resultado - Fallo

    [Fact]
    public void Resultado_FalloConMensaje_DeberiaCrearResultadoFallido()
    {
        // Arrange
        const string mensajeError = "Error de validación";

        // Act
        var resultado = Resultado.Fallo(mensajeError);

        // Assert
        Assert.NotNull(resultado);
        Assert.False(resultado.EsExitoso);
        Assert.True(resultado.EsFallido);
        Assert.Equal(mensajeError, resultado.Error);
        Assert.Single(resultado.Errores);
        Assert.Equal(mensajeError, resultado.Errores[0]);
    }

    [Fact]
    public void Resultado_FalloConListaErrores_DeberiaCrearResultadoFallido()
    {
        // Arrange
        var errores = new List<string> { "Error 1", "Error 2", "Error 3" };

        // Act
        var resultado = Resultado.Fallo(errores);

        // Assert
        Assert.NotNull(resultado);
        Assert.False(resultado.EsExitoso);
        Assert.True(resultado.EsFallido);
        Assert.Equal(3, resultado.Errores.Count);
        Assert.Contains("Error 1", resultado.Error);
        Assert.Contains("Error 2", resultado.Error);
        Assert.Contains("Error 3", resultado.Error);
    }

    [Fact]
    public void Resultado_FalloConListaErroresNull_DeberiaCrearResultadoConListaVacia()
    {
        // Arrange
        List<string>? errores = null;

        // Act
        var resultado = Resultado.Fallo(errores!);

        // Assert
        Assert.NotNull(resultado);
        Assert.False(resultado.EsExitoso);
        Assert.True(resultado.EsFallido);
        Assert.NotNull(resultado.Errores);
        Assert.Empty(resultado.Errores);
    }

    [Fact]
    public void Resultado_EsFallido_DeberiaSerInversoDeEsExitoso()
    {
        // Arrange & Act
        var resultadoExitoso = Resultado.Exito();
        var resultadoFallido = Resultado.Fallo("Error");

        // Assert
        Assert.True(resultadoExitoso.EsExitoso);
        Assert.False(resultadoExitoso.EsFallido);
        Assert.False(resultadoFallido.EsExitoso);
        Assert.True(resultadoFallido.EsFallido);
    }

    #endregion

    #region Resultado<T> - Exito

    [Fact]
    public void ResultadoT_ExitoConValor_DeberiaCrearResultadoConValor()
    {
        // Arrange
        const int valorEsperado = 42;

        // Act
        var resultado = Resultado<int>.Exito(valorEsperado);

        // Assert
        Assert.NotNull(resultado);
        Assert.True(resultado.EsExitoso);
        Assert.False(resultado.EsFallido);
        Assert.Equal(valorEsperado, resultado.Valor);
        Assert.Empty(resultado.Error);
    }

    [Fact]
    public void ResultadoT_ExitoConObjeto_DeberiaCrearResultadoConObjeto()
    {
        // Arrange
        var objetoEsperado = new { Id = 1, Nombre = "Test" };

        // Act
        var resultado = Resultado<object>.Exito(objetoEsperado);

        // Assert
        Assert.NotNull(resultado);
        Assert.True(resultado.EsExitoso);
        Assert.Equal(objetoEsperado, resultado.Valor);
    }

    [Fact]
    public void ResultadoT_ExitoConString_DeberiaCrearResultadoConString()
    {
        // Arrange
        const string valorEsperado = "Texto de prueba";

        // Act
        var resultado = Resultado<string>.Exito(valorEsperado);

        // Assert
        Assert.NotNull(resultado);
        Assert.True(resultado.EsExitoso);
        Assert.Equal(valorEsperado, resultado.Valor);
    }

    #endregion

    #region Resultado<T> - Fallo

    [Fact]
    public void ResultadoT_FalloConMensaje_DeberiaCrearResultadoSinValor()
    {
        // Arrange
        const string mensajeError = "Error al procesar";

        // Act
        var resultado = Resultado<int>.Fallo(mensajeError);

        // Assert
        Assert.NotNull(resultado);
        Assert.False(resultado.EsExitoso);
        Assert.True(resultado.EsFallido);
        Assert.Equal(default(int), resultado.Valor);
        Assert.Equal(mensajeError, resultado.Error);
    }

    [Fact]
    public void ResultadoT_FalloConListaErrores_DeberiaCrearResultadoSinValor()
    {
        // Arrange
        var errores = new List<string> { "Error 1", "Error 2" };

        // Act
        var resultado = Resultado<string>.Fallo(errores);

        // Assert
        Assert.NotNull(resultado);
        Assert.False(resultado.EsExitoso);
        Assert.True(resultado.EsFallido);
        Assert.Null(resultado.Valor);
        Assert.Equal(2, resultado.Errores.Count);
    }

    [Fact]
    public void ResultadoT_FalloConMensaje_DeberiaRetornarValorNullParaTipoReferencia()
    {
        // Arrange
        const string mensajeError = "Error";

        // Act
        var resultado = Resultado<string>.Fallo(mensajeError);

        // Assert
        Assert.NotNull(resultado);
        Assert.False(resultado.EsExitoso);
        Assert.Null(resultado.Valor);
    }

    [Fact]
    public void ResultadoT_FalloConMensaje_DeberiaRetornarValorDefaultParaTipoValor()
    {
        // Arrange
        const string mensajeError = "Error";

        // Act
        var resultado = Resultado<int>.Fallo(mensajeError);

        // Assert
        Assert.NotNull(resultado);
        Assert.False(resultado.EsExitoso);
        Assert.Equal(0, resultado.Valor); // default(int) = 0
    }

    #endregion

    #region Resultado<T> - Valor

    [Fact]
    public void ResultadoT_Valor_DeberiaRetornarValorCorrecto()
    {
        // Arrange
        const string valorEsperado = "Valor de prueba";

        // Act
        var resultado = Resultado<string>.Exito(valorEsperado);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(valorEsperado, resultado.Valor);
    }

    [Fact]
    public void ResultadoT_ValorConTipoComplejo_DeberiaRetornarObjetoCompleto()
    {
        // Arrange
        var objetoComplejo = new List<int> { 1, 2, 3, 4, 5 };

        // Act
        var resultado = Resultado<List<int>>.Exito(objetoComplejo);

        // Assert
        Assert.NotNull(resultado);
        Assert.NotNull(resultado.Valor);
        Assert.Equal(5, resultado.Valor.Count);
        Assert.Equal(objetoComplejo, resultado.Valor);
    }

    #endregion

    #region Casos Edge

    [Fact]
    public void Resultado_FalloConMensajeVacio_DeberiaCrearResultadoFallido()
    {
        // Act
        var resultado = Resultado.Fallo("");

        // Assert
        Assert.NotNull(resultado);
        Assert.False(resultado.EsExitoso);
        Assert.True(resultado.EsFallido);
        Assert.Empty(resultado.Error);
    }

    [Fact]
    public void Resultado_FalloConListaErroresVacia_DeberiaCrearResultadoFallido()
    {
        // Arrange
        var errores = new List<string>();

        // Act
        var resultado = Resultado.Fallo(errores);

        // Assert
        Assert.NotNull(resultado);
        Assert.False(resultado.EsExitoso);
        Assert.True(resultado.EsFallido);
        Assert.Empty(resultado.Errores);
        Assert.Empty(resultado.Error);
    }

    [Fact]
    public void ResultadoT_ExitoConValorNull_DeberiaPermitirValorNull()
    {
        // Act
        var resultado = Resultado<string?>.Exito(null);

        // Assert
        Assert.NotNull(resultado);
        Assert.True(resultado.EsExitoso);
        Assert.Null(resultado.Valor);
    }

    #endregion
}
