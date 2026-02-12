using Reportes.Aplicacion.Contratos;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.Contratos;

/// <summary>
/// Pruebas unitarias para <see cref="RegistrarAuditoriaExportacionRequest"/>.
/// </summary>
public class RegistrarAuditoriaExportacionRequestPruebasUnitarias
{
    [Fact]
    public void Constructor_DeberiaCrearRequestConTodosLosParametros()
    {
        const string tipoReporte = "Ventas";
        const string subreporte = "Exportar";
        var filtros = new { campo = "valor" };
        const string nombreArchivo = "reporte.xlsx";
        const long tamanoBytes = 1024L;
        const int cantidadRegistros = 50;
        const string resultadoOperacion = "Exitoso";
        const string mensajeDetalle = "Detalle opcional";

        var request = new RegistrarAuditoriaExportacionRequest(
            tipoReporte,
            subreporte,
            filtros,
            nombreArchivo,
            tamanoBytes,
            cantidadRegistros,
            resultadoOperacion,
            mensajeDetalle);

        Assert.Equal(tipoReporte, request.TipoReporte);
        Assert.Equal(subreporte, request.Subreporte);
        Assert.Equal(filtros, request.Filtros);
        Assert.Equal(nombreArchivo, request.NombreArchivo);
        Assert.Equal(tamanoBytes, request.TamanoArchivoBytes);
        Assert.Equal(cantidadRegistros, request.CantidadRegistros);
        Assert.Equal(resultadoOperacion, request.ResultadoOperacion);
        Assert.Equal(mensajeDetalle, request.MensajeDetalle);
    }

    [Fact]
    public void Constructor_ConMensajeDetalleOpcional_DeberiaUsarNullPorDefecto()
    {
        var request = new RegistrarAuditoriaExportacionRequest(
            "Ventas",
            null,
            null,
            "archivo.xlsx",
            100L,
            25,
            "Exitoso");

        Assert.Null(request.MensajeDetalle);
    }
}
