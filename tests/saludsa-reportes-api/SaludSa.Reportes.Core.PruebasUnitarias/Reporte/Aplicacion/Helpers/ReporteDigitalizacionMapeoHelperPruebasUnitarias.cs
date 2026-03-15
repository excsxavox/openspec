using System.Text.Json;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="ReporteDigitalizacionMapeoHelper"/>.
/// </summary>
public class ReporteDigitalizacionMapeoHelperPruebasUnitarias
{
    #region MapearARequestEstándar

    [Fact]
    public void MapearARequestEstándar_ConRequestNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            ReporteDigitalizacionMapeoHelper.MapearARequestEstándar(null!));

        Assert.Equal("requestNuevo", ex.ParamName);
    }

    [Fact]
    public void MapearARequestEstándar_ConFechaHastaFaltante_DeberiaLanzarArgumentException()
    {
        var request = new ReporteDigitalizacionConsultaNuevoRequest
        {
            Busqueda = new BusquedaDigitalizacionDto(),
            Filtro = new FiltroDigitalizacionDto
            {
                FechaDesde = DateTime.UtcNow
            }
        };

        var ex = Assert.Throws<ArgumentException>(() =>
            ReporteDigitalizacionMapeoHelper.MapearARequestEstándar(request));

        Assert.Contains("filtro.fechaHasta", ex.Message);
    }

    [Fact]
    public void MapearARequestEstándar_ConRequestCompleto_DeberiaMapearCorrectamente()
    {
        var fechaDesde = new DateTime(2026, 2, 12, 10, 0, 0, DateTimeKind.Utc);
        var fechaHasta = new DateTime(2026, 2, 12, 15, 41, 8, DateTimeKind.Utc);

        var request = new ReporteDigitalizacionConsultaNuevoRequest
        {
            Busqueda = new BusquedaDigitalizacionDto
            {
                Estado = "b620b27a-6fd4-4370-8c75-4871d04623fd",
                Documentos = "718662de-aab7-4a4b-93dd-eb9f75468282",
                Sponsor = "03036ac4-a215-47e5-882b-7f3c334cdad2",
                IdentificacionTitular = "1234567890"
            },
            Filtro = new FiltroDigitalizacionDto
            {
                GProducto = "PLAN_VIDA",
                Productos = "PLAN_BASICO",
                Plan = "PLATA",
                Region = "ORIENTE",
                Zona = "CENTRO",
                Agencia = "MATRIZ",
                Asesor = "CARLOS_SANCHEZ",
                FechaDesde = fechaDesde,
                FechaHasta = fechaHasta
            }
        };

        var resultado = ReporteDigitalizacionMapeoHelper.MapearARequestEstándar(request);

        Assert.NotNull(resultado);
        Assert.Equal("12/02/2026 15:41:08", resultado.FechaHasta);
        Assert.Equal("12/02/2026 10:00:00", resultado.FechaDesde);
        Assert.Single(resultado.Productos!);
        Assert.Equal("PLAN_BASICO", resultado.Productos!.First());
        Assert.Single(resultado.Planes!);
        Assert.Equal("PLATA", resultado.Planes!.First());
        Assert.Single(resultado.Sponsors!);
        Assert.Equal("03036ac4-a215-47e5-882b-7f3c334cdad2", resultado.Sponsors!.First());
        Assert.Equal("b620b27a-6fd4-4370-8c75-4871d04623fd", resultado.Estado);
        Assert.Equal("1234567890", resultado.IdentificacionTitular);
        Assert.NotNull(resultado.Region);
        Assert.Single(resultado.Region!);
        Assert.Equal("ORIENTE", resultado.Region!.First());
        Assert.NotNull(resultado.Zona);
        Assert.Single(resultado.Zona!);
        Assert.Equal("CENTRO", resultado.Zona!.First());
        Assert.NotNull(resultado.Agencia);
        Assert.Single(resultado.Agencia!);
        Assert.Equal("MATRIZ", resultado.Agencia!.First());
        Assert.NotNull(resultado.Asesor);
        Assert.Single(resultado.Asesor!);
        Assert.Equal("CARLOS_SANCHEZ", resultado.Asesor!.First());
        Assert.NotNull(resultado.GruposProducto);
        Assert.Single(resultado.GruposProducto!);
        Assert.Equal("PLAN_VIDA", resultado.GruposProducto!.First());
    }

    [Fact]
    public void MapearARequestEstándar_ConCamposOpcionalesVacios_DeberiaMapearSoloCamposObligatorios()
    {
        var fechaHasta = new DateTime(2026, 2, 12, 15, 41, 8, DateTimeKind.Utc);

        var request = new ReporteDigitalizacionConsultaNuevoRequest
        {
            Busqueda = null,
            Filtro = new FiltroDigitalizacionDto
            {
                FechaHasta = fechaHasta
            }
        };

        var resultado = ReporteDigitalizacionMapeoHelper.MapearARequestEstándar(request);

        Assert.NotNull(resultado);
        Assert.Equal("12/02/2026 15:41:08", resultado.FechaHasta);
        Assert.Null(resultado.FechaDesde);
        Assert.Null(resultado.Productos);
        Assert.Null(resultado.Planes);
        Assert.Null(resultado.Sponsors);
        Assert.Null(resultado.Estado);
        Assert.Null(resultado.IdentificacionTitular);
        Assert.Null(resultado.Region);
        Assert.Null(resultado.Zona);
        Assert.Null(resultado.Agencia);
        Assert.Null(resultado.Asesor);
        Assert.Null(resultado.GruposProducto);
    }

    [Fact]
    public void MapearARequestEstándar_ConBusquedaVacia_DeberiaMapearSoloFiltros()
    {
        var fechaHasta = new DateTime(2026, 2, 12, 15, 41, 8, DateTimeKind.Utc);

        var request = new ReporteDigitalizacionConsultaNuevoRequest
        {
            Busqueda = new BusquedaDigitalizacionDto(),
            Filtro = new FiltroDigitalizacionDto
            {
                FechaHasta = fechaHasta,
                Region = "ORIENTE"
            }
        };

        var resultado = ReporteDigitalizacionMapeoHelper.MapearARequestEstándar(request);

        Assert.NotNull(resultado);
        Assert.Equal("12/02/2026 15:41:08", resultado.FechaHasta);
        Assert.NotNull(resultado.Region);
        Assert.Single(resultado.Region!);
        Assert.Equal("ORIENTE", resultado.Region!.First());
    }

    #endregion

    #region Formato plano (mismo que Detalle de Pagos + tipoReporte)

    [Fact]
    public void MapearARequestEstándar_FormatoPlano_ConTodosLosCampos_DeberiaMapearCorrectamente()
    {
        var request = new ReporteDigitalizacionConsultaNuevoRequest
        {
            FechaDesde = "04/03/2026",
            FechaHasta = "04/03/2026",
            Sponsors = new List<string> { "8" },
            Perfiles = new List<string> { "5d6be86d-57b3-46c3-a705-b82a293990eb", "774a1ad5-143b-4e7a-8f7f-5ea53a5a7107" },
            NombreUsuario = new List<string> { "775" },
            SeleccionadoTodos = new List<string> { "perfiles", "agencia", "usuarios" },
            Zona = new List<string> { "9" },
            Sucursal = new List<string> { "25" },
            Agencia = new List<string> { "65", "66", "67" },
            TipoReporte = "DETALLE_PAGO_POR_PRODUCTO"
        };

        var resultado = ReporteDigitalizacionMapeoHelper.MapearARequestEstándar(request);

        Assert.NotNull(resultado);
        Assert.Equal("04/03/2026", resultado.FechaHasta);
        Assert.Equal("04/03/2026", resultado.FechaDesde);
        Assert.NotNull(resultado.Sponsors);
        Assert.Single(resultado.Sponsors!);
        Assert.Equal("8", resultado.Sponsors!.First());
        Assert.Null(resultado.Productos);
        Assert.Null(resultado.Planes);
        Assert.Null(resultado.Estado);
        Assert.Null(resultado.IdentificacionTitular);

        Assert.NotNull(resultado.Zona);
        Assert.Single(resultado.Zona!);
        Assert.Equal("9", resultado.Zona!.First());
        Assert.NotNull(resultado.Agencia);
        Assert.Equal(3, resultado.Agencia!.Count);
        Assert.Contains("65", resultado.Agencia!);
        Assert.Contains("66", resultado.Agencia!);
        Assert.Contains("67", resultado.Agencia!);
        Assert.NotNull(resultado.SeleccionadoTodos);
        Assert.Equal(3, resultado.SeleccionadoTodos!.Count);
        Assert.Contains("perfiles", resultado.SeleccionadoTodos!);
        Assert.Contains("agencia", resultado.SeleccionadoTodos!);
        Assert.Contains("usuarios", resultado.SeleccionadoTodos!);
    }

    [Fact]
    public void MapearARequestEstándar_FormatoPlano_SoloFechaHasta_DeberiaMapearSinFiltrosDinamicos()
    {
        var request = new ReporteDigitalizacionConsultaNuevoRequest
        {
            FechaHasta = "09/02/2026"
        };

        var resultado = ReporteDigitalizacionMapeoHelper.MapearARequestEstándar(request);

        Assert.NotNull(resultado);
        Assert.Equal("09/02/2026", resultado.FechaHasta);
        Assert.Null(resultado.FechaDesde);
        Assert.Null(resultado.Sponsors);
        Assert.Null(resultado.Region);
        Assert.Null(resultado.Zona);
        Assert.Null(resultado.Agencia);
    }

    [Fact]
    public void MapearARequestEstándar_FormatoPlano_FechaHastaVacia_DeberiaLanzarArgumentException()
    {
        var request = new ReporteDigitalizacionConsultaNuevoRequest
        {
            FechaDesde = "04/03/2026",
            FechaHasta = ""
        };

        var ex = Assert.Throws<ArgumentException>(() =>
            ReporteDigitalizacionMapeoHelper.MapearARequestEstándar(request));

        Assert.Contains("fechaHasta", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void MapearARequestEstándar_FormatoPlano_TipoReporteDETALLE_PAGOS_GRUPALES_DeberiaMapearCorrectamente()
    {
        var request = new ReporteDigitalizacionConsultaNuevoRequest
        {
            FechaHasta = "01/02/2026",
            TipoReporte = "DETALLE_PAGOS_GRUPALES"
        };

        var resultado = ReporteDigitalizacionMapeoHelper.MapearARequestEstándar(request);

        Assert.NotNull(resultado);
        Assert.Equal("01/02/2026", resultado.FechaHasta);
    }

    [Fact]
    public void MapearARequestExportacion_FormatoPlano_ConsultaNuevoRequest_DeberiaMapearCorrectamente()
    {
        var request = new ReporteDigitalizacionConsultaNuevoRequest
        {
            FechaDesde = "04/03/2026",
            FechaHasta = "04/03/2026",
            Sponsors = new List<string> { "8" },
            Zona = new List<string> { "9" },
            Agencia = new List<string> { "65", "66" },
            TipoReporte = "DETALLE_PAGO_POR_PRODUCTO"
        };

        var resultado = ReporteDigitalizacionMapeoHelper.MapearARequestExportacion((ReporteDigitalizacionConsultaNuevoRequest)request);

        Assert.NotNull(resultado);
        Assert.Equal("04/03/2026", resultado.FechaHasta);
        Assert.Equal("04/03/2026", resultado.FechaDesde);
        Assert.Single(resultado.Sponsors!);
        Assert.Equal("8", resultado.Sponsors!.First());
        Assert.NotNull(resultado.Zona);
        Assert.Single(resultado.Zona!);
        Assert.Equal("9", resultado.Zona!.First());
        Assert.NotNull(resultado.Agencia);
        Assert.Equal(2, resultado.Agencia!.Count);
        Assert.Contains("65", resultado.Agencia!);
        Assert.Contains("66", resultado.Agencia!);
    }

    [Fact]
    public void MapearARequestExportacion_FormatoPlano_ExportarNuevoRequest_DeberiaMapearCorrectamente()
    {
        var request = new ReporteDigitalizacionExportarNuevoRequest
        {
            FechaDesde = "01/02/2026",
            FechaHasta = "09/02/2026",
            Sponsors = new List<string> { "8" },
            Perfiles = new List<string> { "5d6be86d-57b3-46c3-a705-b82a293990eb" },
            Sucursal = new List<string> { "25" },
            Agencia = new List<string> { "65", "66", "67" },
            TipoReporte = "DETALLE_PAGO_POR_PRODUCTO"
        };

        var resultado = ReporteDigitalizacionMapeoHelper.MapearARequestExportacion(request);

        Assert.NotNull(resultado);
        Assert.Equal("09/02/2026", resultado.FechaHasta);
        Assert.Equal("01/02/2026", resultado.FechaDesde);
        Assert.Single(resultado.Sponsors!);
        Assert.Equal("8", resultado.Sponsors!.First());
        Assert.NotNull(resultado.Zona);
        Assert.Single(resultado.Zona!);
        Assert.Equal("25", resultado.Zona!.First());
        Assert.NotNull(resultado.Agencia);
        Assert.Equal(3, resultado.Agencia!.Count);
        Assert.Contains("65", resultado.Agencia!);
        Assert.Contains("66", resultado.Agencia!);
        Assert.Contains("67", resultado.Agencia!);
    }

    [Fact]
    public void MapearARequestExportacion_FormatoPlano_ExportarNuevoRequest_FechaHastaVacia_DeberiaLanzarArgumentException()
    {
        var request = new ReporteDigitalizacionExportarNuevoRequest
        {
            FechaHasta = ""
        };

        var ex = Assert.Throws<ArgumentException>(() =>
            ReporteDigitalizacionMapeoHelper.MapearARequestExportacion(request));

        Assert.Contains("fechaHasta", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    #endregion

    #region MapearARequestExportacion

    [Fact]
    public void MapearARequestExportacion_ConRequestNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            ReporteDigitalizacionMapeoHelper.MapearARequestExportacion((ReporteDigitalizacionConsultaNuevoRequest)null!));

        Assert.Equal("requestNuevo", ex.ParamName);
    }

    [Fact]
    public void MapearARequestExportacion_ConFechaHastaFaltante_DeberiaLanzarArgumentException()
    {
        var request = new ReporteDigitalizacionConsultaNuevoRequest
        {
            Busqueda = new BusquedaDigitalizacionDto(),
            Filtro = new FiltroDigitalizacionDto
            {
                FechaDesde = DateTime.UtcNow
            }
        };

        var ex = Assert.Throws<ArgumentException>(() =>
            ReporteDigitalizacionMapeoHelper.MapearARequestExportacion((ReporteDigitalizacionConsultaNuevoRequest)request));

        Assert.Contains("filtro.fechaHasta", ex.Message);
    }

    [Fact]
    public void MapearARequestExportacion_ConRequestCompleto_DeberiaMapearCorrectamente()
    {
        var fechaDesde = new DateTime(2026, 2, 12, 10, 0, 0, DateTimeKind.Utc);
        var fechaHasta = new DateTime(2026, 2, 12, 15, 41, 8, DateTimeKind.Utc);

        var request = new ReporteDigitalizacionConsultaNuevoRequest
        {
            Busqueda = new BusquedaDigitalizacionDto
            {
                Estado = "b620b27a-6fd4-4370-8c75-4871d04623fd",
                Documentos = "718662de-aab7-4a4b-93dd-eb9f75468282",
                Sponsor = "03036ac4-a215-47e5-882b-7f3c334cdad2",
                IdentificacionTitular = "1234567890"
            },
            Filtro = new FiltroDigitalizacionDto
            {
                GProducto = "PLAN_VIDA",
                Productos = "PLAN_BASICO",
                Plan = "PLATA",
                Region = "ORIENTE",
                Zona = "CENTRO",
                Agencia = "MATRIZ",
                Asesor = "CARLOS_SANCHEZ",
                FechaDesde = fechaDesde,
                FechaHasta = fechaHasta
            }
        };

        var resultado = ReporteDigitalizacionMapeoHelper.MapearARequestExportacion((ReporteDigitalizacionConsultaNuevoRequest)request);

        Assert.NotNull(resultado);
        Assert.Equal("12/02/2026 15:41:08", resultado.FechaHasta);
        Assert.Equal("12/02/2026 10:00:00", resultado.FechaDesde);
        Assert.Single(resultado.Productos!);
        Assert.Equal("PLAN_BASICO", resultado.Productos!.First());
        Assert.Single(resultado.Planes!);
        Assert.Equal("PLATA", resultado.Planes!.First());
        Assert.Single(resultado.Sponsors!);
        Assert.Equal("03036ac4-a215-47e5-882b-7f3c334cdad2", resultado.Sponsors!.First());
        Assert.Equal("b620b27a-6fd4-4370-8c75-4871d04623fd", resultado.Estado);
        Assert.Equal("1234567890", resultado.IdentificacionTitular);
        Assert.NotNull(resultado.Region);
        Assert.NotNull(resultado.Zona);
        Assert.NotNull(resultado.Agencia);
        Assert.NotNull(resultado.Asesor);
        Assert.NotNull(resultado.GruposProducto);
    }

    [Fact]
    public void MapearARequestExportacion_ConCamposOpcionalesVacios_DeberiaMapearSoloCamposObligatorios()
    {
        var fechaHasta = new DateTime(2026, 2, 12, 15, 41, 8, DateTimeKind.Utc);

        var request = new ReporteDigitalizacionConsultaNuevoRequest
        {
            Busqueda = null,
            Filtro = new FiltroDigitalizacionDto
            {
                FechaHasta = fechaHasta
            }
        };

        var resultado = ReporteDigitalizacionMapeoHelper.MapearARequestExportacion((ReporteDigitalizacionConsultaNuevoRequest)request);

        Assert.NotNull(resultado);
        Assert.Equal("12/02/2026 15:41:08", resultado.FechaHasta);
        Assert.Null(resultado.FechaDesde);
        Assert.Null(resultado.Productos);
        Assert.Null(resultado.Planes);
        Assert.Null(resultado.Sponsors);
        Assert.Null(resultado.Estado);
        Assert.Null(resultado.IdentificacionTitular);
        Assert.Null(resultado.Region);
        Assert.Null(resultado.Zona);
        Assert.Null(resultado.Agencia);
        Assert.Null(resultado.Asesor);
        Assert.Null(resultado.GruposProducto);
    }

    [Fact]
    public void MapearARequestExportacion_ConReporteDigitalizacionExportarNuevoRequest_DeberiaMapearCorrectamente()
    {
        var fechaDesde = new DateTime(2026, 2, 12, 10, 0, 0, DateTimeKind.Utc);
        var fechaHasta = new DateTime(2026, 2, 12, 15, 41, 8, DateTimeKind.Utc);

        var request = new ReporteDigitalizacionExportarNuevoRequest
        {
            Busqueda = new BusquedaDigitalizacionDto
            {
                Estado = "b620b27a-6fd4-4370-8c75-4871d04623fd",
                Documentos = "718662de-aab7-4a4b-93dd-eb9f75468282",
                Sponsor = "03036ac4-a215-47e5-882b-7f3c334cdad2",
                IdentificacionTitular = "1234567890"
            },
            Filtro = new FiltroDigitalizacionDto
            {
                GProducto = "PLAN_VIDA",
                Productos = "PLAN_BASICO",
                Plan = "PLATA",
                Region = "ORIENTE",
                Zona = "CENTRO",
                Agencia = "MATRIZ",
                Asesor = "CARLOS_SANCHEZ",
                FechaDesde = fechaDesde,
                FechaHasta = fechaHasta
            }
        };

        var resultado = ReporteDigitalizacionMapeoHelper.MapearARequestExportacion(request);

        Assert.NotNull(resultado);
        Assert.Equal("12/02/2026 15:41:08", resultado.FechaHasta);
        Assert.Equal("12/02/2026 10:00:00", resultado.FechaDesde);
        Assert.Single(resultado.Productos!);
        Assert.Equal("PLAN_BASICO", resultado.Productos!.First());
        Assert.Single(resultado.Planes!);
        Assert.Equal("PLATA", resultado.Planes!.First());
        Assert.Single(resultado.Sponsors!);
        Assert.Equal("03036ac4-a215-47e5-882b-7f3c334cdad2", resultado.Sponsors!.First());
        Assert.Equal("b620b27a-6fd4-4370-8c75-4871d04623fd", resultado.Estado);
        Assert.Equal("1234567890", resultado.IdentificacionTitular);
        Assert.NotNull(resultado.Region);
        Assert.NotNull(resultado.Zona);
        Assert.NotNull(resultado.Agencia);
        Assert.NotNull(resultado.Asesor);
        Assert.NotNull(resultado.GruposProducto);
    }

    [Fact]
    public void MapearARequestExportacion_ConReporteDigitalizacionExportarNuevoRequestNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            ReporteDigitalizacionMapeoHelper.MapearARequestExportacion((ReporteDigitalizacionExportarNuevoRequest)null!));

        Assert.Equal("requestNuevo", ex.ParamName);
    }

    [Fact]
    public void MapearARequestExportacion_ConReporteDigitalizacionExportarNuevoRequestFechaHastaFaltante_DeberiaLanzarArgumentException()
    {
        var request = new ReporteDigitalizacionExportarNuevoRequest
        {
            Busqueda = new BusquedaDigitalizacionDto(),
            Filtro = new FiltroDigitalizacionDto
            {
                FechaDesde = DateTime.UtcNow
            }
        };

        var ex = Assert.Throws<ArgumentException>(() =>
            ReporteDigitalizacionMapeoHelper.MapearARequestExportacion(request));

        Assert.Contains("filtro.fechaHasta", ex.Message);
    }

    #endregion
}
