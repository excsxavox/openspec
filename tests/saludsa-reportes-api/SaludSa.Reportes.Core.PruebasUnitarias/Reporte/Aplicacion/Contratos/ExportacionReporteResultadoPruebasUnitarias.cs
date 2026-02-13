using Reportes.Aplicacion.Contratos;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.Contratos;

/// <summary>
/// Pruebas unitarias para <see cref="ExportacionReporteResultado"/>.
/// </summary>
public class ExportacionReporteResultadoPruebasUnitarias
{
    [Fact]
    public void Exitoso_DeberiaCrearResultadoConArchivoYNombre()
    {
        var archivoBytes = new byte[] { 1, 2, 3 };
        const string nombreArchivo = "reporte.xlsx";
        const int cantidadRegistros = 100;

        var resultado = ExportacionReporteResultado.Exitoso(archivoBytes, nombreArchivo, cantidadRegistros);

        Assert.True(resultado.EsExitoso);
        Assert.Equal(archivoBytes, resultado.ArchivoBytes);
        Assert.Equal(nombreArchivo, resultado.NombreArchivo);
        Assert.Equal(cantidadRegistros, resultado.CantidadRegistros);
        Assert.Null(resultado.ErrorMensaje);
        Assert.False(resultado.EsErrorValidacion);
    }

    [Fact]
    public void ErrorValidacion_DeberiaCrearResultadoConMensajeYEsErrorValidacionTrue()
    {
        const string mensaje = "El nombre del archivo es requerido";

        var resultado = ExportacionReporteResultado.ErrorValidacion(mensaje);

        Assert.False(resultado.EsExitoso);
        Assert.Null(resultado.ArchivoBytes);
        Assert.Null(resultado.NombreArchivo);
        Assert.Null(resultado.CantidadRegistros);
        Assert.Equal(mensaje, resultado.ErrorMensaje);
        Assert.True(resultado.EsErrorValidacion);
    }

    [Fact]
    public void Error_DeberiaCrearResultadoConMensajeYEsErrorValidacionFalse()
    {
        const string mensaje = "Error al generar el reporte";

        var resultado = ExportacionReporteResultado.Error(mensaje);

        Assert.False(resultado.EsExitoso);
        Assert.Null(resultado.ArchivoBytes);
        Assert.Null(resultado.NombreArchivo);
        Assert.Null(resultado.CantidadRegistros);
        Assert.Equal(mensaje, resultado.ErrorMensaje);
        Assert.False(resultado.EsErrorValidacion);
    }

    [Fact]
    public void EsExitoso_ConArchivoNull_DeberiaRetornarFalse()
    {
        var resultado = new ExportacionReporteResultado(null, "archivo.xlsx", 10, null, false);

        Assert.False(resultado.EsExitoso);
    }

    [Fact]
    public void EsExitoso_ConNombreArchivoNull_DeberiaRetornarFalse()
    {
        var resultado = new ExportacionReporteResultado(new byte[] { 1 }, null, 10, null, false);

        Assert.False(resultado.EsExitoso);
    }

    [Fact]
    public void EsExitoso_ConErrorMensajeNoNull_DeberiaRetornarFalse()
    {
        var resultado = new ExportacionReporteResultado(new byte[] { 1 }, "archivo.xlsx", 10, "Error", false);

        Assert.False(resultado.EsExitoso);
    }
}
