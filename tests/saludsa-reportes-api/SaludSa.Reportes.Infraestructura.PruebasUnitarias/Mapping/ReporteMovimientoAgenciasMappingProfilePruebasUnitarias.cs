using AutoMapper;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Mapping;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Mapping;

public class ReporteMovimientoAgenciasMappingProfilePruebasUnitarias
{
    private readonly IMapper _mapper;

    public ReporteMovimientoAgenciasMappingProfilePruebasUnitarias()
    {
        var config = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<ReporteMovimientoAgenciasMappingProfile>();
        });
        _mapper = config.CreateMapper();
    }

    [Fact]
    public void Mapeo_PropiedadesBasicas_MapeaCorrectamente()
    {
        // Arrange
        var entity = new MovimientoAgencia
        {
            Perfil = "Administrador",
            IdentificacionVendedor = "1234567890",
            NombreVendedor = "Juan Perez",
            NombreAgencia = "Agencia Central"
        };

        // Act
        var dto = _mapper.Map<ReporteMovimientoAgenciasItemDto>(entity);

        // Assert
        Assert.Equal("Administrador", dto.Perfil);
        Assert.Equal("1234567890", dto.IdentificacionVendedor);
        Assert.Equal("Juan Perez", dto.NombreVendedor);
        Assert.Equal("Agencia Central", dto.Sucursal);
    }

    [Fact]
    public void Mapeo_ConFechaEntradaYSalida_CalculaDiasYFormateaFechasCorrectamente()
    {
        // Arrange
        var fechaEntrada = new DateTime(2023, 1, 1);
        var fechaSalida = new DateTime(2023, 1, 15);
        var entity = new MovimientoAgencia
        {
            FechaEntrada = fechaEntrada,
            FechaSalida = fechaSalida
        };

        // Act
        var dto = _mapper.Map<ReporteMovimientoAgenciasItemDto>(entity);

        // Assert
        Assert.Equal("14 DÍAS", dto.DiasEnSucursal);
        Assert.Equal("Del: 01/01/2023 al: 15/01/2023", dto.FechasEnSucursal);
    }

    [Fact]
    public void Mapeo_ConFechaEntradaSinSalida_CalculaDiasHastaHoyYFormateaComoActualidad()
    {
        // Arrange
        var fechaEntrada = DateTime.Now.AddDays(-10);
        var entity = new MovimientoAgencia
        {
            FechaEntrada = fechaEntrada,
            FechaSalida = null
        };

        // Act
        var dto = _mapper.Map<ReporteMovimientoAgenciasItemDto>(entity);

        // Assert
        Assert.Equal("10 DÍAS", dto.DiasEnSucursal); // Approximation if running at midnight, but consistent mostly
        Assert.Equal($"Del: {fechaEntrada:dd/MM/yyyy} al: ACTUALIDAD", dto.FechasEnSucursal);
    }

    [Fact]
    public void Mapeo_SinFechaEntrada_DiasYFechasSonNulos()
    {
        // Arrange
        var entity = new MovimientoAgencia
        {
            FechaEntrada = null,
            FechaSalida = DateTime.Now
        };

        // Act
        var dto = _mapper.Map<ReporteMovimientoAgenciasItemDto>(entity);

        // Assert
        Assert.Null(dto.DiasEnSucursal);
        Assert.Null(dto.FechasEnSucursal);
    }
}
