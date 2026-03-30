using System.Globalization;
using AutoMapper;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Mapping;
using SaludSa.Compartido.Utilities;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Mapping;

/// <summary>
/// Pruebas unitarias para los perfiles de AutoMapper de Reportes (Cancelaciones, Digitalización, Siniestros, Ventas).
/// Verifica que la configuración del mapper sea válida y que los mapeos clave funcionen.
/// </summary>
public class ReportesMappingProfilesPruebasUnitarias
{
    #region ReporteCancelacionesMappingProfile

    [Fact]
    public void ReporteCancelacionesMappingProfile_Configuracion_DeberiaSerValida()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<ReporteCancelacionesMappingProfile>());
        config.AssertConfigurationIsValid();
    }

    [Fact]
    public void ReporteCancelacionesMappingProfile_HechoCancelacionAMapeo_DeberiaMapearPropiedadesClave()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<ReporteCancelacionesMappingProfile>());
        var mapper = config.CreateMapper();
        var origen = new HechoCancelacion
        {
            NumeroCertificado = "CERT-001",
            ResponsableCancelacion = "Admin",
            Sponsor = "Sponsor Test",
            Estado = "Activo"
        };

        var destino = mapper.Map<ReporteCancelacionesItemDto>(origen);

        Assert.NotNull(destino);
        Assert.Equal("CERT-001", destino.NumeroCertificado);
        Assert.Equal("Admin", destino.ResponsableCancelacion);
        Assert.Equal("Sponsor Test", destino.Sponsor);
        Assert.Equal("ACTIVO", destino.Estado);
    }

    #endregion

    #region ReporteDigitalizacionMappingProfile

    [Fact]
    public void ReporteDigitalizacionMappingProfile_Configuracion_DeberiaSerValida()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<ReporteDigitalizacionMappingProfile>());
        config.AssertConfigurationIsValid();
    }

    [Fact]
    public void ReporteDigitalizacionMappingProfile_DetalleDigitalizacionAMapeo_DeberiaMapearPropiedadesClave()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<ReporteDigitalizacionMappingProfile>());
        var mapper = config.CreateMapper();
        var origen = new DetalleDigitalizacion
        {
            NumeroCertificado = "DIG-001",
            IdentificacionTitular = "123",
            NombreTitular = "Juan Pérez",
            Estado = "Digitalizado",
            Sponsor = "Sponsor",
            Producto = "Producto",
            Plan = "Plan"
        };

        var destino = mapper.Map<ReporteDigitalizacionItemDto>(origen);

        Assert.NotNull(destino);
        Assert.Equal("DIG-001", destino.NumeroCertificado);
        Assert.Equal("123", destino.IdentificacionTitular);
        Assert.Equal("Juan Pérez", destino.NombreTitular);
        Assert.Equal("Digitalizado", destino.Estado);
        Assert.Equal("Sponsor", destino.Sponsor);
        Assert.Equal("Producto", destino.Producto);
    }

    #endregion

    #region ReporteSiniestrosMappingProfile

    [Fact]
    public void ReporteSiniestrosMappingProfile_Configuracion_DeberiaSerValida()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<ReporteSiniestrosMappingProfile>());
        config.AssertConfigurationIsValid();
    }

    [Fact]
    public void ReporteSiniestrosMappingProfile_DetalleSiniestroAMapeo_DeberiaMapearPropiedadesClave()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<ReporteSiniestrosMappingProfile>());
        var mapper = config.CreateMapper();
        var origen = new DetalleSiniestro
        {
            NumeroSiniestro = "SIN-001",
            Sponsor = "Sponsor",
            GrupoProducto = "Grupo",
            Producto = "Producto",
            Plan = "Plan",
            NumeroCertificado = "CERT-001",
            IdentificacionTitular = "123",
            NombreTitular = "Titular",
            EstadoSiniestro = "En proceso"
        };

        var destino = mapper.Map<ReporteSiniestrosItemDto>(origen);

        Assert.NotNull(destino);
        Assert.Equal("SIN-001", destino.NumeroSiniestro);
        Assert.Equal("Sponsor", destino.Sponsor);
        Assert.Equal("CERT-001", destino.NumeroCertificado);
        Assert.Equal("123", destino.IdentificacionTitular);
        Assert.Equal("Titular", destino.NombreTitular);
        Assert.Equal("En proceso", destino.EstadoSiniestro);
    }

    #endregion

    #region ReporteVentasMappingProfile

    [Fact]
    public void ReporteVentasMappingProfile_Configuracion_DeberiaSerValida()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<ReporteVentasMappingProfile>());
        config.AssertConfigurationIsValid();
    }

    [Fact]
    public void ReporteVentasMappingProfile_DetalleVentaAMapeo_DeberiaMapearPropiedadesClave()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<ReporteVentasMappingProfile>());
        var mapper = config.CreateMapper();
        var origen = new DetalleVenta
        {
            NumeroCertificado = "VTA-001",
            Sucursal = "Sucursal 1",
            Estado = "Completado"
        };

        var destino = mapper.Map<ReporteVentasItemDto>(origen);

        Assert.NotNull(destino);
        Assert.Equal("VTA-001", destino.NumeroCertificado);
        Assert.Equal("Sucursal 1", destino.Sucursal);
        Assert.Equal("Completado", destino.Estado);
        Assert.Null(destino.FechaPrimerPago);
        Assert.Null(destino.PrimerPago);
        Assert.Null(destino.Plan);
        Assert.Null(destino.NombrePlanNormalizado);
    }

    [Fact]
    public void ReporteVentasMappingProfile_FechaPrimerPagoPrimerPagoYFechaVenta_DeberianMapearse()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<ReporteVentasMappingProfile>());
        var mapper = config.CreateMapper();
        var fechaPrimer = new DateTime(2024, 6, 15, 14, 30, 0, DateTimeKind.Unspecified);
        var fechaVenta = new DateTime(2024, 6, 20, 0, 0, 0, DateTimeKind.Unspecified);
        var origen = new DetalleVenta
        {
            FechaPrimerPago = fechaPrimer,
            PrimerPago = "Contado",
            FechaVenta = fechaVenta
        };

        var destino = mapper.Map<ReporteVentasItemDto>(origen);

        Assert.NotNull(destino);
        Assert.Equal(fechaPrimer, destino.FechaPrimerPago);
        Assert.Equal("Contado", destino.PrimerPago);
        Assert.Equal("20/06/2024", destino.FechaVenta);
    }

    [Fact]
    public void ReporteVentasMappingProfile_PlanDefinido_DeberiaIgualarPlanYNombrePlanNormalizado()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<ReporteVentasMappingProfile>());
        var mapper = config.CreateMapper();
        var origen = new DetalleVenta
        {
            Plan = "Plan Preferente",
            Producto = "Producto dental"
        };

        var destino = mapper.Map<ReporteVentasItemDto>(origen);

        Assert.NotNull(destino);
        Assert.Equal("Plan Preferente", destino.Plan);
        Assert.Equal("Plan Preferente", destino.NombrePlanNormalizado);
    }

    [Fact]
    public void ReporteVentasMappingProfile_ProductoSinPlanCaseInsensitive_DeberiaNormalizarConProducto()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<ReporteVentasMappingProfile>());
        var mapper = config.CreateMapper();
        var origen = new DetalleVenta
        {
            Plan = "  producto sin plan  ",
            Producto = "Otro producto"
        };

        var destino = mapper.Map<ReporteVentasItemDto>(origen);

        Assert.NotNull(destino);
        Assert.Equal("  producto sin plan  ", destino.Plan);
        Assert.Equal("Otro producto", destino.NombrePlanNormalizado);
    }

    [Fact]
    public void ReporteVentasMappingProfile_ProductoSinPlan_DeberiaNormalizarNombrePlanEnDestino()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<ReporteVentasMappingProfile>());
        var mapper = config.CreateMapper();
        var origen = new DetalleVenta
        {
            Plan = "PRODUCTO SIN PLAN",
            Producto = "Mi Producto"
        };

        var destino = mapper.Map<ReporteVentasItemDto>(origen);

        Assert.NotNull(destino);
        Assert.Equal("PRODUCTO SIN PLAN", destino.Plan);
        Assert.Equal("Mi Producto", destino.NombrePlanNormalizado);
    }

    #endregion
    
    #region ReporteRequerimientosMappingProfile

    [Fact]
    public void ReporteRequerimientosMappingProfile_Configuracion_DeberiaSerValida()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<ReporteRequerimientosMappingProfile>());
        config.AssertConfigurationIsValid();
    }

    [Fact]
    public void ReporteRequerimientosMappingProfile_DetalleRequerimientoAMapeo_DeberiaMapearPropiedadesClave()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<ReporteRequerimientosMappingProfile>());
        var mapper = config.CreateMapper();
        var origen = new DetalleRequerimiento
        {
            Solicitud = 12345,
            TipoSolicitud = "Requerimiento Test",
            IdentificacionTitular = "1712345678",
            NombreTutular = "Perez Juan",
            Estado = "En proceso",
            Sponsor = "Sponsor Test",
            NombreSolicitante = "Solicitante Test",
            Producto = "Producto Test",
            Plan = "Plan Test",
            FechaNotificacionRequerimiento = new DateTime(2024, 1, 1, 10, 0, 0)
        };

        var destino = mapper.Map<ReporteRequerimientosItemDto>(origen);

        Assert.NotNull(destino);
        Assert.Equal("Requerimiento Test", destino.Solicitud);
        Assert.Equal("12345", destino.TipoSolicitud);
        Assert.Equal("1712345678", destino.IdentificacionTitular);
        Assert.Equal("Perez Juan", destino.NombreTutular);
        Assert.Equal("En proceso", destino.Estado);
        Assert.Equal("Sponsor Test", destino.Sponsor);
        Assert.Equal("Solicitante Test", destino.NombreSolicitante);
        Assert.Null(destino.EjecutivoAtencion); // Mapeado como null para evitar duplicación
        Assert.Equal("Producto Test", destino.Producto);
        Assert.Equal("Plan Test", destino.Plan);
        Assert.Equal(
            origen.FechaNotificacionRequerimiento!.Value,
            ParseFechaNotificacionMapeada(destino.FechaNotificacionRequerimiento));
    }

    [Fact]
    public void ReporteRequerimientosMappingProfile_ValoresNull_DeberiaMapearANull()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<ReporteRequerimientosMappingProfile>());
        var mapper = config.CreateMapper();
        var origen = new DetalleRequerimiento
        {
            Solicitud = null,
            IdEstado = null,
            IdSponsor = null,
            FechaNotificacionRequerimiento = null
        };

        var destino = mapper.Map<ReporteRequerimientosItemDto>(origen);

        Assert.NotNull(destino);
        Assert.Null(destino.TipoSolicitud); // Solicitud mapped to TipoSolicitud
        Assert.Null(destino.IdEstado);
        Assert.Null(destino.IdSponsor);
        Assert.Null(destino.FechaNotificacionRequerimiento);
    }

    private static DateTime ParseFechaNotificacionMapeada(string? s)
    {
        if (string.IsNullOrEmpty(s))
            throw new InvalidOperationException("Se esperaba fecha de notificación mapeada.");
        if (DateTime.TryParseExact(s, Constantes.FORMATO_FECHA_HORA, CultureInfo.InvariantCulture, DateTimeStyles.None, out var invariante))
            return invariante;
        return DateTime.Parse(s, CultureInfo.CurrentCulture);
    }

    #endregion
}
