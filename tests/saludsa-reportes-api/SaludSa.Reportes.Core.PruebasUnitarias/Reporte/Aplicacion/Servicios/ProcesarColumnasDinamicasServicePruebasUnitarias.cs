using Moq;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
using System.Dynamic;
using System.Text.Json;
using System.Linq;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.Servicios;

/// <summary>
/// Pruebas unitarias para ProcesarColumnasDinamicasService.
/// </summary>
public class ProcesarColumnasDinamicasServicePruebasUnitarias
{
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ProcesarColumnasDinamicasService _servicio;

    public ProcesarColumnasDinamicasServicePruebasUnitarias()
    {
        _mockLogger = new Mock<ILoggerPort>();
        _servicio = new ProcesarColumnasDinamicasService(_mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentNullException>(() => new ProcesarColumnasDinamicasService(null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerValido_DeberiaInstanciarseCorrectamente()
    {
        // Arrange & Act
        var servicio = new ProcesarColumnasDinamicasService(_mockLogger.Object);

        // Assert
        Assert.NotNull(servicio);
    }

    [Fact]
    public void ProcesarConColumnasDinamicas_ConListaNull_DeberiaRetornarListaVacia()
    {
        // Act
        var resultado = _servicio.ProcesarConColumnasDinamicas<ReporteTotalItemDto>(null!);

        // Assert
        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public void ProcesarConColumnasDinamicas_ConListaVacia_DeberiaRetornarListaVacia()
    {
        // Arrange
        var datos = new List<ReporteTotalItemDto>();

        // Act
        var resultado = _servicio.ProcesarConColumnasDinamicas(datos);

        // Assert
        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public void ProcesarConColumnasDinamicas_ConDescripcionJsonValida_DeberiaExtraerColumnasDinamicas()
    {
        // Arrange
        var datos = new List<ReporteTotalItemDto>
        {
            new ReporteTotalItemDto
            {
                Identificacion = "1234567890",
                DescripcionJson = "{\"zona\":\"ZONA 2\",\"sucursal\":\"QUITO\",\"agencia\":\"AG. GRANADOS - QUITO\"}"
            },
            new ReporteTotalItemDto
            {
                Identificacion = "0987654321",
                DescripcionJson = "{\"zona\":\"ZONA 1\",\"sucursal\":\"GUAYAQUIL\"}"
            }
        };

        // Act
        var resultado = _servicio.ProcesarConColumnasDinamicas(datos);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(2, resultado.Count);
        
        var primerRegistro = resultado[0] as IDictionary<string, object>;
        Assert.NotNull(primerRegistro);
        Assert.True(primerRegistro.ContainsKey("Zona"));
        Assert.True(primerRegistro.ContainsKey("Sucursal"));
        Assert.True(primerRegistro.ContainsKey("Agencia"));
        Assert.Equal("ZONA 2", primerRegistro["Zona"]);
        Assert.Equal("QUITO", primerRegistro["Sucursal"]);
        Assert.Equal("AG. GRANADOS - QUITO", primerRegistro["Agencia"]);
        
        var segundoRegistro = resultado[1] as IDictionary<string, object>;
        Assert.NotNull(segundoRegistro);
        Assert.True(segundoRegistro.ContainsKey("Zona"));
        Assert.True(segundoRegistro.ContainsKey("Sucursal"));
        Assert.Equal("ZONA 1", segundoRegistro["Zona"]);
        Assert.Equal("GUAYAQUIL", segundoRegistro["Sucursal"]);
        // El segundo registro no tiene "Agencia", pero debe tener la columna vacía
        Assert.True(segundoRegistro.ContainsKey("Agencia"));
        Assert.Equal(string.Empty, segundoRegistro["Agencia"]);
    }

    [Fact]
    public void ProcesarConColumnasDinamicas_ConDescripcionJsonInvalida_DeberiaManejarErrorYContinuar()
    {
        // Arrange
        var datos = new List<ReporteTotalItemDto>
        {
            new ReporteTotalItemDto
            {
                Identificacion = "1234567890",
                DescripcionJson = "json inválido {"
            },
            new ReporteTotalItemDto
            {
                Identificacion = "0987654321",
                DescripcionJson = "{\"zona\":\"ZONA 1\"}"
            }
        };

        // Act
        var resultado = _servicio.ProcesarConColumnasDinamicas(datos);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(2, resultado.Count);
        _mockLogger.Verify(
            l => l.Error(It.Is<string>(s => s.Contains("Error al parsear JSON")), It.IsAny<Exception>()),
            Times.AtLeastOnce);
    }

    [Fact]
    public void ProcesarConColumnasDinamicas_ConDescripcionJsonVacia_DeberiaRetornarSoloPropiedadesOriginales()
    {
        // Arrange
        var datos = new List<ReporteTotalItemDto>
        {
            new ReporteTotalItemDto
            {
                Identificacion = "1234567890",
                NombresApellidos = "Juan Pérez",
                DescripcionJson = null
            }
        };

        // Act
        var resultado = _servicio.ProcesarConColumnasDinamicas(datos);

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado);
        var registro = resultado[0] as IDictionary<string, object>;
        Assert.NotNull(registro);
        Assert.True(registro.ContainsKey("Identificacion"));
        Assert.Equal("1234567890", registro["Identificacion"]);
        Assert.True(registro.ContainsKey("NombresApellidos"));
        Assert.Equal("Juan Pérez", registro["NombresApellidos"]);
    }

    [Fact]
    public void ProcesarConColumnasDinamicas_ConCampoJsonPersonalizado_DeberiaUsarCampoEspecificado()
    {
        // Arrange
        var datos = new List<ReporteCancelacionesItemDto>
        {
            new ReporteCancelacionesItemDto
            {
                NumeroCertificado = "CERT001",
                DescripcionJson = "{\"region\":\"SIERRA\",\"provincia\":\"PICHINCHA\"}"
            }
        };

        // Act
        var resultado = _servicio.ProcesarConColumnasDinamicas(datos, "DescripcionJson");

        // Assert
        Assert.NotNull(resultado);
        Assert.Single(resultado);
        var registro = resultado[0] as IDictionary<string, object>;
        Assert.NotNull(registro);
        Assert.True(registro.ContainsKey("Region"));
        Assert.True(registro.ContainsKey("Provincia"));
        Assert.Equal("SIERRA", registro["Region"]);
        Assert.Equal("PICHINCHA", registro["Provincia"]);
    }

    [Fact]
    public void ProcesarConColumnasDinamicas_ConPropiedadesOcultas_DeberiaOmitirPropiedadesHidden()
    {
        // Arrange
        var datos = new List<ReporteTotalItemDto>
        {
            new ReporteTotalItemDto
            {
                Identificacion = "1234567890",
                Apellidos = "Pérez", // Propiedad oculta
                DescripcionJson = "{\"zona\":\"ZONA 1\"}"
            }
        };

        // Act
        var resultado = _servicio.ProcesarConColumnasDinamicas(datos);

        // Assert
        Assert.NotNull(resultado);
        var registro = resultado[0] as IDictionary<string, object>;
        Assert.NotNull(registro);
        // Apellidos debe estar oculto (no debe aparecer)
        Assert.False(registro.ContainsKey("Apellidos"));
        // DescripcionJson también debe estar oculto
        Assert.False(registro.ContainsKey("DescripcionJson"));
    }

    [Fact]
    public void ProcesarConColumnasDinamicas_ConJsonConValoresNumericos_DeberiaConvertirCorrectamente()
    {
        // Arrange
        var datos = new List<ReporteTotalItemDto>
        {
            new ReporteTotalItemDto
            {
                Identificacion = "1234567890",
                DescripcionJson = "{\"codigo\":123,\"activo\":true,\"valor\":45.67}"
            }
        };

        // Act
        var resultado = _servicio.ProcesarConColumnasDinamicas(datos);

        // Assert
        Assert.NotNull(resultado);
        var registro = resultado[0] as IDictionary<string, object>;
        Assert.NotNull(registro);
        Assert.True(registro.ContainsKey("Codigo"));
        Assert.True(registro.ContainsKey("Activo"));
        Assert.True(registro.ContainsKey("Valor"));
        Assert.IsType<int>(registro["Codigo"]);
        Assert.IsType<bool>(registro["Activo"]);
    }

    [Fact]
    public void ProcesarConColumnasDinamicas_ConOrdenDeColumnas_DeberiaMantenerOrdenCorrecto()
    {
        // Arrange
        var datos = new List<ReporteTotalItemDto>
        {
            new ReporteTotalItemDto
            {
                TipoIdentificacion = "C",
                Identificacion = "1234567890",
                NombresApellidos = "Juan Pérez",
                NumeroCertificado = "CERT001",
                DescripcionJson = "{\"zona\":\"ZONA 1\",\"sucursal\":\"QUITO\"}",
                CedulaEjecutivo = "9876543210",
                EjecutivoSponsor = "Ejecutivo Test"
            }
        };

        // Act
        var resultado = _servicio.ProcesarConColumnasDinamicas(datos);

        // Assert
        Assert.NotNull(resultado);
        var registro = resultado[0] as IDictionary<string, object>;
        Assert.NotNull(registro);
        
        // Verificar que las propiedades con Order = 0 están antes de las columnas dinámicas
        var claves = registro.Keys.ToList();
        var indiceTipoIdentificacion = claves.IndexOf("TipoIdentificacion");
        var indiceIdentificacion = claves.IndexOf("Identificacion");
        var indiceZona = claves.IndexOf("Zona");
        var indiceSucursal = claves.IndexOf("Sucursal");
        var indiceCedulaEjecutivo = claves.IndexOf("CedulaEjecutivo");
        
        Assert.True(indiceTipoIdentificacion < indiceZona);
        Assert.True(indiceIdentificacion < indiceZona);
        Assert.True(indiceZona < indiceCedulaEjecutivo);
        Assert.True(indiceSucursal < indiceCedulaEjecutivo);
    }
}
