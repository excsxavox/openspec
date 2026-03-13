using ClosedXML.Excel;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Infraestructura.Servicios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ExportarVentasExcelServicio"/>.
/// </summary>
public class ExportarVentasExcelServicioPruebasUnitarias
{
    private const int ColumnaInicioContenido = 2;
    private const int FilaEncabezadosSinFiltros = 5;
    private const int FilaDatosSinFiltros = 6;

    [Fact]
    public async Task GenerarExcelAsync_ConListaVacia_DeberiaGenerarExcelConHeaderYEncabezadosEstandar()
    {
        var servicio = new ExportarVentasExcelServicio();
        var ventas = Array.Empty<VentaConClienteDto>();

        var stream = await servicio.GenerarExcelAsync(ventas, null);

        Assert.NotNull(stream);
        Assert.True(stream.Length > 0);

        using var workbook = new XLWorkbook(stream);
        var worksheet = workbook.Worksheet("Ventas");
        Assert.NotNull(worksheet);

        Assert.Equal("Reporte de Ventas", worksheet.Cell(2, ColumnaInicioContenido).GetString());

        var encabezados = new[] { "Grupo de producto", "Producto", "Plan", "Fecha", "Sucursal", "ID Vendedor", "Nombre Vendedor", "ID Cliente", "Nombre Cliente" };
        for (var i = 0; i < encabezados.Length; i++)
        {
            Assert.Equal(encabezados[i], worksheet.Cell(FilaEncabezadosSinFiltros, ColumnaInicioContenido + i).GetString());
        }
    }

    [Fact]
    public async Task GenerarExcelAsync_ConVentasCompletadas_DeberiaUsarLayoutCompletadasConEstadoTipoDeVentaYMontoPago()
    {
        var servicio = new ExportarVentasExcelServicio();
        var venta = CrearVentaCompletada(estado: "Completado", tipoDeVenta: "Nueva", montoPago: 1250.50m);
        var ventas = new[] { venta };

        var stream = await servicio.GenerarExcelAsync(ventas);

        using var workbook = new XLWorkbook(stream);
        var worksheet = workbook.Worksheet("Ventas");
        Assert.NotNull(worksheet);

        // Encabezados layout completadas (Sucursal, Producto, Plan, Fecha, ID Vendedor, Nombre Vendedor, ID Asegurado, Nombre Asegurado, Empresa, Estado, Tipo de Venta, Monto Pago)
        Assert.Equal("Sucursal", worksheet.Cell(FilaEncabezadosSinFiltros, ColumnaInicioContenido).GetString());
        Assert.Equal("Empresa", worksheet.Cell(FilaEncabezadosSinFiltros, ColumnaInicioContenido + 8).GetString());
        Assert.Equal("Estado", worksheet.Cell(FilaEncabezadosSinFiltros, ColumnaInicioContenido + 9).GetString());
        Assert.Equal("Tipo de Venta", worksheet.Cell(FilaEncabezadosSinFiltros, ColumnaInicioContenido + 10).GetString());
        Assert.Equal("Monto Pago", worksheet.Cell(FilaEncabezadosSinFiltros, ColumnaInicioContenido + 11).GetString());

        // Datos fila 6
        Assert.Equal("Completado", worksheet.Cell(FilaDatosSinFiltros, ColumnaInicioContenido + 9).GetString());
        Assert.Equal("Nueva", worksheet.Cell(FilaDatosSinFiltros, ColumnaInicioContenido + 10).GetString());
        Assert.Equal(1250.50m, worksheet.Cell(FilaDatosSinFiltros, ColumnaInicioContenido + 11).GetValue<decimal>());
    }

    [Fact]
    public async Task GenerarExcelAsync_ConVentasPendientes_DeberiaUsarLayout9ColumnasSinEstadoTipoDeVentaYMontoPago()
    {
        var servicio = new ExportarVentasExcelServicio();
        var venta = CrearVentaEstandar(estado: "Pendiente", tipoDeVenta: "Renovación", montoPago: 890.25m);
        var ventas = new[] { venta };

        var stream = await servicio.GenerarExcelAsync(ventas);

        using var workbook = new XLWorkbook(stream);
        var worksheet = workbook.Worksheet("Ventas");
        Assert.NotNull(worksheet);

        // Encabezados layout ventas pendientes (9 columnas, sin Estado, Tipo de Venta, Monto Pago)
        Assert.Equal("Grupo de producto", worksheet.Cell(FilaEncabezadosSinFiltros, ColumnaInicioContenido).GetString());
        Assert.Equal("Nombre Cliente", worksheet.Cell(FilaEncabezadosSinFiltros, ColumnaInicioContenido + 8).GetString());

        // Datos: Grupo, Producto, Plan, Fecha, Sucursal, ID Vendedor, Nombre Vendedor, ID Cliente, Nombre Cliente
        Assert.Equal("Grupo", worksheet.Cell(FilaDatosSinFiltros, ColumnaInicioContenido).GetString());
        Assert.Equal("Producto", worksheet.Cell(FilaDatosSinFiltros, ColumnaInicioContenido + 1).GetString());
        Assert.Equal("Cliente", worksheet.Cell(FilaDatosSinFiltros, ColumnaInicioContenido + 8).GetString());
    }

    [Fact]
    public async Task GenerarExcelAsync_ConMontoPagoNulo_DeberiaEscribirCeldaVacia()
    {
        var servicio = new ExportarVentasExcelServicio();
        var venta = CrearVentaCompletada(estado: "OK", tipoDeVenta: "Test", montoPago: null);
        var ventas = new[] { venta };

        var stream = await servicio.GenerarExcelAsync(ventas);

        using var workbook = new XLWorkbook(stream);
        var worksheet = workbook.Worksheet("Ventas");
        var celdaMonto = worksheet.Cell(FilaDatosSinFiltros, ColumnaInicioContenido + 11);
        Assert.True(celdaMonto.IsEmpty());
    }

    [Fact]
    public async Task GenerarExcelAsync_ConEstadoYTipoDeVentaNulos_DeberiaEscribirCeldasVacias()
    {
        var servicio = new ExportarVentasExcelServicio();
        var venta = CrearVentaCompletada(estado: null, tipoDeVenta: null, montoPago: 100m);
        var ventas = new[] { venta };

        var stream = await servicio.GenerarExcelAsync(ventas);

        using var workbook = new XLWorkbook(stream);
        var worksheet = workbook.Worksheet("Ventas");
        Assert.Equal(string.Empty, worksheet.Cell(FilaDatosSinFiltros, ColumnaInicioContenido + 9).GetString());
        Assert.Equal(string.Empty, worksheet.Cell(FilaDatosSinFiltros, ColumnaInicioContenido + 10).GetString());
    }

    [Fact]
    public async Task GenerarExcelAsync_ConVariasVentas_DeberiaIncluirTodasLasFilas()
    {
        var servicio = new ExportarVentasExcelServicio();
        var ventas = new[]
        {
            CrearVentaCompletada(estado: "Estado1", tipoDeVenta: "Tipo1", montoPago: 100m),
            CrearVentaCompletada(estado: "Estado2", tipoDeVenta: "Tipo2", montoPago: 200m),
        };

        var stream = await servicio.GenerarExcelAsync(ventas);

        using var workbook = new XLWorkbook(stream);
        var worksheet = workbook.Worksheet("Ventas");
        Assert.Equal("Estado1", worksheet.Cell(FilaDatosSinFiltros, ColumnaInicioContenido + 9).GetString());
        Assert.Equal("Estado2", worksheet.Cell(FilaDatosSinFiltros + 1, ColumnaInicioContenido + 9).GetString());
    }

    [Fact]
    public async Task GenerarExcelAsync_ConMezclaCompletadasYNoCompletadas_DeberiaUsarLayoutEstandar()
    {
        var servicio = new ExportarVentasExcelServicio();
        var ventas = new[]
        {
            CrearVentaCompletada(estado: "Completado", tipoDeVenta: "Nueva", montoPago: 500m),
            CrearVentaEstandar(estado: "Pendiente", tipoDeVenta: "Renovación", montoPago: 300m),
        };

        var stream = await servicio.GenerarExcelAsync(ventas);

        using var workbook = new XLWorkbook(stream);
        var worksheet = workbook.Worksheet("Ventas");
        // Al haber mezcla, usa layout estándar (12 columnas)
        Assert.Equal("Grupo de producto", worksheet.Cell(FilaEncabezadosSinFiltros, ColumnaInicioContenido).GetString());
    }

    [Fact]
    public async Task GenerarExcelAsync_ConFormatoFecha_DeberiaFormatearComoFecha()
    {
        var servicio = new ExportarVentasExcelServicio();
        var fecha = new DateTime(2025, 2, 18);
        var venta = CrearVentaCompletadaConFecha(fecha);
        var ventas = new[] { venta };

        var stream = await servicio.GenerarExcelAsync(ventas);

        using var workbook = new XLWorkbook(stream);
        var worksheet = workbook.Worksheet("Ventas");
        var celdaFecha = worksheet.Cell(FilaDatosSinFiltros, ColumnaInicioContenido + 3);
        Assert.Equal(fecha, celdaFecha.GetDateTime());
    }

    [Fact]
    public async Task GenerarExcelAsync_ConFiltrosAplicados_DeberiaIncluirSeccionFiltrosAplicados()
    {
        var servicio = new ExportarVentasExcelServicio();
        var venta = CrearVentaCompletada(estado: "OK", tipoDeVenta: "Test", montoPago: 100m);
        var filtros = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Estado"] = "COMPLETADO",
            ["Fecha venta desde"] = "18/02/2025"
        };

        var stream = await servicio.GenerarExcelAsync(new[] { venta }, filtros);

        using var workbook = new XLWorkbook(stream);
        var worksheet = workbook.Worksheet("Ventas");
        // Header título fila 2, logo fila 3 (col C), filtros desde fila 4 (col B) — sin texto "Filtros aplicados"
        Assert.Equal("Reporte de Ventas", worksheet.Cell(2, ColumnaInicioContenido).GetString());
        Assert.Equal("ESTADO:", worksheet.Cell(4, ColumnaInicioContenido).GetString());
        Assert.Equal("COMPLETADO", worksheet.Cell(4, ColumnaInicioContenido + 1).GetString());
        Assert.Equal("FECHA VENTA DESDE:", worksheet.Cell(5, ColumnaInicioContenido).GetString());
        Assert.Equal("18/02/2025", worksheet.Cell(5, ColumnaInicioContenido + 1).GetString());
    }

    [Fact]
    public async Task GenerarExcelAsync_ConCancelationToken_DeberiaCompletarSinLanzarExcepcion()
    {
        var servicio = new ExportarVentasExcelServicio();
        var cts = new CancellationTokenSource();
        var venta = CrearVentaCompletada(estado: "OK", tipoDeVenta: "Test", montoPago: 100m);

        var stream = await servicio.GenerarExcelAsync(new[] { venta }, null, null, cts.Token);

        Assert.NotNull(stream);
    }

    private static VentaConClienteDto CrearVentaCompletada(
        string? estado,
        string? tipoDeVenta,
        decimal? montoPago)
    {
        var idVenta = Guid.NewGuid();
        var idVendedor = Guid.NewGuid();
        var idCliente = Guid.NewGuid();
        var idJerarquia = Guid.NewGuid();
        var idLugar = Guid.NewGuid();
        return new VentaConClienteDto(
            IdVentas: idVenta,
            IdProducto: 1,
            NombreProducto: "Producto",
            FechaVenta: new DateTime(2025, 2, 18),
            FechaCreacion: new DateTime(2025, 2, 18),
            IdGrupoProducto: 1,
            NombreGrupoProducto: "Grupo",
            IdPlan: 1,
            NombrePlan: "Plan",
            IdVendedor: idVendedor,
            NombreVendedor: "Vendedor",
            Vendedor: new VendedorVentaDto(idVendedor, "Vendedor", "12345"),
            IdCliente: idCliente,
            NombreCliente: "Cliente",
            Cliente: new ClienteVentaDto(idCliente, "Cliente", null, "67890"),
            IdCatEstado: "COMPLETADO",
            Estado: estado,
            IdCatTipoMetodoPago: null,
            TipoDeCuenta: null,
            IdCatTipoVenta: null,
            TipoDeVenta: tipoDeVenta,
            MontoPago: montoPago,
            IdJerarquiaZona: idJerarquia,
            NombreJerarquiaZona: "Zona",
            JerarquiaZonificacion: null,
            Zonificacion: new ZonificacionVentaDto(idJerarquia, "Zona", null),
            IdLugar: idLugar,
            NombreLugar: "Sucursal Central",
            Lugar: new LugarVentaDto(idLugar, "Sucursal Central", idJerarquia, "Zona", null),
            Sucursal: "Sucursal Central",
            NumeroCertificado: null,
            CantidadDocumentos: 0);
    }

    private static VentaConClienteDto CrearVentaCompletadaConFecha(DateTime fecha)
    {
        return CrearVentaCompletada("OK", "Test", 100m) with { FechaVenta = fecha, FechaCreacion = fecha };
    }

    private static VentaConClienteDto CrearVentaEstandar(
        string? estado,
        string? tipoDeVenta,
        decimal? montoPago)
    {
        var idVenta = Guid.NewGuid();
        var idVendedor = Guid.NewGuid();
        var idCliente = Guid.NewGuid();
        var idJerarquia = Guid.NewGuid();
        var idLugar = Guid.NewGuid();
        return new VentaConClienteDto(
            IdVentas: idVenta,
            IdProducto: 1,
            NombreProducto: "Producto",
            FechaVenta: new DateTime(2025, 2, 18),
            FechaCreacion: new DateTime(2025, 2, 18),
            IdGrupoProducto: 1,
            NombreGrupoProducto: "Grupo",
            IdPlan: 1,
            NombrePlan: "Plan",
            IdVendedor: idVendedor,
            NombreVendedor: "Vendedor",
            Vendedor: new VendedorVentaDto(idVendedor, "Vendedor", "12345"),
            IdCliente: idCliente,
            NombreCliente: "Cliente",
            Cliente: new ClienteVentaDto(idCliente, "Cliente", null, "67890"),
            IdCatEstado: "PENDIENTE",
            Estado: estado,
            IdCatTipoMetodoPago: null,
            TipoDeCuenta: null,
            IdCatTipoVenta: null,
            TipoDeVenta: tipoDeVenta,
            MontoPago: montoPago,
            IdJerarquiaZona: idJerarquia,
            NombreJerarquiaZona: "Zona",
            JerarquiaZonificacion: null,
            Zonificacion: new ZonificacionVentaDto(idJerarquia, "Zona", null),
            IdLugar: idLugar,
            NombreLugar: "Sucursal",
            Lugar: new LugarVentaDto(idLugar, "Sucursal", idJerarquia, "Zona", null),
            Sucursal: "Sucursal",
            NumeroCertificado: null,
            CantidadDocumentos: 0);
    }
}
