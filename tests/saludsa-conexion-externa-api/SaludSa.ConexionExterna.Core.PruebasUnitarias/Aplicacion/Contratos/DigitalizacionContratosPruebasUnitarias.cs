using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

namespace SaludSa.ConexionExterna.Core.PruebasUnitarias.Aplicacion.Contratos;

/// <summary>
/// Pruebas unitarias para los DTOs y contratos de Digitalizacion (DigitalizacionContratos.cs).
/// </summary>
public class DigitalizacionContratosPruebasUnitarias
{
    #region ResultadoObtenerNombreArchivoDigitalizacion

    [Fact]
    public void ResultadoObtenerNombreArchivoDigitalizacion_ConValoresPorDefecto_DeberiaTenerContenidoVacio()
    {
        var resultado = new ResultadoObtenerNombreArchivoDigitalizacion();

        Assert.Equal(0, resultado.CodigoEstado);
        Assert.Null(resultado.TipoContenido);
        Assert.NotNull(resultado.Contenido);
        Assert.Empty(resultado.Contenido);
    }

    [Fact]
    public void ResultadoObtenerNombreArchivoDigitalizacion_ConValoresCompletos_DeberiaReflejarPropiedades()
    {
        var contenido = System.Text.Encoding.UTF8.GetBytes("archivo.pdf");
        var resultado = new ResultadoObtenerNombreArchivoDigitalizacion
        {
            CodigoEstado = 200,
            TipoContenido = "text/plain",
            Contenido = contenido
        };

        Assert.Equal(200, resultado.CodigoEstado);
        Assert.Equal("text/plain", resultado.TipoContenido);
        Assert.Same(contenido, resultado.Contenido);
    }

    #endregion

    #region RespuestaGetFileNameDigitalizacion

    [Fact]
    public void RespuestaGetFileNameDigitalizacion_ConStatusTrueYData_DeberiaInicializar()
    {
        var respuesta = new RespuestaGetFileNameDigitalizacion
        {
            Status = true,
            Data = new DatosNombreArchivoDigitalizacion { FileName = "documento.pdf" },
            Message = "OK"
        };

        Assert.True(respuesta.Status);
        Assert.NotNull(respuesta.Data);
        Assert.Equal("documento.pdf", respuesta.Data.FileName);
        Assert.Equal("OK", respuesta.Message);
    }

    [Fact]
    public void RespuestaGetFileNameDigitalizacion_ConStatusFalseYError_DeberiaInicializar()
    {
        var respuesta = new RespuestaGetFileNameDigitalizacion
        {
            Status = false,
            Data = null,
            Error = new ErrorGetFileNameDigitalizacion
            {
                Code = 404,
                Title = "Not Found",
                Message = "Archivo no encontrado",
                DebugMessage = "Id no existe"
            },
            Message = "Error"
        };

        Assert.False(respuesta.Status);
        Assert.Null(respuesta.Data);
        Assert.NotNull(respuesta.Error);
        Assert.Equal(404, respuesta.Error.Code);
        Assert.Equal("Not Found", respuesta.Error.Title);
        Assert.Equal("Archivo no encontrado", respuesta.Error.Message);
    }

    #endregion

    #region DatosNombreArchivoDigitalizacion

    [Fact]
    public void DatosNombreArchivoDigitalizacion_ConFileName_DeberiaInicializar()
    {
        var datos = new DatosNombreArchivoDigitalizacion { FileName = "certificado.pdf" };

        Assert.Equal("certificado.pdf", datos.FileName);
    }

    #endregion

    #region ErrorGetFileNameDigitalizacion

    [Fact]
    public void ErrorGetFileNameDigitalizacion_ConTodosLosCampos_DeberiaInicializar()
    {
        var error = new ErrorGetFileNameDigitalizacion
        {
            Code = 500,
            Title = "Error interno",
            Message = "Fallo en el servidor",
            DebugMessage = "Stack trace aquí"
        };

        Assert.Equal(500, error.Code);
        Assert.Equal("Error interno", error.Title);
        Assert.Equal("Fallo en el servidor", error.Message);
        Assert.Equal("Stack trace aquí", error.DebugMessage);
    }

    #endregion
}
