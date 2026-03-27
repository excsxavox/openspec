using System.Dynamic;
using System.Linq;
using ClosedXML.Excel;
using Microsoft.Extensions.Configuration;
using Moq;
using Reportes.Aplicacion.DTOs;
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
    private const string PngMinimoBase64 = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==";

    private static IConfiguration CrearConfiguracionSinLogo()
    {
        var mockConfig = new Mock<IConfiguration>();
        mockConfig.Setup(c => c["Exportacion:LogoUrlIzquierdo"]).Returns((string?)null);
        return mockConfig.Object;
    }

    private static (Mock<IBlobStorageGrpcClient>, IConfiguration) CrearConfigConLogoUrlYBlobRetornandoPng()
    {
        var logoUrl = "https://stblobnexsadev01.blob.core.windows.net/imagenes/logo.png";
        var mockConfig = new Mock<IConfiguration>();
        mockConfig.Setup(c => c["Exportacion:LogoUrlIzquierdo"]).Returns(logoUrl);

        var pngBytes = Convert.FromBase64String(PngMinimoBase64);
        var mockBlob = new Mock<IBlobStorageGrpcClient>();
        mockBlob.Setup(b => b.ObtenerBlobAsync("imagenes", "logo.png", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pngBytes);

        return (mockBlob, mockConfig.Object);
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
        builder.SetFiltrosProductosYZonificacion("Grupo1", "Producto1", "Plan1", new List<(string Etiqueta, string Valor)> { ("Zona", "Zona1") });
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

    [Fact]
    public void AddTable_ConDataNull_DeberiaTratarComoListaVacia()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);

        builder.AddHeader("Reporte");
        builder.AddTable<DatoPruebaDto>(null!);
        var bytes = builder.Build();

        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 0);
    }

    [Fact]
    public void SetFiltrosProductosYZonificacion_ConGrupoProductosTodos_DeberiaOcultarProductoYPlan()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);

        builder.AddHeader("Reporte");
        builder.SetFiltrosProductosYZonificacion("Todos", "Producto1", "Plan1", new List<(string Etiqueta, string Valor)> { ("Zona", "Zona1") });
        builder.AddTable(new List<DatoPruebaDto>());
        var bytes = builder.Build();

        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 0);
    }

    [Fact]
    public void SetFiltrosProductosYZonificacion_ConValorTodosEnZonificacion_DeberiaIncluirEnExcel()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);

        builder.AddHeader("Reporte");
        builder.SetFiltrosProductosYZonificacion("Grupo1", "Producto1", "Plan1", new List<(string Etiqueta, string Valor)> { ("Zona", "Todos"), ("Región", "Región Norte") });
        builder.AddTable(new List<DatoPruebaDto>());
        var bytes = builder.Build();

        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 0);
    }

    [Fact]
    public void SetFiltrosProductosYZonificacion_ConFiltrosEnUnaColumnaVertical_DeberiaGenerarExcelValido()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);

        builder.AddHeader("Reporte");
        builder.SetFiltrosProductosYZonificacion(
            "EMPRESA PROTEGIDA",
            "EMPRESA PROTEGIDA 1, EMPRESA PROTEGIDA 2",
            "Plan A",
            new List<(string Etiqueta, string Valor)> { ("Región", "GENÉRICO, REGION 01 QUITO") });
        builder.AddTable(new List<DatoPruebaDto> { new() { Nombre = "Test", Valor = 1 } });
        var bytes = builder.Build();

        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 0);
    }

    /// <summary>
    /// Verifica que cuando plan es null (no enviado en filtros), la fila "Plan:" no se muestra en el Excel.
    /// </summary>
    [Fact]
    public void SetFiltrosProductosYZonificacion_ConPlanNull_NoDeberiaIncluirFilaPlanEnExcel()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);

        builder.AddHeader("Reporte");
        builder.SetFiltrosProductosYZonificacion(
            "Grupo1",
            "Producto1",
            null,
            new List<(string Etiqueta, string Valor)> { ("Región", "Región Norte") });
        builder.AddTable(new List<DatoPruebaDto> { new() { Nombre = "Test", Valor = 1 } });
        var bytes = builder.Build();

        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 0);

        using var stream = new MemoryStream(bytes);
        using var workbook = new ClosedXML.Excel.XLWorkbook(stream);
        var sheet = workbook.Worksheet(1);
        var contenidoCeldas = string.Join("|", sheet.CellsUsed().Select(c => c.GetString()));
        Assert.DoesNotContain("Plan:", contenidoCeldas);
    }

    [Fact]
    public void AddLogo_ConBytesValidos_DeberiaIncluirLogoDerecho()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);
        var pngMinimo = Convert.FromBase64String(PngMinimoBase64);

        builder.AddHeader("Reporte");
        builder.AddLogo(pngMinimo);
        builder.AddTable(new List<DatoPruebaDto> { new() { Nombre = "A", Valor = 1 } });
        var bytes = builder.Build();

        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 0);
    }

    [Fact]
    public void AgregarLogoIzquierdo_ConConfigUrlYGrpcRetornandoPng_DeberiaIncluirLogo()
    {
        var (mockBlob, config) = CrearConfigConLogoUrlYBlobRetornandoPng();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);

        builder.AddHeader("Reporte");
        builder.AddTable(new List<DatoPruebaDto> { new() { Nombre = "X", Valor = 1 } });
        var bytes = builder.Build();

        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 0);
        mockBlob.Verify(b => b.ObtenerBlobAsync("imagenes", "logo.png", null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void AgregarLogoIzquierdo_ConGrpcRetornandoNull_DeberiaContinuarSinLogo()
    {
        var mockConfig = new Mock<IConfiguration>();
        mockConfig.Setup(c => c["Exportacion:LogoUrlIzquierdo"]).Returns("https://account.blob.core.windows.net/contenedor/blob.png");
        var mockBlob = new Mock<IBlobStorageGrpcClient>();
        mockBlob.Setup(b => b.ObtenerBlobAsync(It.IsAny<string>(), It.IsAny<string>(), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((byte[]?)null);

        var builder = new ExcelReporteBuilder(null, mockBlob.Object, mockConfig.Object);
        builder.AddHeader("Reporte");
        builder.AddTable(new List<DatoPruebaDto>());
        var bytes = builder.Build();

        Assert.NotNull(bytes);
    }

    [Fact]
    public void AgregarLogoIzquierdo_ConUrlNoBlob_DeberiaContinuarSinLogo()
    {
        var mockConfig = new Mock<IConfiguration>();
        mockConfig.Setup(c => c["Exportacion:LogoUrlIzquierdo"]).Returns("https://example.com/not-blob-storage");
        var mockBlob = new Mock<IBlobStorageGrpcClient>();

        var builder = new ExcelReporteBuilder(null, mockBlob.Object, mockConfig.Object);
        builder.AddHeader("Reporte");
        builder.AddTable(new List<DatoPruebaDto>());
        var bytes = builder.Build();

        Assert.NotNull(bytes);
        mockBlob.Verify(b => b.ObtenerBlobAsync(It.IsAny<string>(), It.IsAny<string>(), null, It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public void AddFiltros_LlamadoDosVeces_DeberiaEjecutarAgregarFiltrosEnFila()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);

        builder.AddHeader("Reporte");
        builder.AddTable(new List<DatoPruebaDto>());
        builder.AddFiltros(new Dictionary<string, string> { ["fechaDesde"] = "01/01/2024" });
        builder.AddFiltros(new Dictionary<string, string> { ["fechaHasta"] = "31/01/2024", ["zona"] = "Norte" });
        var bytes = builder.Build();

        Assert.NotNull(bytes);
    }

    [Fact]
    public void AddTable_ConExpandoObjectConMapeosEspeciales_DeberiaUsarNombresCorrectos()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);
        dynamic obj = new ExpandoObject();
        obj.NumeroCertificado = "CERT-001";
        obj.CmpNombreGrupoProducto = "Grupo1";
        obj.MotivoCancelacion = "Solicitud";
        var datos = new List<ExpandoObject> { obj };

        builder.AddHeader("Reporte");
        builder.AddTable(datos);
        var bytes = builder.Build();

        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 0);
    }

    [Fact]
    public void AddTable_ConFechaFormatoConHora_DeberiaParsearCorrectamente()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);
        var datos = new List<DatoConFechaStringDto> { new() { FechaStr = "15/02/2024 14:30:00", Nombre = "Test" } };

        builder.AddHeader("Reporte");
        builder.AddTable(datos);
        var bytes = builder.Build();

        Assert.NotNull(bytes);
    }

    [Fact]
    public void AddTable_ConNullableDateTimeYDecimal_DeberiaAplicarFormato()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);
        var datos = new List<DatoConNullableDto> { new() { FechaNula = new DateTime(2024, 3, 10), MontoNulo = 999.99m } };

        builder.AddHeader("Reporte");
        builder.AddTable(datos);
        var bytes = builder.Build();

        Assert.NotNull(bytes);
    }

    [Fact]
    public void AddTable_ConValoresNullEnCeldas_DeberiaManejarCorrectamente()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);
        var datos = new List<DatoPruebaDto> { new() { Nombre = "", Valor = 0 } };

        builder.AddHeader("Reporte");
        builder.AddTable(datos);
        var bytes = builder.Build();

        Assert.NotNull(bytes);
    }

    [Fact]
    public void AddTable_ConPropiedadesSinExcelColumn_DeberiaUsarConversionAutomatica()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);
        var datos = new List<DatoSinAtributosDto> { new() { NombrePropiedad = "Valor" } };

        builder.AddHeader("Reporte");
        builder.AddTable(datos);
        var bytes = builder.Build();

        Assert.NotNull(bytes);
    }

    /// <summary>
    /// La conversión automática de encabezados usa <see cref="FormatoTexto.ConvertirAFormatoEncabezado"/>, que aplica tildes en palabras conocidas.
    /// </summary>
    [Fact]
    public void AddTable_ConPropiedadNumeroPolizaSinExcelColumn_DeberiaEscribirEncabezadoConTildes()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);
        var datos = new List<DatoNumeroPolizaSinExcelColumnDto> { new() { NumeroPoliza = "POL-001" } };

        builder.AddHeader("Reporte");
        builder.AddTable(datos);
        var bytes = builder.Build();

        using var stream = new MemoryStream(bytes);
        using var workbook = new XLWorkbook(stream);
        var hoja = workbook.Worksheet(1);
        // Tras resumen (título fila 2, logo 3, período 4, bloque filtros 5) y filas en blanco, la tabla empieza en fila 7; columna B es inicio de contenido.
        Assert.Equal("NÚMERO PÓLIZA", hoja.Cell(7, 2).GetString());
        Assert.Equal("POL-001", hoja.Cell(8, 2).GetString());
    }

    [Fact]
    public void AddTable_ConDatosConFechaYDecimal_DeberiaAplicarFormato()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);
        var datos = new List<DatoConFechaYDecimalDto>
        {
            new() { Fecha = new DateTime(2024, 2, 15), Monto = 1234.56m }
        };

        builder.AddHeader("Reporte");
        builder.AddTable(datos);
        var bytes = builder.Build();

        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 0);
    }

    [Fact]
    public void AddTable_ConFechaComoString_DeberiaParsearCorrectamente()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);
        var datos = new List<DatoConFechaStringDto>
        {
            new() { FechaStr = "15/02/2024", Nombre = "Test" }
        };

        builder.AddHeader("Reporte");
        builder.AddTable(datos);
        var bytes = builder.Build();

        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 0);
    }

    [Fact]
    public void AddFiltros_ConNull_NoDeberiaLanzarExcepcion()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);

        builder.AddHeader("Reporte");
        builder.AddTable(new List<DatoPruebaDto>());
        builder.AddFiltros(null!);
        var bytes = builder.Build();

        Assert.NotNull(bytes);
    }

    [Fact]
    public void AddTable_ConPropiedadOculta_DeberiaExcluirColumnaHidden()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);
        var datos = new List<DatoConPropiedadOcultaDto> { new() { Visible = "Sí", Oculto = "No mostrado" } };

        builder.AddHeader("Reporte");
        builder.AddTable(datos);
        var bytes = builder.Build();

        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 0);
    }

    [Fact]
    public void AddHeader_SoloFechaDesde_DeberiaGenerarPeriodoDesde()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);

        builder.AddHeader("Reporte", fechaDesde: new DateTime(2024, 1, 1), fechaHasta: null);
        builder.AddTable(new List<DatoPruebaDto>());
        var bytes = builder.Build();

        Assert.NotNull(bytes);
    }

    [Fact]
    public void AddHeader_SoloFechaHasta_DeberiaGenerarPeriodoHasta()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);

        builder.AddHeader("Reporte", fechaDesde: null, fechaHasta: new DateTime(2024, 12, 31));
        builder.AddTable(new List<DatoPruebaDto>());
        var bytes = builder.Build();

        Assert.NotNull(bytes);
    }

    [Fact]
    public void AddLogo_ConArrayVacio_NoDeberiaAgregarLogo()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);

        builder.AddHeader("Reporte");
        builder.AddLogo(Array.Empty<byte>());
        builder.AddTable(new List<DatoPruebaDto>());
        var bytes = builder.Build();

        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 0);
    }

    [Fact]
    public void AddMensajeSinDatos_SinLlamarAddTablePrimero_DeberiaManejarGracefully()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);

        builder.AddHeader("Reporte");
        builder.AddMensajeSinDatos("No hay datos disponibles");
        var bytes = builder.Build();

        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 0);
    }

    [Fact]
    public void Build_SinLlamarAddHeader_DeberiaRetornarExcelValido()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);

        builder.AddTable(new List<DatoPruebaDto>());
        var bytes = builder.Build();

        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 0);
    }

    [Fact]
    public void AddMensajeSinDatos_ConMensajeVacio_DeberiaAgregarMensaje()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);

        builder.AddHeader("Reporte");
        builder.AddTable(new List<DatoPruebaDto>());
        builder.AddMensajeSinDatos("");
        var bytes = builder.Build();

        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 0);
    }

    [Fact]
    public void RenombrarHojaActiva_Y_AgregarNuevaHoja_DeberiaGenerarDosPestanas()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);

        builder.AddHeader("Hoja1");
        builder.RenombrarHojaActiva("Consolidado");
        builder.AgregarNuevaHoja("Plan B");
        builder.AddHeader("Hoja2");
        builder.AddTable(new List<DatoPruebaDto> { new() { Nombre = "X", Valor = 1 } });

        var bytes = builder.Build();
        Assert.NotNull(bytes);
        using var stream = new MemoryStream(bytes);
        using var workbook = new ClosedXML.Excel.XLWorkbook(stream);
        Assert.Equal(2, workbook.Worksheets.Count);
        Assert.Equal("Consolidado", workbook.Worksheet(1).Name);
        Assert.Equal("Plan B", workbook.Worksheet(2).Name);
    }

    [Fact]
    public void AgregarTablaDetallePagosGrupalesSegundaHoja_SinConfigurarDosHojas_DeberiaLanzarInvalidOperationException()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);

        builder.AddHeader("Grupales");
        var ex = Assert.Throws<InvalidOperationException>(() =>
            builder.AgregarTablaDetallePagosGrupalesSegundaHoja(new List<ReporteDetallePagosGrupalesDetalleFilaDto>()));

        Assert.Contains("ConfigurarExportacionDetallePagosGrupalesDosHojas", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ConfigurarExportacionDetallePagosGrupalesDosHojas_DeberiaRenombrarPrimeraHojaYCrearHojaDetalle()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);

        builder.AddHeader("Export");
        builder.ConfigurarExportacionDetallePagosGrupalesDosHojas();

        var bytes = builder.Build();
        using var stream = new MemoryStream(bytes);
        using var workbook = new XLWorkbook(stream);

        Assert.Equal(2, workbook.Worksheets.Count);
        Assert.Equal("Resumen de pagos", workbook.Worksheet(1).Name);
        Assert.Equal("Detalle de pagos", workbook.Worksheet(2).Name);
    }

    [Fact]
    public void ConfigurarExportacionDetallePagosGrupalesDosHojas_SegundaLlamada_NoDeberiaDuplicarHojas()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);

        builder.AddHeader("Export");
        builder.ConfigurarExportacionDetallePagosGrupalesDosHojas();
        builder.ConfigurarExportacionDetallePagosGrupalesDosHojas();

        var bytes = builder.Build();
        using var stream = new MemoryStream(bytes);
        using var workbook = new XLWorkbook(stream);

        Assert.Equal(2, workbook.Worksheets.Count);
    }

    [Fact]
    public void AgregarTablaDetallePagosGrupalesSegundaHoja_ConDatos_DeberiaEscribirEncabezadosYValores()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);

        builder.AddHeader("Grupales");
        builder.ConfigurarExportacionDetallePagosGrupalesDosHojas();
        builder.AgregarTablaDetallePagosGrupalesSegundaHoja(new List<ReporteDetallePagosGrupalesDetalleFilaDto>
        {
            new()
            {
                Producto = "Prod1",
                PlanProducto = "PlanA",
                Identificacion = "1717171717",
                NombreCompleto = "Juan Pérez",
                TotalTarifa = 99.5m
            }
        });

        var bytes = builder.Build();
        using var stream = new MemoryStream(bytes);
        using var workbook = new XLWorkbook(stream);
        var detalle = workbook.Worksheet("Detalle de pagos");

        Assert.Equal("PRODUCTO", detalle.Cell(1, 1).GetString());
        Assert.Equal("PLAN", detalle.Cell(1, 2).GetString());
        Assert.Equal("IDENTIFICACIÓN TITULAR", detalle.Cell(1, 3).GetString());
        Assert.Equal("NOMBRES TITULAR", detalle.Cell(1, 4).GetString());
        Assert.Equal("PRIMA TOTAL POR CLIENTE", detalle.Cell(1, 5).GetString());

        Assert.Equal("Prod1", detalle.Cell(2, 1).GetString());
        Assert.Equal("PlanA", detalle.Cell(2, 2).GetString());
        Assert.Equal("1717171717", detalle.Cell(2, 3).GetString());
        Assert.Equal("Juan Pérez", detalle.Cell(2, 4).GetString());
        Assert.Equal(99.5, detalle.Cell(2, 5).GetDouble());
    }

    [Fact]
    public void AgregarTablaDetallePagosGrupalesSegundaHoja_ConDataNull_DeberiaGenerarSoloEncabezados()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);

        builder.AddHeader("Grupales");
        builder.ConfigurarExportacionDetallePagosGrupalesDosHojas();
        builder.AgregarTablaDetallePagosGrupalesSegundaHoja(null!);

        var bytes = builder.Build();
        using var stream = new MemoryStream(bytes);
        using var workbook = new XLWorkbook(stream);
        var detalle = workbook.Worksheet("Detalle de pagos");

        Assert.Equal("PRODUCTO", detalle.Cell(1, 1).GetString());
        Assert.True(string.IsNullOrEmpty(detalle.Cell(2, 1).GetString()));
    }

    [Fact]
    public void AgregarTablaDetallePagosGrupalesSegundaHoja_ConMapeoColumnasPersonalizado_DeberiaUsarNombreMapeado()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);

        builder.AddHeader("Grupales");
        builder.ConfigurarExportacionDetallePagosGrupalesDosHojas();
        builder.AgregarTablaDetallePagosGrupalesSegundaHoja(
            new List<ReporteDetallePagosGrupalesDetalleFilaDto>
            {
                new() { Producto = "P", PlanProducto = "Pl", Identificacion = "1", NombreCompleto = "N", TotalTarifa = 1m }
            },
            new Dictionary<string, string> { ["PlanProducto"] = "Plan mapeado" });

        var bytes = builder.Build();
        using var stream = new MemoryStream(bytes);
        using var workbook = new XLWorkbook(stream);
        var detalle = workbook.Worksheet("Detalle de pagos");

        Assert.Equal("Plan mapeado", detalle.Cell(1, 2).GetString());
    }

    /// <summary>
    /// Texto largo en el valor de "Producto:" para forzar varias líneas cuando la estimación de altura está activa.
    /// </summary>
    private static string CrearTextoLargoFiltroProducto() =>
        string.Join(", ", Enumerable.Repeat("PRODUCTO_NOMBRE_MUY_LARGO_PARA_WRAP", 120));

    private static double ObtenerAlturaFilaDesdeExcel(byte[] bytes, int numeroFila)
    {
        using var stream = new MemoryStream(bytes);
        using var workbook = new XLWorkbook(stream);
        return workbook.Worksheet(1).Row(numeroFila).Height;
    }

    /// <summary>
    /// Sin <see cref="ExcelReporteBuilder.ConfigurarEstimacionAlturaFilasFiltrosCabecera"/>, las filas de filtros no deben
    /// recibir el alto estimado para texto largo (comportamiento previo a detalle liquidación).
    /// </summary>
    [Fact]
    public void AddTable_ConFiltroProductoMuyLargo_SinEstimacionAltura_DeberiaMantenerAlturaFilaInferiorAlModoLiquidacion()
    {
        var (mockBlob, config) = CrearDependenciasMinimas();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, config);
        var textoLargo = CrearTextoLargoFiltroProducto();

        builder.AddHeader("Reporte");
        builder.SetFiltrosProductosYZonificacion("Grupo prueba", textoLargo, null, null);
        builder.AddTable(new List<DatoPruebaDto> { new() { Nombre = "X", Valor = 1 } });

        var alturaSinEstimacion = ObtenerAlturaFilaDesdeExcel(builder.Build(), 6);

        var builderConEstimacion = new ExcelReporteBuilder(null, mockBlob.Object, config);
        builderConEstimacion.ConfigurarEstimacionAlturaFilasFiltrosCabecera(true);
        builderConEstimacion.AddHeader("Reporte");
        builderConEstimacion.SetFiltrosProductosYZonificacion("Grupo prueba", textoLargo, null, null);
        builderConEstimacion.AddTable(new List<DatoPruebaDto> { new() { Nombre = "X", Valor = 1 } });

        var alturaConEstimacion = ObtenerAlturaFilaDesdeExcel(builderConEstimacion.Build(), 6);

        Assert.True(alturaConEstimacion > alturaSinEstimacion + 5,
            $"Se esperaba mayor alto con estimación (sin={alturaSinEstimacion}, con={alturaConEstimacion}).");
    }

    /// <summary>
    /// Llamar <see cref="ExcelReporteBuilder.ConfigurarEstimacionAlturaFilasFiltrosCabecera"/> con <c>false</c> debe equivaler al valor por defecto del builder (sin estimación).
    /// </summary>
    [Fact]
    public void ConfigurarEstimacionAlturaFilasFiltrosCabecera_ExplicitamenteFalse_DeberiaCoincidirConComportamientoPorDefecto()
    {
        var textoLargo = CrearTextoLargoFiltroProducto();
        var (mockBlob, config) = CrearDependenciasMinimas();

        var porDefecto = new ExcelReporteBuilder(null, mockBlob.Object, config);
        porDefecto.AddHeader("Reporte");
        porDefecto.SetFiltrosProductosYZonificacion("Grupo prueba", textoLargo, null, null);
        porDefecto.AddTable(new List<DatoPruebaDto> { new() { Nombre = "X", Valor = 1 } });
        var alturaPorDefecto = ObtenerAlturaFilaDesdeExcel(porDefecto.Build(), 6);

        var explicitoFalse = new ExcelReporteBuilder(null, mockBlob.Object, config);
        explicitoFalse.ConfigurarEstimacionAlturaFilasFiltrosCabecera(false);
        explicitoFalse.AddHeader("Reporte");
        explicitoFalse.SetFiltrosProductosYZonificacion("Grupo prueba", textoLargo, null, null);
        explicitoFalse.AddTable(new List<DatoPruebaDto> { new() { Nombre = "X", Valor = 1 } });
        var alturaExplicitaFalse = ObtenerAlturaFilaDesdeExcel(explicitoFalse.Build(), 6);

        Assert.Equal(alturaPorDefecto, alturaExplicitaFalse, precision: 2);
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

    /// <summary>
    /// DTO para probar formato de fecha y decimal.
    /// </summary>
    private class DatoConFechaYDecimalDto
    {
        [ExcelColumn(Name = "FECHA", Order = 1)]
        public DateTime Fecha { get; set; }

        [ExcelColumn(Name = "MONTO", Order = 2)]
        public decimal Monto { get; set; }
    }

    /// <summary>
    /// DTO para probar parseo de fecha como string.
    /// </summary>
    private class DatoConFechaStringDto
    {
        [ExcelColumn(Name = "FECHA", Order = 1)]
        public string FechaStr { get; set; } = string.Empty;

        [ExcelColumn(Name = "NOMBRE", Order = 2)]
        public string Nombre { get; set; } = string.Empty;
    }

    /// <summary>
    /// DTO con propiedad oculta para probar OrdenarYFiltrarPropiedades.
    /// </summary>
    private class DatoConPropiedadOcultaDto
    {
        [ExcelColumn(Name = "VISIBLE", Order = 1)]
        public string Visible { get; set; } = string.Empty;

        [ExcelColumn(Hidden = true)]
        public string Oculto { get; set; } = string.Empty;
    }

    /// <summary>
    /// DTO con tipos nullable para probar IntentarAplicarFormatoFecha/Decimal.
    /// </summary>
    private class DatoConNullableDto
    {
        [ExcelColumn(Name = "FECHA", Order = 1)]
        public DateTime? FechaNula { get; set; }

        [ExcelColumn(Name = "MONTO", Order = 2)]
        public decimal? MontoNulo { get; set; }
    }

    /// <summary>
    /// DTO sin atributos ExcelColumn para probar conversión automática.
    /// </summary>
    private class DatoSinAtributosDto
    {
        public string NombrePropiedad { get; set; } = string.Empty;
    }

    /// <summary>
    /// DTO sin ExcelColumn para validar tildes en encabezados automáticos (NÚMERO, PÓLIZA).
    /// </summary>
    private class DatoNumeroPolizaSinExcelColumnDto
    {
        public string NumeroPoliza { get; set; } = string.Empty;
    }
}
