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
        Assert.NotNull(resultado.FiltrosDinamicos);
        Assert.Equal(6, resultado.FiltrosDinamicos!.Count);
        Assert.True(resultado.FiltrosDinamicos.ContainsKey("region"));
        Assert.True(resultado.FiltrosDinamicos.ContainsKey("zona"));
        Assert.True(resultado.FiltrosDinamicos.ContainsKey("agencia"));
        Assert.True(resultado.FiltrosDinamicos.ContainsKey("asesor"));
        Assert.True(resultado.FiltrosDinamicos.ContainsKey("documentos"));
        Assert.True(resultado.FiltrosDinamicos.ContainsKey("gProducto"));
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
        Assert.Null(resultado.FiltrosDinamicos);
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
        Assert.NotNull(resultado.FiltrosDinamicos);
        Assert.Single(resultado.FiltrosDinamicos!);
        Assert.True(resultado.FiltrosDinamicos!.ContainsKey("region"));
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
        Assert.NotNull(resultado.FiltrosDinamicos);
        Assert.Equal(6, resultado.FiltrosDinamicos!.Count);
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
        Assert.Null(resultado.FiltrosDinamicos);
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
        Assert.NotNull(resultado.FiltrosDinamicos);
        Assert.Equal(6, resultado.FiltrosDinamicos!.Count);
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
