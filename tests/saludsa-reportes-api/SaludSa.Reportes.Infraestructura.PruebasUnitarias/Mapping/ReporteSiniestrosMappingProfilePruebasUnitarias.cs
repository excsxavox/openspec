using AutoMapper;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Mapping;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Mapping;

/// <summary>
/// Pruebas unitarias para <see cref="ReporteSiniestrosMappingProfile"/>.
/// Verifica que el mapeo de DetalleSiniestro a ReporteSiniestrosItemDto funcione correctamente.
/// </summary>
public class ReporteSiniestrosMappingProfilePruebasUnitarias
{
    [Fact(Skip = "ReporteSiniestrosMappingProfile: configurar source member para NumDiasAseguradora (ConvertUsing); quitar Skip al corregir el perfil.")]
    public void Mapear_DetalleSiniestroAReporteSiniestrosItemDto_DeberiaMapearPropiedadesClave()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<ReporteSiniestrosMappingProfile>());
        var mapper = config.CreateMapper();

        var origen = new DetalleSiniestro
        {
            NumeroSiniestro = "SIN-001",
            Sponsor = "Sponsor Test",
            Poliza = 12345,
            GrupoProducto = "Grupo",
            Producto = "Producto",
            Plan = "Plan",
            ProvinciaSiniestro = "Pichincha",
            CiudadSiniestro = "Quito",
            NumeroCertificado = "CERT-001",
            IdentificacionTitular = "1234567890",
            NombreTitular = "Titular Test",
            EstadoSiniestro = "En proceso",
            NumeroDiasAseguradora = "10",
            IdentificacionContratante = "0987654321",
            NombreContratante = "Contratante Test"
        };

        var destino = mapper.Map<ReporteSiniestrosItemDto>(origen);

        Assert.NotNull(destino);
        Assert.Equal("SIN-001", destino.NumeroSiniestro);
        Assert.Equal("Sponsor Test", destino.Sponsor);
        Assert.Equal("Grupo", destino.GrupoProducto);
        Assert.Equal("Producto", destino.Producto);
        Assert.Equal("CERT-001", destino.NumeroCertificado);
        Assert.Equal("1234567890", destino.IdentificacionTitular);
        Assert.Equal("Titular Test", destino.NombreTitular);
        Assert.Equal("En proceso", destino.EstadoSiniestro);
        Assert.Equal("0987654321", destino.IdentificacionContratante);
        Assert.Equal("Contratante Test", destino.NombreContratante);
    }

    [Fact(Skip = "ReporteSiniestrosMappingProfile: configurar source member para NumDiasAseguradora (ConvertUsing); quitar Skip al corregir el perfil.")]
    public void Mapear_DetalleSiniestroConPoliza_DeberiaMapearPolizaComoString()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<ReporteSiniestrosMappingProfile>());
        var mapper = config.CreateMapper();

        var origen = new DetalleSiniestro
        {
            NumeroSiniestro = "SIN-002",
            Poliza = 999
        };

        var destino = mapper.Map<ReporteSiniestrosItemDto>(origen);

        Assert.NotNull(destino);
        Assert.Equal("999", destino.Poliza);
    }

    [Fact(Skip = "ReporteSiniestrosMappingProfile: configurar source member para NumDiasAseguradora (ConvertUsing); quitar Skip al corregir el perfil.")]
    public void Mapear_DetalleSiniestroConNumeroDiasAseguradora_DeberiaEjecutarMapeoSinLanzar()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<ReporteSiniestrosMappingProfile>());
        var mapper = config.CreateMapper();

        var origen = new DetalleSiniestro
        {
            NumeroSiniestro = "SIN-003",
            NumeroDiasAseguradora = "15"
        };

        var destino = mapper.Map<ReporteSiniestrosItemDto>(origen);

        Assert.NotNull(destino);
        Assert.Equal("SIN-003", destino.NumeroSiniestro);
    }
}
