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
        Assert.Equal("ag Agencia Central", dto.Sucursal);
    }

    [Fact]
    public void Mapeo_ConZonificacion_FormateaSucursalCorrectamente()
    {
        // Arrange
        var entity = new MovimientoAgencia
        {
            NombreAgencia = "Agencia Central",
            DescripcionJson = "{\"agencia\": \"GRANADOS\", \"zona\": \"QUITO\"}"
        };

        // Act
        var dto = _mapper.Map<ReporteMovimientoAgenciasItemDto>(entity);

        // Assert
        // El formato debe ser "ag {Agencia} {Zona}"
        Assert.Equal("ag GRANADOS QUITO", dto.Sucursal);
    }

    [Fact]
    public void Mapeo_ConZonificacionSinZona_FormateaSucursalCorrectamente()
    {
        // Arrange
        var entity = new MovimientoAgencia
        {
            DescripcionJson = "{\"agencia\": \"GRANADOS\"}"
        };

        // Act
        var dto = _mapper.Map<ReporteMovimientoAgenciasItemDto>(entity);

        // Assert
        Assert.Equal("ag GRANADOS", dto.Sucursal);
    }

    [Fact]
    public void Mapeo_ConFechaEntradaYSalida_CalculaDiasYFormateaFechasCorrectamente()
    {
        // Arrange
        var fechaEntrada = new DateTime(2023, 1, 1);
        var fechaSalida = new DateTime(2023, 1, 15);
        var qDesde = new DateTime(2023, 1, 1);
        var qHasta = new DateTime(2023, 1, 31);

        var entity = new MovimientoAgencia
        {
            FechaEntrada = fechaEntrada,
            FechaSalida = fechaSalida
        };

        // Act - Proporcionar contexto con las fechas de búsqueda
        var dto = _mapper.Map<ReporteMovimientoAgenciasItemDto>(entity, opt => {
            opt.Items["FechaDesde"] = qDesde;
            opt.Items["FechaHasta"] = qHasta;
        });

        // Assert
        // (15 - 1) + 1 = 15 días (según lógica SQL: DATEDIFF + 1)
        Assert.Equal("15", dto.DiasEnSucursal);
        Assert.Equal("Del: 01/01/2023 al: 15/01/2023", dto.FechasEnSucursal);
    }

    [Fact]
    public void Mapeo_ConMovimientoQueSobrepasaRango_CalculaDiasEfectivosDentroDelRango()
    {
        // Arrange
        var fechaEntrada = new DateTime(2022, 12, 1); // Antes del rango
        var fechaSalida = new DateTime(2023, 2, 15);   // Después del rango
        var qDesde = new DateTime(2023, 1, 1);
        var qHasta = new DateTime(2023, 1, 31);

        var entity = new MovimientoAgencia
        {
            FechaEntrada = fechaEntrada,
            FechaSalida = fechaSalida
        };

        // Act
        var dto = _mapper.Map<ReporteMovimientoAgenciasItemDto>(entity, opt => {
            opt.Items["FechaDesde"] = qDesde;
            opt.Items["FechaHasta"] = qHasta;
        });

        // Assert
        // Entrada efectiva: 2023-01-01
        // Salida efectiva: 2023-01-31
        // (31 - 1) + 1 = 31 días (todo el mes de enero)
        Assert.Equal("31", dto.DiasEnSucursal);
        Assert.Equal("Del: 01/01/2023 al: 31/01/2023", dto.FechasEnSucursal);
    }

    [Fact]
    public void Mapeo_ConFechaEntradaSinSalida_CalculaDiasHastaFinRango()
    {
        // Arrange
        var qDesde = new DateTime(2023, 1, 1);
        var qHasta = new DateTime(2023, 1, 31);
        var fechaEntrada = new DateTime(2023, 1, 10);

        var entity = new MovimientoAgencia
        {
            FechaEntrada = fechaEntrada,
            FechaSalida = null
        };

        // Act
        var dto = _mapper.Map<ReporteMovimientoAgenciasItemDto>(entity, opt => {
            opt.Items["FechaDesde"] = qDesde;
            opt.Items["FechaHasta"] = qHasta;
        });

        // Assert
        // Entrada efectiva: 2023-01-10
        // Salida efectiva: 2023-01-31 (ya que null significa que sigue hoy, y hoy > qHasta)
        // (31 - 10) + 1 = 22 días
        Assert.Equal("22", dto.DiasEnSucursal);
        Assert.Equal("Del: 10/01/2023 al: 31/01/2023", dto.FechasEnSucursal);
    }

    [Fact]
    public void Mapeo_SinFechaEntrada_DiasYFechasSonNulos()
    {
        // Arrange
        var entity = new MovimientoAgencia
        {
            FechaEntrada = null,
            FechaSalida = new DateTime(2023, 1, 15)
        };

        // Act
        var dto = _mapper.Map<ReporteMovimientoAgenciasItemDto>(entity);

        // Assert
        Assert.Null(dto.DiasEnSucursal);
        Assert.Null(dto.FechasEnSucursal);
    }

    [Fact]
    public void Mapeo_ConFechaSalidaNullDate_CalculaComoActualidad()
    {
        // Arrange
        var fechaEntrada = new DateTime(2023, 1, 10);
        var fechaNull = new DateTime(1900, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var qDesde = new DateTime(2023, 1, 1);
        var qHasta = new DateTime(2023, 1, 31);

        var entity = new MovimientoAgencia
        {
            FechaEntrada = fechaEntrada,
            FechaSalida = fechaNull
        };

        // Act
        var dto = _mapper.Map<ReporteMovimientoAgenciasItemDto>(entity, opt => {
            opt.Items["FechaDesde"] = qDesde;
            opt.Items["FechaHasta"] = qHasta;
        });

        // Assert
        Assert.Equal("22", dto.DiasEnSucursal);
        Assert.Equal("Del: 10/01/2023 al: 31/01/2023", dto.FechasEnSucursal);
    }

    [Fact]
    public void Mapeo_ConFechaSalidaDespuesDelRango_CalculaDiasHastaFinRango()
    {
        // Arrange
        var fechaEntrada = new DateTime(2023, 1, 10);
        var fechaSalida = new DateTime(2023, 2, 10); // Fuera del rango de búsqueda
        var qDesde = new DateTime(2023, 1, 1);
        var qHasta = new DateTime(2023, 1, 20);

        var entity = new MovimientoAgencia
        {
            FechaEntrada = fechaEntrada,
            FechaSalida = fechaSalida
        };

        // Act
        var dto = _mapper.Map<ReporteMovimientoAgenciasItemDto>(entity, opt => {
            opt.Items["FechaDesde"] = qDesde;
            opt.Items["FechaHasta"] = qHasta;
        });

        // Assert
        // Entrada efectiva: 2023-01-10
        // Salida efectiva: 2023-01-20
        // (20 - 10) + 1 = 11 días
        Assert.Equal("11", dto.DiasEnSucursal);
        Assert.Equal("Del: 10/01/2023 al: 20/01/2023", dto.FechasEnSucursal);
    }
}
