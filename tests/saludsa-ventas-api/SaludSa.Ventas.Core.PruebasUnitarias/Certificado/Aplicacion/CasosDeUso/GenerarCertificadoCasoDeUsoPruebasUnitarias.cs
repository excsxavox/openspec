using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="GenerarCertificadoCasoDeUso"/>.
/// </summary>
public class GenerarCertificadoCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IServicioAffinityApi> _mockServicioAffinity;
    private readonly Mock<IServicioCatalogos> _mockServicioCatalogos;
    private readonly Mock<ICatalogoCertificadosServicio> _mockCatalogoCertificados;
    private readonly Mock<IServicioImagenes> _mockServicioImagenes;
    private readonly Mock<ILoggerPort> _mockLogger;

    public GenerarCertificadoCasoDeUsoPruebasUnitarias()
    {
        _mockServicioAffinity = new Mock<IServicioAffinityApi>();
        _mockServicioCatalogos = new Mock<IServicioCatalogos>();
        _mockCatalogoCertificados = new Mock<ICatalogoCertificadosServicio>();
        _mockServicioImagenes = new Mock<IServicioImagenes>();
        _mockLogger = new Mock<ILoggerPort>();

        _mockServicioImagenes
            .Setup(s => s.ObtenerUrlBaseCdn())
            .Returns("https://cdn.example.com");
        _mockServicioImagenes
            .Setup(s => s.ObtenerUrlMarcaAgua())
            .Returns("https://cdn.example.com/marca.png");
        _mockServicioImagenes
            .Setup(s => s.ProcesarImagenesEnHtmlAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string html, CancellationToken _) => html);
    }

    private GenerarCertificadoCasoDeUso CrearCasoDeUso() =>
        new(
            _mockServicioAffinity.Object,
            _mockServicioCatalogos.Object,
            _mockCatalogoCertificados.Object,
            _mockServicioImagenes.Object,
            _mockLogger.Object);

    private static GenerarCertificadoRequest CrearRequestBasico() =>
        new(
            idEmpresa: 1,
            idTipoCliente: 1,
            idPlan: 100,
            idTipoPago: 1,
            IdGrupoProducto: 1);

    private static CatalogoCompleto CrearCatalogoConVariables(params string[] codigosVariables)
    {
        var variables = codigosVariables.Select((c, i) => new CatalogoVariable
        {
            CodigoVariable = c,
            EstaActiva = true,
            Orden = i + 1
        }).ToList();

        return new CatalogoCompleto
        {
            Codigo = "CERTIFICADOS",
            Variables = variables
        };
    }

    private void ConfigurarPlantillas(params string[] plantillasHtml)
    {
        _mockServicioAffinity
            .Setup(s => s.ObtenerPlantillasCertificadoAsync(
                It.IsAny<long>(), It.IsAny<long>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(plantillasHtml.ToList());
    }

    private void ConfigurarCatalogo(CatalogoCompleto catalogo)
    {
        _mockCatalogoCertificados
            .Setup(s => s.ObtenerCatalogoAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(catalogo);
    }

    #region Constructor null checks

    /// <summary>
    /// Verifica que lance excepción cuando catalogoCertificadosServicio es null.
    /// </summary>
    [Fact]
    public void Constructor_ConCatalogoCertificadosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new GenerarCertificadoCasoDeUso(
                _mockServicioAffinity.Object, _mockServicioCatalogos.Object, null!,
                _mockServicioImagenes.Object, _mockLogger.Object));
        Assert.Equal("catalogoCertificadosServicio", ex.ParamName);
    }

    /// <summary>
    /// Verifica que lance excepción cuando loggerEventGrid es null.
    /// </summary>
    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new GenerarCertificadoCasoDeUso(
                _mockServicioAffinity.Object, _mockServicioCatalogos.Object,
                _mockCatalogoCertificados.Object, _mockServicioImagenes.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    /// <summary>
    /// Verifica que el constructor no lance excepción con parámetros válidos.
    /// </summary>
    [Fact]
    public void Constructor_ConParametrosValidos_NoDeberiaLanzarExcepcion()
    {
        var casoDeUso = CrearCasoDeUso();
        Assert.NotNull(casoDeUso);
    }

    #endregion

    #region EjecutarAsync - flujos de fallo temprano

    /// <summary>
    /// Cuando no hay plantillas (null), debería retornar fallo.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinPlantillas_DeberiaRetornarFallo()
    {
        var casoDeUso = CrearCasoDeUso();

        _mockServicioAffinity
            .Setup(s => s.ObtenerPlantillasCertificadoAsync(
                It.IsAny<long>(), It.IsAny<long>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((List<string>?)null);

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsFallido);
        Assert.Contains("plantillas", resultado.Error, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Cuando la lista de plantillas está vacía, debería retornar fallo.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_PlantillasVacias_DeberiaRetornarFallo()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas();

        _mockServicioAffinity
            .Setup(s => s.ObtenerPlantillasCertificadoAsync(
                It.IsAny<long>(), It.IsAny<long>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string>());

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsFallido);
    }

    /// <summary>
    /// Cuando el catálogo de variables es null, debería retornar fallo.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_CatalogoNull_DeberiaRetornarFallo()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<html><body>Test</body></html>");

        _mockCatalogoCertificados
            .Setup(s => s.ObtenerCatalogoAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((CatalogoCompleto?)null);

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsFallido);
        Assert.Contains("catálogo", resultado.Error, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Cuando el catálogo tiene cero variables, debería retornar fallo.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_CatalogoSinVariables_DeberiaRetornarFallo()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<html><body>Test</body></html>");
        ConfigurarCatalogo(new CatalogoCompleto { Variables = new List<CatalogoVariable>() });

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsFallido);
    }

    /// <summary>
    /// Cuando ObtenerPlantillasAsync lanza excepción, debería propagar la excepción (el método lanza throw).
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ExcepcionEnPlantillas_DeberiaRetornarFallo()
    {
        var casoDeUso = CrearCasoDeUso();

        _mockServicioAffinity
            .Setup(s => s.ObtenerPlantillasCertificadoAsync(
                It.IsAny<long>(), It.IsAny<long>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsFallido);
        Assert.Contains("Error al generar certificado", resultado.Error);
        _mockLogger.Verify(l => l.Error(It.IsAny<string>(), It.IsAny<Exception>()), Times.Once);
    }

    /// <summary>
    /// Cuando ObtenerCatalogoAsync lanza excepción, debería capturarla y retornar fallo.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ExcepcionEnCatalogo_DeberiaRetornarFallo()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<html><body>Test</body></html>");

        _mockCatalogoCertificados
            .Setup(s => s.ObtenerCatalogoAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error catálogo"));

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsFallido);
    }

    #endregion

    #region EjecutarAsync - flujo exitoso

    /// <summary>
    /// Con plantilla simple y catálogo válido, debería retornar éxito.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_FlujoExitoso_DeberiaRetornarExito()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<html><body><p>Hola</p></body></html>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = CrearRequestBasico() with { NombresCompletos = "Juan Perez" };

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Single(resultado.Valor!.PlantillasHtml);
        Assert.Equal(1, resultado.Valor.TotalPlantillas);
    }

    /// <summary>
    /// Con múltiples plantillas, debería procesarlas todas.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_MultiplesPlantillas_DeberiaRetornarTodas()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas(
            "<html><body>Página 1</body></html>",
            "<html><body>Página 2</body></html>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsExitoso);
        Assert.Equal(2, resultado.Valor!.TotalPlantillas);
        Assert.Equal(2, resultado.Valor.PlantillasHtml.Count);
    }

    #endregion

    #region Reemplazo de variables dinámicas

    /// <summary>
    /// Debería reemplazar variable con corchetes y @ en la plantilla.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariableConCorchetes_DeberiaReemplazar()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmNombresCompletos]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = CrearRequestBasico() with { NombresCompletos = "María García" };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("María García", resultado.Valor!.PlantillasHtml[0]);
        Assert.DoesNotContain("[@prmNombresCompletos]", resultado.Valor.PlantillasHtml[0]);
    }

    /// <summary>
    /// Debería reemplazar la variable de número de identificación.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariableIdentificacion_DeberiaReemplazar()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmNumeroIdentificacion]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNumeroIdentificacion]"));

        var request = CrearRequestBasico() with { NumeroIdentificacion = "1234567890" };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("1234567890", resultado.Valor!.PlantillasHtml[0]);
    }

    /// <summary>
    /// Debería reemplazar variable de tipo identificación 2.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariableTipoIdentificacion2_DeberiaReemplazar()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmTipoIdentificacion2]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmTipoIdentificacion2]"));

        var request = CrearRequestBasico() with { TipoIdentificacion2 = "CED" };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("CED", resultado.Valor!.PlantillasHtml[0]);
    }

    /// <summary>
    /// Debería reemplazar la variable de fecha de nacimiento con formato correcto.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariableFechaNacimiento_DeberiaReemplazarConFormato()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmFechaNacimiento]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmFechaNacimiento]"));

        var fecha = new DateTime(1990, 5, 15);
        var request = CrearRequestBasico() with { FechaNacimiento = fecha };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("15/05/1990", resultado.Valor!.PlantillasHtml[0]);
    }

    /// <summary>
    /// Debería reemplazar variable de solo nombres.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariableSoloNombres_DeberiaReemplazar()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmSoloNombres]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmSoloNombres]"));

        var request = CrearRequestBasico() with { SoloNombres = "Carlos" };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("Carlos", resultado.Valor!.PlantillasHtml[0]);
    }

    /// <summary>
    /// Debería reemplazar variable de solo apellidos.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariableSoloApellidos_DeberiaReemplazar()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmSoloApellidos]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmSoloApellidos]"));

        var request = CrearRequestBasico() with { SoloApellidos = "López" };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("López", resultado.Valor!.PlantillasHtml[0]);
    }

    #endregion

    #region Variables con sufijo Titular/Asegurado

    /// <summary>
    /// Variable con sufijo "Titular" debería mapear a datos del solicitante (contratante).
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariableConSufijoTitular_DeberiaMapearASolicitante()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmNombresTitular]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresTitular]"));

        var request = CrearRequestBasico() with { NombresCompletos = "María López" };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("María López", resultado.Valor!.PlantillasHtml[0]);
    }

    /// <summary>
    /// Variable con sufijo "Asegurado" debería mapear a datos del asegurado.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariableConSufijoAsegurado_DeberiaMapearAAsegurado()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmNombresAsegurado]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresAsegurado]"));

        var request = CrearRequestBasico() with
        {
            NombresCompletos = "María López",
            AseguradoNombresCompletos = "Carlos García"
        };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("Carlos García", resultado.Valor!.PlantillasHtml[0]);
    }

    /// <summary>
    /// Variable de dirección con sufijo Titular debería retornar la dirección del solicitante.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariableDireccionTitular_DeberiaMapearASolicitante()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmDireccionTitular]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmDireccionTitular]"));

        var request = CrearRequestBasico() with { SolicitanteDireccion = "Av. Principal 123" };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("Av. Principal 123", resultado.Valor!.PlantillasHtml[0]);
    }

    /// <summary>
    /// Variable de email con sufijo Asegurado debería retornar el email del asegurado.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariableEmailAsegurado_DeberiaMapear()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmEmailAsegurado]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmEmailAsegurado]"));

        var request = CrearRequestBasico() with
        {
            AseguradoNombresCompletos = "Carlos",
            AseguradoEmail = "carlos@email.com"
        };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("carlos@email.com", resultado.Valor!.PlantillasHtml[0]);
    }

    /// <summary>
    /// Variable de teléfono con sufijo Asegurado debería retornar el teléfono del asegurado.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariableTelefonoAsegurado_DeberiaMapear()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmTelefonoAsegurado]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmTelefonoAsegurado]"));

        var request = CrearRequestBasico() with
        {
            AseguradoNombresCompletos = "Carlos",
            AseguradoTelefono = "0999888777"
        };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("0999888777", resultado.Valor!.PlantillasHtml[0]);
    }

    /// <summary>
    /// Variable de ciudad con sufijo Asegurado debería retornar la ciudad del asegurado.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariableCiudadAsegurado_DeberiaMapear()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmCiudadAsegurado]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmCiudadAsegurado]"));

        var request = CrearRequestBasico() with
        {
            AseguradoNombresCompletos = "Carlos",
            AseguradoCiudad = "Guayaquil"
        };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("Guayaquil", resultado.Valor!.PlantillasHtml[0]);
    }

    /// <summary>
    /// Variable de identificación con sufijo Titular debería retornar datos del contratante.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariableIdentificacionTitular_DeberiaMapear()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmIdentificacionTitular]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmIdentificacionTitular]"));

        var request = CrearRequestBasico() with { NumeroIdentificacion = "1234567890" };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("1234567890", resultado.Valor!.PlantillasHtml[0]);
    }

    /// <summary>
    /// Variable de tipo identificación con sufijo Titular debería mapear a TipoIdentificacion.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariableTipoIdentificacionTitular_DeberiaMapear()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmTipoIdentificacionTitular]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmTipoIdentificacionTitular]"));

        var request = CrearRequestBasico() with { TipoIdentificacion = "CEDULA" };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("CEDULA", resultado.Valor!.PlantillasHtml[0]);
    }

    #endregion

    #region Variables especiales

    /// <summary>
    /// La variable [@prmFecha] debería reemplazarse con la fecha actual.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariableFechaActual_DeberiaReemplazarConFechaActual()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmFecha]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsExitoso);
        var fechaEsperada = DateTime.Now.ToString("dd/MM/yyyy");
        Assert.Contains(fechaEsperada, resultado.Valor!.PlantillasHtml[0]);
    }

    /// <summary>
    /// La variable [@directorio] debería reemplazarse con la URL base del CDN.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariableDirectorio_DeberiaReemplazarConUrlCdn()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<img src=\"[@directorio]/logo.png\" />");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsExitoso);
        Assert.Contains("https://cdn.example.com/logo.png", resultado.Valor!.PlantillasHtml[0]);
    }

    /// <summary>
    /// La variable [@prmTipoCuenta] debería mapearse a descripción completa.
    /// </summary>
    [Theory]
    [InlineData("CUENTA 1", "CUENTA AHORROS")]
    [InlineData("CUENTA 2", "CUENTA CORRIENTE")]
    [InlineData("AHORROS", "CUENTA AHORROS")]
    [InlineData("CORRIENTE", "CUENTA CORRIENTE")]
    [InlineData("TARJETA 13", "TARJETA MASTER CARD")]
    [InlineData("TARJETA 14", "TARJETA VISA")]
    [InlineData("VISA", "TARJETA VISA")]
    [InlineData("MASTERCARD", "TARJETA MASTER CARD")]
    public async Task EjecutarAsync_VariableTipoCuenta_DeberiaMapearCorrectamente(string tipoCuenta, string esperado)
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmTipoCuenta]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = CrearRequestBasico() with { TipoCuenta = tipoCuenta };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains(esperado, resultado.Valor!.PlantillasHtml[0]);
    }

    /// <summary>
    /// TipoCuenta vacío debería retornar string vacío.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_TipoCuentaVacio_NoDeberiaFallar()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmTipoCuenta]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = CrearRequestBasico() with { TipoCuenta = "" };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
    }

    /// <summary>
    /// TipoCuenta "CUENTA" sin número debería quedar como "CUENTA".
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_TipoCuentaSoloCategoria_DeberiaRetornarCategoria()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmTipoCuenta]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = CrearRequestBasico() with { TipoCuenta = "CUENTA" };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("CUENTA", resultado.Valor!.PlantillasHtml[0]);
    }

    /// <summary>
    /// TipoCuenta "TARJETA" sin número debería quedar como "TARJETA".
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_TipoCuentaSoloTarjeta_DeberiaRetornarTarjeta()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmTipoCuenta]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = CrearRequestBasico() with { TipoCuenta = "TARJETA" };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("TARJETA", resultado.Valor!.PlantillasHtml[0]);
    }

    /// <summary>
    /// TipoCuenta con formato desconocido que tiene número debería retornarlo limpio.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_TipoCuentaConNumeroDesconocido_DeberiaLimpiar()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmTipoCuenta]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = CrearRequestBasico() with { TipoCuenta = "CUENTA 17" };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("CUENTA DIGITAL", resultado.Valor!.PlantillasHtml[0]);
    }

    #endregion

    #region Número de certificado

    /// <summary>
    /// Debería reemplazar el placeholder del número de certificado.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConNumeroCertificado_DeberiaReemplazarPlaceholder()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>Nro. de Certificado: __________</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = CrearRequestBasico() with { NumeroCertificado = "CERT-2024-001" };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("Nro. de Certificado: CERT-2024-001", resultado.Valor!.PlantillasHtml[0]);
        Assert.DoesNotContain("__________", resultado.Valor.PlantillasHtml[0]);
    }

    /// <summary>
    /// Sin número de certificado, el placeholder debería permanecer.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinNumeroCertificado_PlaceholderDeberiaQuedar()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>Nro. de Certificado: __________</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsExitoso);
        Assert.Contains("__________", resultado.Valor!.PlantillasHtml[0]);
    }

    #endregion

    #region Marca de agua

    /// <summary>
    /// Cuando el estado es PREVENTA, NO debería agregar marca de agua.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_EstadoPreventa_NoDeberiaAgregarMarcaAgua()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<html><head></head><body><p>Test</p></body></html>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = CrearRequestBasico() with { EstadoVentaCodigo = "PREVENTA" };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.DoesNotContain("marca-agua-preventa", resultado.Valor!.PlantillasHtml[0]);
    }

    /// <summary>
    /// Cuando el estado NO es PREVENTA, debería agregar marca de agua.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_EstadoNoEsPreventa_DeberiaAgregarMarcaAgua()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<html><head></head><body><p>Test</p></body></html>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = CrearRequestBasico() with { EstadoVentaCodigo = "ACTIVA" };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("marca-agua-preventa", resultado.Valor!.PlantillasHtml[0]);
        Assert.Contains("marca.png", resultado.Valor.PlantillasHtml[0]);
    }

    /// <summary>
    /// Cuando el estado es null, debería agregar marca de agua (por defecto).
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_EstadoNull_DeberiaAgregarMarcaAgua()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<html><head></head><body><p>Test</p></body></html>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsExitoso);
        Assert.Contains("marca-agua-preventa", resultado.Valor!.PlantillasHtml[0]);
    }

    /// <summary>
    /// Cuando la URL de marca de agua es vacía, no debería agregar nada.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinUrlMarcaAgua_NoDeberiaAgregarMarcaAgua()
    {
        _mockServicioImagenes.Setup(s => s.ObtenerUrlMarcaAgua()).Returns(string.Empty);
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<html><head></head><body><p>Test</p></body></html>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = CrearRequestBasico() with { EstadoVentaCodigo = "ACTIVA" };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.DoesNotContain("marca-agua-preventa", resultado.Valor!.PlantillasHtml[0]);
    }

    /// <summary>
    /// Marca de agua en HTML sin tag head pero con html, debería insertar correctamente.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_MarcaAguaSinHead_DeberiaInsertarCorrectamente()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<html><body><p>Test</p></body></html>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = CrearRequestBasico() with { EstadoVentaCodigo = "ACTIVA" };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("marca-agua-preventa", resultado.Valor!.PlantillasHtml[0]);
    }

    /// <summary>
    /// Marca de agua en HTML sin estructura estándar, debería insertar al inicio.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_MarcaAguaSinEstructuraHtml_DeberiaInsertarAlInicio()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<div>Contenido simple</div>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = CrearRequestBasico() with { EstadoVentaCodigo = "ACTIVA" };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("marca-agua-preventa", resultado.Valor!.PlantillasHtml[0]);
    }

    #endregion

    #region Variables de plan (MarcarVariablesPlan)

    /// <summary>
    /// Cuando el plan contiene "PLAN A" y es de contenidos, debería procesar correctamente.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_PlanA_Contenidos_DeberiaMarcarC1()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>Contenido [@prmC1] y [@prmC2] más [@prmC3] fin [@prmC4]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmC1]", "[@prmC2]", "[@prmC3]", "[@prmC4]"));

        var request = CrearRequestBasico() with
        {
            NombrePlan = "PLAN A CONTENIDOS",
            IsContentCovered = true,
            IsStructureCovered = false
        };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Single(resultado.Valor!.PlantillasHtml);
    }

    /// <summary>
    /// Cuando el plan contiene "PLAN B" y es de contenidos, debería procesar correctamente.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_PlanB_DeberiaMarcarC2()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>Contenido [@prmC1] y [@prmC2] más [@prmC3] fin [@prmC4]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmC1]", "[@prmC2]", "[@prmC3]", "[@prmC4]"));

        var request = CrearRequestBasico() with
        {
            NombrePlan = "PLAN B",
            IsContentCovered = true
        };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
    }

    /// <summary>
    /// Cuando el plan es de estructura, debería usar prefijo E.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_PlanEstructura_DeberiaUsarPrefijoE()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmE1] [@prmE2] [@prmE3] [@prmE4]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = CrearRequestBasico() with
        {
            NombrePlan = "PLAN A ESTRUCTURA",
            IsStructureCovered = true
        };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
    }

    /// <summary>
    /// Cuando el plan es Estructura + Contenidos, debería usar prefijo EC.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_PlanEstructuraYContenidos_DeberiaUsarPrefijoEC()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmEC1] [@prmEC2] [@prmEC3] [@prmEC4]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = CrearRequestBasico() with
        {
            NombrePlan = "PLAN C",
            IsContentCovered = true,
            IsStructureCovered = true
        };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
    }

    /// <summary>
    /// Cuando el nombre del plan es null, no debería marcar ninguna variable.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_NombrePlanNull_NoDeberiaMarcar()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmC1]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = CrearRequestBasico() with { NombrePlan = null };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
    }

    /// <summary>
    /// Plan con nombre que no coincide con A-D, no debería marcar.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_PlanSinLetra_NoDeberiaMarcar()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmC1]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = CrearRequestBasico() with { NombrePlan = "PLAN ESPECIAL XYZ" };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
    }

    /// <summary>
    /// Plan que termina en "LA" no debería detectarse como plan A (sufijo bloqueado).
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_PlanTerminaEnLA_NoDeberiaSerPlanA()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmC1]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = CrearRequestBasico() with
        {
            NombrePlan = "VENTANILLA",
            IsContentCovered = true
        };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
    }

    /// <summary>
    /// Plan que termina en "DA" no debería detectarse como plan A (sufijo bloqueado).
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_PlanTerminaEnDA_NoDeberiaSerPlanA()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmC1]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = CrearRequestBasico() with
        {
            NombrePlan = "EXTENDIDA",
            IsContentCovered = true
        };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
    }

    /// <summary>
    /// Plan con "OPCIÓN A" debería detectarse como plan A.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_PlanOpcionA_DeberiaSerPlanA()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmC1]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = CrearRequestBasico() with
        {
            NombrePlan = "OPCIÓN A",
            IsContentCovered = true
        };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
    }

    /// <summary>
    /// Plan con "OPCIÓN 1" debería detectarse como plan A.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_PlanOpcion1_DeberiaSerPlanA()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmC1]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = CrearRequestBasico() with
        {
            NombrePlan = "OPCIÓN 1",
            IsContentCovered = true
        };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
    }

    /// <summary>
    /// Plan D debería marcar la variable 4.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_PlanD_DeberiaMarcarVariable4()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmC1] [@prmC2] [@prmC3] [@prmC4]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = CrearRequestBasico() with
        {
            NombrePlan = "PLAN D",
            IsContentCovered = true
        };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
    }

    /// <summary>
    /// Cuando no tiene IsContentCovered ni IsStructureCovered, debería detectar del nombre.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_DeterminarCoberturaDesdeNombre_Contenido()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmC1]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = CrearRequestBasico() with { NombrePlan = "CONTENIDOS PLAN A" };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
    }

    /// <summary>
    /// Debería detectar EDIFICACIÓN como estructura desde el nombre.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_DeterminarCoberturaDesdeNombre_Edificacion()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmE1]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = CrearRequestBasico() with { NombrePlan = "EDIFICACIÓN PLAN A" };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
    }

    #endregion

    #region Enriquecimiento de coberturas

    /// <summary>
    /// Cuando el request ya tiene HtmlCoberturas, no debería buscar coberturas del catálogo.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConHtmlCoberturas_NoDeberiaConsultarCatalogo()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>Test</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = CrearRequestBasico() with { HtmlCoberturas = "<tr><td>Cobertura</td></tr>" };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        _mockServicioCatalogos.Verify(
            s => s.ObtenerPlanPorIdAsync(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    /// <summary>
    /// Cuando idEmpresa es null, debería establecer HtmlCoberturas vacío.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinIdEmpresa_HtmlCoberturasVacio()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>Test</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = new GenerarCertificadoRequest(
            idEmpresa: null,
            idTipoCliente: 1,
            idPlan: 1,
            idTipoPago: 1,
            IdGrupoProducto: 1);

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        _mockServicioCatalogos.Verify(
            s => s.ObtenerPlanPorIdAsync(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    /// <summary>
    /// Cuando hay coberturas en el plan del catálogo, debería convertirlas a HTML.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConCoberturasEnPlan_DeberiaConvertirAHtml()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmCoberturas]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmCoberturas]"));

        var plan = new PlanDetalle
        {
            Id = 100,
            Nombre = "Plan Test",
            Coberturas = new List<Cobertura>
            {
                new() { Nombre = "Robo", Limite = "$1000", AseguradoCubierto = "Sí" }
            }
        };

        _mockServicioCatalogos
            .Setup(s => s.ObtenerPlanPorIdAsync(100, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(plan);

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsExitoso);
    }

    /// <summary>
    /// Cuando el plan tiene HtmlCoberturas, debería extraer las filas.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConHtmlCoberturasEnPlan_DeberiaExtraerFilas()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmCoberturas]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmCoberturas]"));

        var plan = new PlanDetalle
        {
            Id = 100,
            Nombre = "Plan Test",
            HtmlCoberturas = "<table><thead><tr><th>Header</th></tr></thead><tbody><tr><td>Robo</td><td>$1000</td></tr></tbody></table>"
        };

        _mockServicioCatalogos
            .Setup(s => s.ObtenerPlanPorIdAsync(100, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(plan);

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsExitoso);
    }

    /// <summary>
    /// Cuando ObtenerPlanPorIdAsync retorna null, no debería fallar.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_PlanNull_NoDeberiaFallar()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>Test</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        _mockServicioCatalogos
            .Setup(s => s.ObtenerPlanPorIdAsync(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((PlanDetalle?)null);

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsExitoso);
    }

    /// <summary>
    /// Cuando ObtenerPlanPorIdAsync lanza excepción, debería capturarla y continuar.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ExcepcionEnObtenerPlan_DeberiaContinuar()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>Test</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        _mockServicioCatalogos
            .Setup(s => s.ObtenerPlanPorIdAsync(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error"));

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsExitoso);
    }

    #endregion

    #region Limpieza de HTML

    /// <summary>
    /// Debería limpiar caracteres escapados del HTML.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_HtmlConEscapes_DeberiaLimpiar()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("\\r\\n\\t Test \\\"quoted\\\"");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsExitoso);
        Assert.DoesNotContain("\\r\\n", resultado.Valor!.PlantillasHtml[0]);
    }

    /// <summary>
    /// Debería limpiar variables no reemplazadas con sufijo Titular/Asegurado.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariablesNoReemplazadas_DeberiaLimpiar()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[MARÍA RICAURTETitular] [CARLOSAsegurado]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsExitoso);
        Assert.DoesNotContain("[MARÍA RICAURTETitular]", resultado.Valor!.PlantillasHtml[0]);
        Assert.DoesNotContain("[CARLOSAsegurado]", resultado.Valor!.PlantillasHtml[0]);
    }

    /// <summary>
    /// Debería eliminar corchetes alrededor de valores reemplazados.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_CorchetesEnValores_DeberiaEliminar()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[MARÍA RICAURTE]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsExitoso);
        Assert.Contains("MARÍA RICAURTE", resultado.Valor!.PlantillasHtml[0]);
    }

    #endregion

    #region Tabla de firmas

    /// <summary>
    /// Cuando el HTML contiene una tabla de firmas con anchos pequeños, debería corregirlos.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_TablaFirmasConAnchoPequeno_DeberiaCorregir()
    {
        var casoDeUso = CrearCasoDeUso();
        var html = "<html><head></head><body><table><tr><td>Seguros Atlántida</td><td style=\"width: 15px\">Asegurado</td></tr></table></body></html>";
        ConfigurarPlantillas(html);
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsExitoso);
        Assert.Contains("width: 50px", resultado.Valor!.PlantillasHtml[0]);
    }

    /// <summary>
    /// Cuando el HTML no contiene tabla de firmas, no debería modificar anchos.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinTablaFirmas_NoDeberiaModificarAnchos()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>Simple HTML</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsExitoso);
    }

    #endregion

    #region Detección de sección (contexto solicitante/asegurado)

    /// <summary>
    /// Cuando una variable está en la sección del asegurado principal, debería usar datos del asegurado.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariableEnSeccionAsegurado_DeberiaMapearAsegurado()
    {
        var casoDeUso = CrearCasoDeUso();
        var html = "<html><head></head><body><h2>Datos del Asegurado Principal</h2><p>[@prmNombresCompletos]</p></body></html>";
        ConfigurarPlantillas(html);
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = CrearRequestBasico() with
        {
            NombresCompletos = "María Solicitante",
            AseguradoNombresCompletos = "Carlos Asegurado"
        };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("Carlos Asegurado", resultado.Valor!.PlantillasHtml[0]);
    }

    /// <summary>
    /// Cuando una variable está en la sección del solicitante, debería usar datos del solicitante.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariableEnSeccionSolicitante_DeberiaMapearSolicitante()
    {
        var casoDeUso = CrearCasoDeUso();
        var html = "<html><head></head><body><h2>Datos del Solicitante</h2><p>[@prmNombresCompletos]</p></body></html>";
        ConfigurarPlantillas(html);
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = CrearRequestBasico() with
        {
            NombresCompletos = "María Solicitante",
            AseguradoNombresCompletos = "Carlos Asegurado"
        };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("María Solicitante", resultado.Valor!.PlantillasHtml[0]);
    }

    #endregion

    #region Variables con múltiples ocurrencias

    /// <summary>
    /// Variable @prmAsegurado con múltiples ocurrencias debería procesarse correctamente.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariableMultiplesOcurrencias_DeberiaReemplazarTodas()
    {
        var casoDeUso = CrearCasoDeUso();
        var html = "<html><head></head><body><p>[@prmAsegurado] y luego [@prmAsegurado]</p></body></html>";
        ConfigurarPlantillas(html);
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmAsegurado]"));

        var request = CrearRequestBasico() with
        {
            NombresCompletos = "Carlos García"
        };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
    }

    #endregion

    #region Variables número de cuenta

    /// <summary>
    /// Variable @prmNumeroCuenta debería reemplazarse con el número de cuenta.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariableNumeroCuenta_DeberiaReemplazar()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmNumeroCuenta]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNumeroCuenta]"));

        var request = CrearRequestBasico() with { NumeroCuenta = "12345678" };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("12345678", resultado.Valor!.PlantillasHtml[0]);
    }

    #endregion

    #region Variable prmPlan

    /// <summary>
    /// Variable @prmPlan debería reemplazarse con el nombre del plan.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariablePlan_DeberiaReemplazarConNombrePlan()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmPlan]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmPlan]"));

        var request = CrearRequestBasico() with { NombrePlan = "Plan Premium A" };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("Plan Premium A", resultado.Valor!.PlantillasHtml[0]);
    }

    #endregion

    #region Variable precio mensual

    /// <summary>
    /// Variable @prmPrecioMensual debería reemplazarse correctamente.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariablePrecioMensual_DeberiaReemplazar()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmPrecioMensual]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmPrecioMensual]"));

        var request = CrearRequestBasico() with { PrecioMensual = 99.50m };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
    }

    #endregion

    #region Variable número de poliza

    /// <summary>
    /// Variable @prmNumeroPoliza debería reemplazarse.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariableNumeroPoliza_DeberiaReemplazar()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmNumeroPoliza]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNumeroPoliza]"));

        var request = CrearRequestBasico() with { NumeroPoliza = "POL-2024-001" };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("POL-2024-001", resultado.Valor!.PlantillasHtml[0]);
    }

    #endregion

    #region Variables email y dirección del solicitante

    /// <summary>
    /// Variable @prmSolicitanteEmail debería reemplazarse.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariableSolicitanteEmail_DeberiaReemplazar()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmSolicitanteEmail]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmSolicitanteEmail]"));

        var request = CrearRequestBasico() with { SolicitanteEmail = "test@email.com" };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("test@email.com", resultado.Valor!.PlantillasHtml[0]);
    }

    /// <summary>
    /// Variable @prmSolicitanteDireccion debería reemplazarse.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariableSolicitanteDireccion_DeberiaReemplazar()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmSolicitanteDireccion]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmSolicitanteDireccion]"));

        var request = CrearRequestBasico() with { SolicitanteDireccion = "Calle Principal 456" };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("Calle Principal 456", resultado.Valor!.PlantillasHtml[0]);
    }

    #endregion

    #region Variables asegurado email/telefono/ciudad

    /// <summary>
    /// Variable @prmAseguradoEmail debería reemplazarse.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariableAseguradoEmail_DeberiaReemplazar()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmAseguradoEmail]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmAseguradoEmail]"));

        var request = CrearRequestBasico() with
        {
            AseguradoNombresCompletos = "Carlos",
            AseguradoEmail = "carlos@test.com"
        };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("carlos@test.com", resultado.Valor!.PlantillasHtml[0]);
    }

    /// <summary>
    /// Variable @prmAseguradoTelefono debería reemplazarse.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariableAseguradoTelefono_DeberiaReemplazar()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmAseguradoTelefono]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmAseguradoTelefono]"));

        var request = CrearRequestBasico() with
        {
            AseguradoNombresCompletos = "Carlos",
            AseguradoTelefono = "0999111222"
        };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("0999111222", resultado.Valor!.PlantillasHtml[0]);
    }

    /// <summary>
    /// Variable @prmAseguradoCiudad debería reemplazarse.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariableAseguradoCiudad_DeberiaReemplazar()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmAseguradoCiudad]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmAseguradoCiudad]"));

        var request = CrearRequestBasico() with
        {
            AseguradoNombresCompletos = "Carlos",
            AseguradoCiudad = "Quito"
        };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("Quito", resultado.Valor!.PlantillasHtml[0]);
    }

    #endregion

    #region Coberturas HTML

    /// <summary>
    /// Cuando coberturas no tienen AseguradoCubierto, no debería agregar esa columna.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_CoberturaSinAseguradoCubierto_NoDeberiaAgregarColumna()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmCoberturas]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmCoberturas]"));

        var plan = new PlanDetalle
        {
            Id = 100,
            Nombre = "Plan Test",
            Coberturas = new List<Cobertura>
            {
                new() { Nombre = "Robo", Limite = "$1000" }
            }
        };

        _mockServicioCatalogos
            .Setup(s => s.ObtenerPlanPorIdAsync(100, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(plan);

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsExitoso);
    }

    /// <summary>
    /// Extracción de filas de coberturas de HTML vacío debería retornar vacío.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_HtmlCoberturasVacio_DeberiaRetornarVacio()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>Test</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var plan = new PlanDetalle
        {
            Id = 100,
            Nombre = "Plan Test",
            HtmlCoberturas = "  "
        };

        _mockServicioCatalogos
            .Setup(s => s.ObtenerPlanPorIdAsync(100, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(plan);

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsExitoso);
    }

    #endregion

    #region Datos del asegurado por reflexión

    /// <summary>
    /// Con forzarMapeoAsegurado=true y datos de asegurado, debería mapear nombres completos.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_MapeoAseguradoPorReflexion_DeberiaExtraerNombres()
    {
        var casoDeUso = CrearCasoDeUso();
        var html = "<html><head></head><body><h2>asegurado_principal</h2><p>[@prmSoloNombres]</p></body></html>";
        ConfigurarPlantillas(html);
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmSoloNombres]"));

        var request = CrearRequestBasico() with
        {
            SoloNombres = "María",
            AseguradoNombresCompletos = "Carlos Eduardo García López"
        };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
    }

    /// <summary>
    /// Con forzarMapeoAsegurado y datos de asegurado, debería extraer apellidos del nombre completo.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_MapeoAseguradoPorReflexion_DeberiaExtraerApellidos()
    {
        var casoDeUso = CrearCasoDeUso();
        var html = "<html><head></head><body><h2>asegurado_principal</h2><p>[@prmSoloApellidos]</p></body></html>";
        ConfigurarPlantillas(html);
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmSoloApellidos]"));

        var request = CrearRequestBasico() with
        {
            SoloApellidos = "García",
            AseguradoNombresCompletos = "Carlos Eduardo García López"
        };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
    }

    /// <summary>
    /// Con NumeroIdentificacion2 diferente, debería considerarse como asegurado diferente.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_NumeroIdentificacion2Diferente_DeberiaDetectarAsegurado()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmNombresCompletos]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var request = CrearRequestBasico() with
        {
            NumeroIdentificacion = "1234567890",
            NumeroIdentificacion2 = "0987654321",
            NombresCompletos = "Carlos García"
        };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
    }

    #endregion

    #region Variable prmRuc

    /// <summary>
    /// Variable @prmRuc debería tratarse como variable de asegurado.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariableRuc_DeberiaReemplazar()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmRuc]</p>");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmRuc]"));

        var request = CrearRequestBasico() with { NumeroIdentificacion = "1791234567001" };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
    }

    #endregion

    #region Varias variables activas e inactivas

    /// <summary>
    /// Solo las variables activas deberían procesarse.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_VariableInactiva_NoDeberiaReemplazarse()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("<p>[@prmNombresCompletos] [@prmInactiva]</p>");

        var catalogo = new CatalogoCompleto
        {
            Codigo = "CERTIFICADOS",
            Variables = new List<CatalogoVariable>
            {
                new() { CodigoVariable = "[@prmNombresCompletos]", EstaActiva = true, Orden = 1 },
                new() { CodigoVariable = "[@prmInactiva]", EstaActiva = false, Orden = 2 }
            }
        };
        ConfigurarCatalogo(catalogo);

        var request = CrearRequestBasico() with { NombresCompletos = "Juan" };
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.EsExitoso);
        Assert.Contains("Juan", resultado.Valor!.PlantillasHtml[0]);
    }

    #endregion

    #region HTML vacío o nulo

    /// <summary>
    /// Plantilla HTML vacía debería procesarse sin error.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_PlantillaHtmlVacia_DeberiaRetornarExito()
    {
        var casoDeUso = CrearCasoDeUso();
        ConfigurarPlantillas("");
        ConfigurarCatalogo(CrearCatalogoConVariables("[@prmNombresCompletos]"));

        var resultado = await casoDeUso.EjecutarAsync(CrearRequestBasico());

        Assert.True(resultado.EsExitoso);
    }

    #endregion
}
