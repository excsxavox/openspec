using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Helpers;

namespace SaludSa.Compartido.PruebasUnitarias.Aplicacion.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="RespuestaPaginadaHelper"/>.
/// </summary>
public class RespuestaPaginadaHelperPruebasUnitarias
{
    #region CrearRespuestaExito con parámetros individuales

    [Fact]
    public void CrearRespuestaExito_ConDatosValidos_DeberiaRetornarRespuestaPaginada()
    {
        // Arrange
        var datos = new List<string> { "item1", "item2", "item3" };
        const int totalRegistros = 100;
        const int paginaActual = 1;
        const int tamanoPagina = 10;

        // Act
        var resultado = RespuestaPaginadaHelper.CrearRespuestaExito(
            datos, totalRegistros, paginaActual, tamanoPagina);

        // Assert
        Assert.NotNull(resultado);
        Assert.NotNull(resultado.Data);
        Assert.Equal(datos.Count, resultado.Data.Datos.Count);
        Assert.Equal(totalRegistros, resultado.Data.Paginado.TotalRegistros);
        Assert.Equal(paginaActual, resultado.Data.Paginado.PaginaActual);
        Assert.Equal(tamanoPagina, resultado.Data.Paginado.TamanoPagina);
        Assert.Equal(10, resultado.Data.Paginado.TotalPaginas); // 100 registros / 10 por página = 10 páginas
        Assert.Equal(200, resultado.Resultado.Codigo);
    }

    [Fact]
    public void CrearRespuestaExito_ConTotalRegistrosCero_DeberiaRetornarTotalPaginasCero()
    {
        // Arrange
        var datos = new List<string>();
        const int totalRegistros = 0;
        const int paginaActual = 1;
        const int tamanoPagina = 10;

        // Act
        var resultado = RespuestaPaginadaHelper.CrearRespuestaExito(
            datos, totalRegistros, paginaActual, tamanoPagina);

        // Assert
        Assert.NotNull(resultado);
        Assert.NotNull(resultado.Data);
        Assert.NotNull(resultado.Data.Paginado);
        Assert.Equal(0, resultado.Data.Paginado.TotalRegistros);
        Assert.Equal(0, resultado.Data.Paginado.TotalPaginas);
    }

    [Fact]
    public void CrearRespuestaExito_ConPaginaMayorATotalPaginas_DeberiaAjustarPagina()
    {
        // Arrange
        var datos = new List<string> { "item1" };
        const int totalRegistros = 10;
        const int paginaActual = 5; // Mayor que el total de páginas (que sería 1)
        const int tamanoPagina = 10;

        // Act
        var resultado = RespuestaPaginadaHelper.CrearRespuestaExito(
            datos, totalRegistros, paginaActual, tamanoPagina);

        // Assert
        Assert.NotNull(resultado);
        Assert.NotNull(resultado.Data);
        Assert.NotNull(resultado.Data.Paginado);
        Assert.Equal(1, resultado.Data.Paginado.PaginaActual); // Debe ajustarse a 1
        Assert.Equal(1, resultado.Data.Paginado.TotalPaginas);
    }

    [Fact]
    public void CrearRespuestaExito_ConTamanoPaginaInvalido_DeberiaNormalizar()
    {
        // Arrange
        var datos = new List<string> { "item1", "item2" };
        const int totalRegistros = 10;
        const int paginaActual = 1;
        const int tamanoPagina = 0; // Inválido, debe normalizarse a 1

        // Act
        var resultado = RespuestaPaginadaHelper.CrearRespuestaExito(
            datos, totalRegistros, paginaActual, tamanoPagina);

        // Assert
        Assert.NotNull(resultado);
        Assert.NotNull(resultado.Data);
        Assert.NotNull(resultado.Data.Paginado);
        Assert.Equal(1, resultado.Data.Paginado.TamanoPagina); // Debe normalizarse a 1
        Assert.Equal(10, resultado.Data.Paginado.TotalPaginas); // 10 registros / 1 por página = 10 páginas
    }

    [Fact]
    public void CrearRespuestaExito_ConPaginaNegativa_DeberiaNormalizarAPagina1()
    {
        // Arrange
        var datos = new List<string> { "item1" };
        const int totalRegistros = 10;
        const int paginaActual = -1;
        const int tamanoPagina = 10;

        // Act
        var resultado = RespuestaPaginadaHelper.CrearRespuestaExito(
            datos, totalRegistros, paginaActual, tamanoPagina);

        // Assert
        Assert.NotNull(resultado);
        Assert.NotNull(resultado.Data);
        Assert.NotNull(resultado.Data.Paginado);
        Assert.Equal(1, resultado.Data.Paginado.PaginaActual);
    }

    [Fact]
    public void CrearRespuestaExito_ConDatosNull_DeberiaRetornarListaVacia()
    {
        // Arrange
        List<string>? datos = null;
        const int totalRegistros = 10;
        const int paginaActual = 1;
        const int tamanoPagina = 10;

        // Act
        var resultado = RespuestaPaginadaHelper.CrearRespuestaExito(
            datos!, totalRegistros, paginaActual, tamanoPagina);

        // Assert
        Assert.NotNull(resultado);
        Assert.NotNull(resultado.Data);
        Assert.NotNull(resultado.Data.Datos);
        Assert.Empty(resultado.Data.Datos);
    }

    [Fact]
    public void CrearRespuestaExito_ConMensajePersonalizado_DeberiaUsarMensajePersonalizado()
    {
        // Arrange
        var datos = new List<string> { "item1" };
        const int totalRegistros = 10;
        const int paginaActual = 1;
        const int tamanoPagina = 10;
        const string mensajePersonalizado = "Consulta personalizada completada";

        // Act
        var resultado = RespuestaPaginadaHelper.CrearRespuestaExito(
            datos, totalRegistros, paginaActual, tamanoPagina, mensajePersonalizado);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(mensajePersonalizado, resultado.Resultado.Mensaje);
    }

    #endregion

    #region CrearRespuestaExito con InformacionPaginacion

    [Fact]
    public void CrearRespuestaExito_ConInformacionPaginacion_DeberiaUsarInformacionPrecalculada()
    {
        // Arrange
        var datos = new List<string> { "item1", "item2" };
        var informacionPaginacion = new InformacionPaginacion(
            totalRegistros: 50,
            paginaActual: 2,
            tamanoPagina: 10,
            totalPaginas: 5);

        // Act
        var resultado = RespuestaPaginadaHelper.CrearRespuestaExito(
            datos, informacionPaginacion);

        // Assert
        Assert.NotNull(resultado);
        Assert.NotNull(resultado.Data);
        Assert.Equal(datos.Count, resultado.Data.Datos.Count);
        Assert.NotNull(resultado.Data.Paginado);
        Assert.Equal(50, resultado.Data.Paginado.TotalRegistros);
        Assert.Equal(2, resultado.Data.Paginado.PaginaActual);
        Assert.Equal(10, resultado.Data.Paginado.TamanoPagina);
        Assert.Equal(5, resultado.Data.Paginado.TotalPaginas);
    }

    [Fact]
    public void CrearRespuestaExito_ConInformacionPaginacionNull_DeberiaUsarInformacionVacia()
    {
        // Arrange
        var datos = new List<string> { "item1" };
        InformacionPaginacion? informacionPaginacion = null;

        // Act
        var resultado = RespuestaPaginadaHelper.CrearRespuestaExito(
            datos, informacionPaginacion!);

        // Assert
        Assert.NotNull(resultado);
        Assert.NotNull(resultado.Data);
        Assert.NotNull(resultado.Data.Paginado);
    }

    #endregion

    #region CrearRespuestaSinPaginacion

    [Fact]
    public void CrearRespuestaSinPaginacion_ConDatosValidos_DeberiaRetornarListaDirecta()
    {
        // Arrange
        var datos = new List<string> { "item1", "item2", "item3" };

        // Act
        var resultado = RespuestaPaginadaHelper.CrearRespuestaSinPaginacion(datos);

        // Assert
        Assert.NotNull(resultado);
        Assert.NotNull(resultado.Data);
        Assert.Equal(datos.Count, resultado.Data.Count);
        Assert.Equal(200, resultado.Resultado.Codigo);
    }

    [Fact]
    public void CrearRespuestaSinPaginacion_ConDatosNull_DeberiaRetornarListaVacia()
    {
        // Arrange
        List<string>? datos = null;

        // Act
        var resultado = RespuestaPaginadaHelper.CrearRespuestaSinPaginacion(datos!);

        // Assert
        Assert.NotNull(resultado);
        Assert.NotNull(resultado.Data);
        Assert.Empty(resultado.Data);
    }

    [Fact]
    public void CrearRespuestaSinPaginacion_ConMensajePersonalizado_DeberiaUsarMensajePersonalizado()
    {
        // Arrange
        var datos = new List<string> { "item1" };
        const string mensajePersonalizado = "Datos obtenidos exitosamente";

        // Act
        var resultado = RespuestaPaginadaHelper.CrearRespuestaSinPaginacion(datos, mensajePersonalizado);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(mensajePersonalizado, resultado.Resultado.Mensaje);
    }

    #endregion

    #region CrearRespuestaDesdeRepositorio

    [Fact]
    public void CrearRespuestaDesdeRepositorio_ConRespuestaPaginada_DeberiaRetornarPaginada()
    {
        // Arrange
        var datos = new List<string> { "item1", "item2" };
        var respuestaRepositorio = RespuestaConsultaRepositorio<string>.ConPaginacion(
            datos, totalRegistros: 50, pagina: 1, tamanoPagina: 10);

        // Act
        var resultado = RespuestaPaginadaHelper.CrearRespuestaDesdeRepositorio(respuestaRepositorio);

        // Assert
        Assert.NotNull(resultado);
        var respuestaPaginada = Assert.IsType<RespuestaApi<DatosPaginados<string>>>(resultado);
        Assert.NotNull(respuestaPaginada.Data);
        Assert.Equal(datos.Count, respuestaPaginada.Data.Datos.Count);
        Assert.Equal(50, respuestaPaginada.Data.Paginado.TotalRegistros);
    }

    [Fact]
    public void CrearRespuestaDesdeRepositorio_ConRespuestaSinPaginacion_DeberiaRetornarSinPaginacion()
    {
        // Arrange
        var datos = new List<string> { "item1", "item2" };
        var respuestaRepositorio = RespuestaConsultaRepositorio<string>.SinPaginacion(datos);

        // Act
        var resultado = RespuestaPaginadaHelper.CrearRespuestaDesdeRepositorio(respuestaRepositorio);

        // Assert
        Assert.NotNull(resultado);
        var respuestaSinPaginacion = Assert.IsType<RespuestaApi<List<string>>>(resultado);
        Assert.NotNull(respuestaSinPaginacion.Data);
        Assert.Equal(datos.Count, respuestaSinPaginacion.Data.Count);
    }

    [Fact]
    public void CrearRespuestaDesdeRepositorio_ConRespuestaNull_DeberiaLanzarArgumentNullException()
    {
        // Arrange
        RespuestaConsultaRepositorio<string>? respuestaRepositorio = null;

        // Act & Assert
        var ex = Assert.Throws<ArgumentNullException>(() =>
            RespuestaPaginadaHelper.CrearRespuestaDesdeRepositorio(respuestaRepositorio!));
        Assert.Equal("respuestaRepositorio", ex.ParamName);
    }

    #endregion

    #region CrearRespuestaPaginadaDesdeRepositorio

    [Fact]
    public void CrearRespuestaPaginadaDesdeRepositorio_ConRespuestaPaginada_DeberiaRetornarRespuestaPaginada()
    {
        // Arrange
        var datos = new List<string> { "item1", "item2" };
        var respuestaRepositorio = RespuestaConsultaRepositorio<string>.ConPaginacion(
            datos, totalRegistros: 50, pagina: 1, tamanoPagina: 10);

        // Act
        var resultado = RespuestaPaginadaHelper.CrearRespuestaPaginadaDesdeRepositorio(respuestaRepositorio);

        // Assert
        Assert.NotNull(resultado);
        Assert.NotNull(resultado.Data);
        Assert.Equal(datos.Count, resultado.Data.Datos.Count);
        Assert.Equal(50, resultado.Data.Paginado.TotalRegistros);
        Assert.Equal(1, resultado.Data.Paginado.PaginaActual);
        Assert.Equal(10, resultado.Data.Paginado.TamanoPagina);
    }

    [Fact]
    public void CrearRespuestaPaginadaDesdeRepositorio_ConRespuestaSinPaginacion_DeberiaLanzarInvalidOperationException()
    {
        // Arrange
        var datos = new List<string> { "item1" };
        var respuestaRepositorio = RespuestaConsultaRepositorio<string>.SinPaginacion(datos);

        // Act & Assert
        var ex = Assert.Throws<InvalidOperationException>(() =>
            RespuestaPaginadaHelper.CrearRespuestaPaginadaDesdeRepositorio(respuestaRepositorio));
        Assert.Contains("La respuesta del repositorio no contiene información de paginación", ex.Message);
    }

    [Fact]
    public void CrearRespuestaPaginadaDesdeRepositorio_ConRespuestaNull_DeberiaLanzarArgumentNullException()
    {
        // Arrange
        RespuestaConsultaRepositorio<string>? respuestaRepositorio = null;

        // Act & Assert
        var ex = Assert.Throws<ArgumentNullException>(() =>
            RespuestaPaginadaHelper.CrearRespuestaPaginadaDesdeRepositorio(respuestaRepositorio!));
        Assert.Equal("respuestaRepositorio", ex.ParamName);
    }

    #endregion

    #region CrearRespuestaSinPaginacionDesdeRepositorio

    [Fact]
    public void CrearRespuestaSinPaginacionDesdeRepositorio_ConRespuestaValida_DeberiaRetornarRespuestaSinPaginacion()
    {
        // Arrange
        var datos = new List<string> { "item1", "item2", "item3" };
        var respuestaRepositorio = RespuestaConsultaRepositorio<string>.SinPaginacion(datos);

        // Act
        var resultado = RespuestaPaginadaHelper.CrearRespuestaSinPaginacionDesdeRepositorio(respuestaRepositorio);

        // Assert
        Assert.NotNull(resultado);
        Assert.NotNull(resultado.Data);
        Assert.Equal(datos.Count, resultado.Data.Count);
    }

    [Fact]
    public void CrearRespuestaSinPaginacionDesdeRepositorio_ConRespuestaNull_DeberiaLanzarArgumentNullException()
    {
        // Arrange
        RespuestaConsultaRepositorio<string>? respuestaRepositorio = null;

        // Act & Assert
        var ex = Assert.Throws<ArgumentNullException>(() =>
            RespuestaPaginadaHelper.CrearRespuestaSinPaginacionDesdeRepositorio(respuestaRepositorio!));
        Assert.Equal("respuestaRepositorio", ex.ParamName);
    }

    #endregion

    #region Mensajes por defecto

    [Fact]
    public void CrearRespuestaExito_ConCeroRegistros_DeberiaGenerarMensajeSinRegistros()
    {
        // Arrange
        var datos = new List<string>();
        const int totalRegistros = 0;
        const int paginaActual = 1;
        const int tamanoPagina = 10;

        // Act
        var resultado = RespuestaPaginadaHelper.CrearRespuestaExito(
            datos, totalRegistros, paginaActual, tamanoPagina);

        // Assert
        Assert.NotNull(resultado);
        Assert.Contains("No se encontraron registros", resultado.Resultado.Mensaje);
    }

    [Fact]
    public void CrearRespuestaExito_ConUnRegistro_DeberiaGenerarMensajeSingular()
    {
        // Arrange
        var datos = new List<string> { "item1" };
        const int totalRegistros = 1;
        const int paginaActual = 1;
        const int tamanoPagina = 10;

        // Act
        var resultado = RespuestaPaginadaHelper.CrearRespuestaExito(
            datos, totalRegistros, paginaActual, tamanoPagina);

        // Assert
        Assert.NotNull(resultado);
        Assert.Contains("Se encontró 1 registro", resultado.Resultado.Mensaje);
    }

    [Fact]
    public void CrearRespuestaExito_ConMultiplesRegistros_DeberiaGenerarMensajePlural()
    {
        // Arrange
        var datos = new List<string> { "item1", "item2" };
        const int totalRegistros = 50;
        const int paginaActual = 1;
        const int tamanoPagina = 10;

        // Act
        var resultado = RespuestaPaginadaHelper.CrearRespuestaExito(
            datos, totalRegistros, paginaActual, tamanoPagina);

        // Assert
        Assert.NotNull(resultado);
        Assert.Contains("Se encontraron 50 registros", resultado.Resultado.Mensaje);
    }

    #endregion

    #region Cálculo de total de páginas

    [Fact]
    public void CrearRespuestaExito_ConRegistrosQueRequierenMultiplesPaginas_DeberiaCalcularTotalPaginasCorrectamente()
    {
        // Arrange
        var datos = new List<string> { "item1", "item2" };
        const int totalRegistros = 25;
        const int paginaActual = 1;
        const int tamanoPagina = 10;

        // Act
        var resultado = RespuestaPaginadaHelper.CrearRespuestaExito(
            datos, totalRegistros, paginaActual, tamanoPagina);

        // Assert
        Assert.NotNull(resultado);
        Assert.NotNull(resultado.Data);
        Assert.NotNull(resultado.Data.Paginado);
        Assert.Equal(3, resultado.Data.Paginado.TotalPaginas); // 25 registros / 10 por página = 3 páginas (redondeo hacia arriba)
    }

    [Fact]
    public void CrearRespuestaExito_ConRegistrosExactosParaPaginasCompletas_DeberiaCalcularTotalPaginasCorrectamente()
    {
        // Arrange
        var datos = new List<string> { "item1", "item2" };
        const int totalRegistros = 20;
        const int paginaActual = 1;
        const int tamanoPagina = 10;

        // Act
        var resultado = RespuestaPaginadaHelper.CrearRespuestaExito(
            datos, totalRegistros, paginaActual, tamanoPagina);

        // Assert
        Assert.NotNull(resultado);
        Assert.NotNull(resultado.Data);
        Assert.NotNull(resultado.Data.Paginado);
        Assert.Equal(2, resultado.Data.Paginado.TotalPaginas); // 20 registros / 10 por página = 2 páginas exactas
    }

    #endregion
}
