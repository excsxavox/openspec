using ClosedXML.Excel;
using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Infraestructura.Servicios;

namespace SaludSa.Usuarios.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ExcelBulkLoadService"/>.
/// </summary>
public class ExcelBulkLoadServicePruebasUnitarias
{
    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => new ExcelBulkLoadService(null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task LeerExcelAsync_StreamNoEsExcel_DeberiaLanzarInvalidOperationException()
    {
        var mockLogger = new Mock<ILogger<ExcelBulkLoadService>>();
        var servicio = new ExcelBulkLoadService(mockLogger.Object);
        using var stream = new MemoryStream(new byte[] { 1, 2, 3 }); // No es Excel

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.LeerExcelAsync(stream, null, CancellationToken.None));

        Assert.Contains("Error al leer y procesar el archivo Excel", ex.Message);
    }

    [Fact]
    public async Task LeerExcelAsync_ExcelConMenosDe3Hojas_DeberiaLanzarInvalidOperationException()
    {
        var mockLogger = new Mock<ILogger<ExcelBulkLoadService>>();
        var servicio = new ExcelBulkLoadService(mockLogger.Object);
        using var workbook = new XLWorkbook();
        workbook.Worksheets.Add("Hoja1");
        workbook.Worksheets.Add("Hoja2");
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.LeerExcelAsync(stream, null, CancellationToken.None));

        Assert.Contains("al menos 3 hojas", ex.Message);
    }

    [Fact]
    public async Task LeerExcelAsync_ExcelValidoMinimoConHeaderSinDatos_DeberiaRetornarListaVacia()
    {
        var mockLogger = new Mock<ILogger<ExcelBulkLoadService>>();
        var servicio = new ExcelBulkLoadService(mockLogger.Object);
        var stream = CrearExcelMinimoValido(filaHeader: 1, filasDatos: 0);

        var (filas, headersZonificacion) = await servicio.LeerExcelAsync(stream, null, CancellationToken.None);

        Assert.NotNull(filas);
        Assert.Empty(filas);
        Assert.NotNull(headersZonificacion);
    }

    [Fact]
    public async Task LeerExcelAsync_ExcelValidoConUnaFilaDatos_DeberiaRetornarUnaFila()
    {
        var mockLogger = new Mock<ILogger<ExcelBulkLoadService>>();
        var servicio = new ExcelBulkLoadService(mockLogger.Object);
        var stream = CrearExcelMinimoValido(filaHeader: 1, filasDatos: 1);

        var (filas, headersZonificacion) = await servicio.LeerExcelAsync(stream, null, CancellationToken.None);

        Assert.NotNull(filas);
        Assert.Single(filas);
        Assert.Equal(2, filas[0].NumeroFila);
        Assert.Equal("Juan", filas[0].Nombres);
        Assert.Equal("Pérez", filas[0].Apellidos);
        Assert.Equal("1234567890", filas[0].Identificacion);
        Assert.Equal("juan@test.com", filas[0].Email);
    }

    /// <summary>
    /// Crea un stream con un Excel válido para carga masiva: 3 hojas, hoja 3 con fila de headers (NOMBRES en col B) y opcionalmente filas de datos.
    /// </summary>
    private static MemoryStream CrearExcelMinimoValido(int filaHeader, int filasDatos)
    {
        using var workbook = new XLWorkbook();
        workbook.Worksheets.Add("Hoja1");
        workbook.Worksheets.Add("Hoja2");
        var ws = workbook.Worksheets.Add("Hoja3");

        ws.Cell(filaHeader, 2).Value = "NOMBRES";
        ws.Cell(filaHeader, 3).Value = "APELLIDOS";
        ws.Cell(filaHeader, 4).Value = "Tipo Identificación";
        ws.Cell(filaHeader, 5).Value = "Identificación";
        ws.Cell(filaHeader, 6).Value = "Email";
        ws.Cell(filaHeader, 7).Value = "Código Usuario";
        ws.Cell(filaHeader, 8).Value = "Id Perfil";
        ws.Cell(filaHeader, 9).Value = "Id Jerarquía";

        for (int i = 0; i < filasDatos; i++)
        {
            var fila = filaHeader + 1 + i;
            ws.Cell(fila, 2).Value = "Juan";
            ws.Cell(fila, 3).Value = "Pérez";
            ws.Cell(fila, 4).Value = "CED";
            ws.Cell(fila, 5).Value = "1234567890";
            ws.Cell(fila, 6).Value = "juan@test.com";
            ws.Cell(fila, 7).Value = "jperez";
        }

        var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;
        return stream;
    }
}
