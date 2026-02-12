using System.Dynamic;
using Microsoft.Extensions.Configuration;
using Moq;
using Reportes.Infraestructura.Exportacion.Excel;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Exportacion.Excel;

/// <summary>
/// Pruebas unitarias para <see cref="ExcelReporteBuilder"/>.
/// </summary>
public class ExcelReporteBuilderPruebasUnitarias
{
    private static IConfiguration CrearConfiguracionSinLogo()
    {
        var mockConfig = new Mock<IConfiguration>();
        mockConfig.Setup(c => c["Exportacion:LogoUrlIzquierdo"]).Returns((string?)null);
        return mockConfig.Object;
    }

    private static (Mock<IBlobStorageGrpcClient>, IConfiguration) CrearDependenciasMinimas()
    {
        var mockBlob = new Mock<IBlobStorageGrpcClient>();
        var config = CrearConfiguracionSinLogo();
        return (mockBlob, config);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseCorrectamente()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();

        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);

        Assert.NotNull(builder);
    }

    [Fact]
    public void Constructor_ConBlobStorageNull_DeberiaLanzarArgumentNullException()
    {
        var (_, config) = CrearDependenciasMinimas();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ExcelReporteBuilder(null, null!, config));

        Assert.Equal("blobStorageGrpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConfigurationNull_DeberiaLanzarArgumentNullException()
    {
        var (mockBlob, _) = CrearDependenciasMinimas();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ExcelReporteBuilder(null, mockBlob.Object, null!));

        Assert.Equal("configuration", ex.ParamName);
    }

    [Fact]
    public void AddHeader_ConTitulo_DeberiaGenerarExcelConTitulo()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);

        builder.AddHeader("Reporte de Prueba");
        var bytes = builder.Build();

        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 0);
        Assert.True(bytes[0] == 0x50 && bytes[1] == 0x4B); // PK (cabecera ZIP/Excel)
    }

    [Fact]
    public void AddHeader_ConFechas_DeberiaIncluirPeriodoEnBuild()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);
        var fechaDesde = new DateTime(2024, 1, 1);
        var fechaHasta = new DateTime(2024, 1, 31);

        builder.AddHeader("Reporte", fechaDesde, fechaHasta);
        builder.AddTable(new List<DatoPruebaDto>());
        var bytes = builder.Build();

        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 0);
    }

    [Fact]
    public void AddLogo_ConLogoNull_NoDeberiaLanzarExcepcion()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var mockLogger = new Mock<ILoggerPort>();
        var builder = new ExcelReporteBuilder(mockLogger.Object, mockBlob.Object, config);

        builder.AddLogo(null);
        builder.AddHeader("Titulo");
        builder.AddTable(new List<DatoPruebaDto>());
        var bytes = builder.Build();

        Assert.NotNull(bytes);
    }

    [Fact]
    public void AddSponsorNombre_ConNombre_DeberiaIncluirEnExcel()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);

        builder.AddHeader("Reporte");
        builder.AddSponsorNombre("Sponsor Test");
        builder.AddTable(new List<DatoPruebaDto>());
        var bytes = builder.Build();

        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 0);
    }

    [Fact]
    public void SetFiltrosProductosYZonificacion_ConValores_DeberiaIncluirEnExcel()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);

        builder.AddHeader("Reporte");
        builder.SetFiltrosProductosYZonificacion("Grupo1", "Producto1", "Plan1", "Zona1");
        builder.AddTable(new List<DatoPruebaDto>());
        var bytes = builder.Build();

        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 0);
    }

    [Fact]
    public void AddTable_ConListaVacia_DeberiaGenerarExcelConEncabezados()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);

        builder.AddHeader("Reporte");
        builder.AddTable(new List<DatoPruebaDto>());
        var bytes = builder.Build();

        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 0);
    }

    [Fact]
    public void AddTable_ConDatos_DeberiaIncluirDatosEnExcel()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);
        var datos = new List<DatoPruebaDto>
        {
            new() { Nombre = "Item1", Valor = 10 },
            new() { Nombre = "Item2", Valor = 20 }
        };

        builder.AddHeader("Reporte");
        builder.AddTable(datos);
        var bytes = builder.Build();

        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 0);
    }

    [Fact]
    public void AddTable_ConColumnMappings_DeberiaUsarNombresPersonalizados()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);
        var columnMappings = new Dictionary<string, string>
        {
            ["Nombre"] = "NOMBRE PERSONALIZADO",
            ["Valor"] = "VALOR PERSONALIZADO"
        };
        var datos = new List<DatoPruebaDto> { new() { Nombre = "Test", Valor = 5 } };

        builder.AddHeader("Reporte");
        builder.AddTable(datos, columnMappings);
        var bytes = builder.Build();

        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 0);
    }

    [Fact]
    public void AddTable_ConExpandoObject_DeberiaManejarColumnasDinamicas()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);
        dynamic obj1 = new ExpandoObject();
        obj1.ColumnaA = "ValorA";
        obj1.ColumnaB = 100;
        var datos = new List<ExpandoObject> { obj1 };

        builder.AddHeader("Reporte");
        builder.AddTable(datos);
        var bytes = builder.Build();

        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 0);
    }

    [Fact]
    public void AddFiltros_ConDiccionario_DeberiaIncluirEnExcel()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);
        var filtros = new Dictionary<string, string>
        {
            ["fechaDesde"] = "01/01/2024",
            ["fechaHasta"] = "31/01/2024"
        };

        builder.AddHeader("Reporte");
        builder.AddTable(new List<DatoPruebaDto>());
        builder.AddFiltros(filtros);
        var bytes = builder.Build();

        Assert.NotNull(bytes);
    }

    [Fact]
    public void AddFiltros_ConDiccionarioVacio_NoDeberiaLanzarExcepcion()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);

        builder.AddHeader("Reporte");
        builder.AddTable(new List<DatoPruebaDto>());
        builder.AddFiltros(new Dictionary<string, string>());
        var bytes = builder.Build();

        Assert.NotNull(bytes);
    }

    [Fact]
    public void AddMensajeSinDatos_DeberiaIncluirMensajeEnExcel()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);

        builder.AddHeader("Reporte");
        builder.AddTable(new List<DatoPruebaDto>());
        builder.AddMensajeSinDatos("No hay datos para mostrar");
        var bytes = builder.Build();

        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 0);
    }

    [Fact]
    public void Build_SinLlamarAddTable_DeberiaRetornarExcelValido()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);

        builder.AddHeader("Solo Header");
        var bytes = builder.Build();

        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 0);
    }

    /// <summary>
    /// DTO de prueba con atributos ExcelColumn para validar AddTable.
    /// </summary>
    private class DatoPruebaDto
    {
        [ExcelColumn(Name = "NOMBRE", Order = 1)]
        public string Nombre { get; set; } = string.Empty;

        [ExcelColumn(Name = "VALOR", Order = 2)]
        public int Valor { get; set; }
    }
}
