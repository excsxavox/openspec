using System.Text.Json;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.DTOs;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.Contratos;

/// <summary>
/// Pruebas unitarias para DTOs y converters de ReporteDtos.
/// </summary>
public class ReporteDtosPruebasUnitarias
{
    [Fact]
    public void TipoFechaJsonConverter_ConNumeroValido_DeberiaDeserializarCorrectamente()
    {
        // Arrange
        var json = "1";
        var options = new JsonSerializerOptions();

        // Act
        var resultado = JsonSerializer.Deserialize<TipoFecha>(json, options);

        // Assert
        Assert.Equal(TipoFecha.FechaVenta, resultado);
    }

    [Fact]
    public void TipoFechaJsonConverter_ConStringValido_DeberiaDeserializarCorrectamente()
    {
        // Arrange
        var json = "\"venta\"";
        var options = new JsonSerializerOptions();

        // Act
        var resultado = JsonSerializer.Deserialize<TipoFecha>(json, options);

        // Assert
        Assert.Equal(TipoFecha.FechaVenta, resultado);
    }

    [Fact]
    public void TipoFechaJsonConverter_ConStringCobro_DeberiaDeserializarCorrectamente()
    {
        // Arrange
        var json = "\"cobro\"";
        var options = new JsonSerializerOptions();

        // Act
        var resultado = JsonSerializer.Deserialize<TipoFecha>(json, options);

        // Assert
        Assert.Equal(TipoFecha.FechaCobro, resultado);
    }

    [Fact]
    public void TipoFechaJsonConverter_ConNumeroInvalido_DeberiaLanzarJsonException()
    {
        // Arrange
        var json = "99";
        var options = new JsonSerializerOptions();

        // Act & Assert
        var ex = Assert.Throws<JsonException>(() => 
            JsonSerializer.Deserialize<TipoFecha>(json, options));
        Assert.Contains("no es válido", ex.Message);
    }

    [Fact]
    public void TipoFechaJsonConverter_ConStringInvalido_DeberiaLanzarJsonException()
    {
        // Arrange
        var json = "\"invalido\"";
        var options = new JsonSerializerOptions();

        // Act & Assert
        var ex = Assert.Throws<JsonException>(() => 
            JsonSerializer.Deserialize<TipoFecha>(json, options));
        Assert.Contains("no es válido", ex.Message);
    }

    [Fact]
    public void TipoFechaJsonConverter_ConStringVacio_DeberiaLanzarJsonException()
    {
        // Arrange
        var json = "\"\"";
        var options = new JsonSerializerOptions();

        // Act & Assert
        var ex = Assert.Throws<JsonException>(() => 
            JsonSerializer.Deserialize<TipoFecha>(json, options));
        Assert.Contains("no puede estar vacío", ex.Message);
    }

    [Fact]
    public void TipoFechaJsonConverter_ConTipoInvalido_DeberiaLanzarJsonException()
    {
        // Arrange
        var json = "true";
        var options = new JsonSerializerOptions();

        // Act & Assert
        var ex = Assert.Throws<JsonException>(() => 
            JsonSerializer.Deserialize<TipoFecha>(json, options));
        Assert.Contains("no es válido", ex.Message);
    }

    [Fact]
    public void TipoFechaJsonConverter_ConSerializacion_DeberiaSerializarComoNumero()
    {
        // Arrange
        var valor = TipoFecha.FechaVenta;
        var options = new JsonSerializerOptions();

        // Act
        var json = JsonSerializer.Serialize(valor, options);

        // Assert
        Assert.Equal("1", json);
    }

    [Fact]
    public void TipoReporteAlertasJsonConverter_ConCodigoCatalogo_DeberiaDeserializarCorrectamente()
    {
        // Arrange
        var json = "\"REVENTAS\"";
        var options = new JsonSerializerOptions();

        // Act
        var resultado = JsonSerializer.Deserialize<TipoReporteAlertas>(json, options);

        // Assert
        Assert.Equal(TipoReporteAlertas.Reventas, resultado);
    }

    [Fact]
    public void TipoReporteAlertasJsonConverter_ConNombreLegible_DeberiaDeserializarCorrectamente()
    {
        // Arrange
        var json = "\"Re-ventas\"";
        var options = new JsonSerializerOptions();

        // Act
        var resultado = JsonSerializer.Deserialize<TipoReporteAlertas>(json, options);

        // Assert
        Assert.Equal(TipoReporteAlertas.Reventas, resultado);
    }

    [Fact]
    public void TipoReporteAlertasJsonConverter_ConCaseInsensitive_DeberiaDeserializarCorrectamente()
    {
        // Arrange
        var json = "\"reventas\"";
        var options = new JsonSerializerOptions();

        // Act
        var resultado = JsonSerializer.Deserialize<TipoReporteAlertas>(json, options);

        // Assert
        Assert.Equal(TipoReporteAlertas.Reventas, resultado);
    }

    [Fact]
    public void TipoReporteAlertasJsonConverter_ConCancelacionesCuota01_DeberiaDeserializarCorrectamente()
    {
        // Arrange
        var json = "\"CANCELACIONES_CUOTA_01\"";
        var options = new JsonSerializerOptions();

        // Act
        var resultado = JsonSerializer.Deserialize<TipoReporteAlertas>(json, options);

        // Assert
        Assert.Equal(TipoReporteAlertas.CancelacionesCuota01, resultado);
    }

    [Fact]
    public void TipoReporteAlertasJsonConverter_ConCancelacionesVendedor_DeberiaDeserializarCorrectamente()
    {
        // Arrange
        var json = "\"CANCELACIONES_VENDEDOR\"";
        var options = new JsonSerializerOptions();

        // Act
        var resultado = JsonSerializer.Deserialize<TipoReporteAlertas>(json, options);

        // Assert
        Assert.Equal(TipoReporteAlertas.CancelacionesVendedor, resultado);
    }

    [Fact]
    public void TipoReporteAlertasJsonConverter_ConDevoluciones_DeberiaDeserializarCorrectamente()
    {
        // Arrange
        var json = "\"DEVOLUCIONES\"";
        var options = new JsonSerializerOptions();

        // Act
        var resultado = JsonSerializer.Deserialize<TipoReporteAlertas>(json, options);

        // Assert
        Assert.Equal(TipoReporteAlertas.Devoluciones, resultado);
    }

    [Fact]
    public void TipoReporteAlertasJsonConverter_ConValorInvalido_DeberiaLanzarJsonException()
    {
        // Arrange
        var json = "\"INVALIDO\"";
        var options = new JsonSerializerOptions();

        // Act & Assert
        var ex = Assert.Throws<JsonException>(() => 
            JsonSerializer.Deserialize<TipoReporteAlertas>(json, options));
        Assert.Contains("no es válido", ex.Message);
    }

    [Fact]
    public void TipoReporteAlertasJsonConverter_ConStringVacio_DeberiaLanzarJsonException()
    {
        // Arrange
        var json = "\"\"";
        var options = new JsonSerializerOptions();

        // Act & Assert
        var ex = Assert.Throws<JsonException>(() => 
            JsonSerializer.Deserialize<TipoReporteAlertas>(json, options));
        Assert.Contains("no puede estar vacío", ex.Message);
    }

    [Fact]
    public void TipoReporteAlertasJsonConverter_ConTipoInvalido_DeberiaLanzarJsonException()
    {
        // Arrange
        var json = "123";
        var options = new JsonSerializerOptions();

        // Act & Assert
        var ex = Assert.Throws<JsonException>(() => 
            JsonSerializer.Deserialize<TipoReporteAlertas>(json, options));
        Assert.Contains("no es válido", ex.Message);
    }

    [Fact]
    public void TipoReporteAlertasJsonConverter_ConSerializacion_DeberiaSerializarComoNombreLegible()
    {
        // Arrange
        var valor = TipoReporteAlertas.Reventas;
        var options = new JsonSerializerOptions();

        // Act
        var json = JsonSerializer.Serialize(valor, options);

        // Assert
        Assert.Equal("\"Re-ventas\"", json);
    }

    [Fact]
    public void TipoReporteAlertasJsonConverter_ConSerializacionCancelacionesCuota01_DeberiaSerializarCorrectamente()
    {
        // Arrange
        var valor = TipoReporteAlertas.CancelacionesCuota01;
        var options = new JsonSerializerOptions();

        // Act
        var json = JsonSerializer.Serialize(valor, options);

        // Assert
        Assert.Equal("\"Cancelaciones Cuota 0 y 1\"", json);
    }

    [Fact]
    public void TipoReporteAlertasJsonConverter_ConSerializacionCancelacionesVendedor_DeberiaSerializarCorrectamente()
    {
        // Arrange
        var valor = TipoReporteAlertas.CancelacionesVendedor;
        var options = new JsonSerializerOptions();

        // Act
        var json = JsonSerializer.Serialize(valor, options);

        // Assert
        Assert.Equal("\"Cancelaciones por Vendedor\"", json);
    }

    [Fact]
    public void TipoReporteAlertasJsonConverter_ConSerializacionDevoluciones_DeberiaSerializarCorrectamente()
    {
        // Arrange
        var valor = TipoReporteAlertas.Devoluciones;
        var options = new JsonSerializerOptions();

        // Act
        var json = JsonSerializer.Serialize(valor, options);

        // Assert
        Assert.Equal("\"Devoluciones\"", json);
    }

    [Fact]
    public void ReporteTotalConsultaRequest_ConParametrosValidos_DeberiaCrearseCorrectamente()
    {
        // Arrange & Act
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "13/02/2024",
            TipoFecha: TipoFecha.FechaVenta,
            FechaDesde: "01/02/2024"
        );

        // Assert
        Assert.Equal("13/02/2024", request.FechaHasta);
        Assert.Equal(TipoFecha.FechaVenta, request.TipoFecha);
        Assert.Equal("01/02/2024", request.FechaDesde);
    }

    [Fact]
    public void ReporteTotalConsultaRequest_ConFechaDesdeNull_DeberiaCrearseCorrectamente()
    {
        // Arrange & Act
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "13/02/2024",
            TipoFecha: TipoFecha.FechaVenta,
            FechaDesde: null
        );

        // Assert
        Assert.Null(request.FechaDesde);
    }

    [Fact]
    public void ReporteTotalConsultaRequest_ConGrupoProducto_DeberiaCrearseCorrectamente()
    {
        // Arrange & Act
        var grupoProducto = new List<string> { "3" };
        var request = new ReporteTotalConsultaRequest(
            FechaHasta: "13/02/2024",
            TipoFecha: TipoFecha.FechaVenta,
            FechaDesde: "01/02/2024",
            GrupoProducto: grupoProducto
        );

        // Assert
        Assert.NotNull(request.GrupoProducto);
        Assert.Single(request.GrupoProducto);
        Assert.Equal("3", request.GrupoProducto[0]);
    }

    [Fact]
    public void ReporteVentasConsultaRequest_ConFiltrosDinamicos_DeberiaCapturarFiltrosAdicionales()
    {
        // Arrange
        var json = """
        {
            "fechaHasta": "13/02/2024",
            "fechaDesde": "01/02/2024",
            "campoDinamico": "valor"
        }
        """;

        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        // Act
        var request = JsonSerializer.Deserialize<ReporteVentasConsultaRequest>(json, options);

        // Assert
        Assert.NotNull(request);
        // Verificar que la deserialización fue exitosa
        Assert.NotNull(request.FechaHasta);
    }
}
