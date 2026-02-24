using Moq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioReemplazoVariables"/>.
/// </summary>
public class ServicioReemplazoVariablesPruebasUnitarias
{
    private readonly Mock<IServicioImagenes> _mockServicioImagenes;
    private readonly ServicioReemplazoVariables _servicio;

    private const string URL_BASE_CDN = "https://cdn.saludsa.com/imagenes";

    public ServicioReemplazoVariablesPruebasUnitarias()
    {
        _mockServicioImagenes = new Mock<IServicioImagenes>();
        _mockServicioImagenes.Setup(s => s.ObtenerUrlBaseCdn()).Returns(URL_BASE_CDN);
        _servicio = new ServicioReemplazoVariables(_mockServicioImagenes.Object);
    }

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

    #region Constructor

    /// <summary>
    /// Verifica que el constructor lance excepción cuando servicioImagenes es null
    /// </summary>
    [Fact]
    public void Constructor_ConServicioImagenesNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => new ServicioReemplazoVariables(null!));
        Assert.Equal("servicioImagenes", ex.ParamName);
    }

    #endregion

    #region ReemplazarVariables - Entradas vacías/null

    /// <summary>
    /// HTML null debería retornar null
    /// </summary>
    [Fact]
    public void ReemplazarVariables_HtmlNull_DeberiaRetornarNull()
    {
        var catalogo = CrearCatalogoConVariables("@prmNombres");
        var resultado = _servicio.ReemplazarVariables(null!, catalogo, CrearRequestBasico());
        Assert.Null(resultado);
    }

    /// <summary>
    /// HTML vacío debería retornar vacío
    /// </summary>
    [Fact]
    public void ReemplazarVariables_HtmlVacio_DeberiaRetornarVacio()
    {
        var catalogo = CrearCatalogoConVariables("@prmNombres");
        var resultado = _servicio.ReemplazarVariables(string.Empty, catalogo, CrearRequestBasico());
        Assert.Equal(string.Empty, resultado);
    }

    #endregion

    #region ReemplazarVariables - Variables de datos personales

    /// <summary>
    /// Debería reemplazar @prmNombres con NombresCompletos del request
    /// </summary>
    [Fact]
    public void ReemplazarVariables_PrmNombres_DeberiaReemplazar()
    {
        var catalogo = CrearCatalogoConVariables("@prmNombres");
        var request = CrearRequestBasico() with { NombresCompletos = "Juan Carlos Pérez López" };

        var resultado = _servicio.ReemplazarVariables("<p>@prmNombres</p>", catalogo, request);

        Assert.Equal("<p>Juan Carlos Pérez López</p>", resultado);
    }

    /// <summary>
    /// Debería reemplazar @prmIdentificacion con NumeroIdentificacion del request
    /// </summary>
    [Fact]
    public void ReemplazarVariables_PrmIdentificacion_DeberiaReemplazar()
    {
        var catalogo = CrearCatalogoConVariables("@prmIdentificacion");
        var request = CrearRequestBasico() with { NumeroIdentificacion = "1712345678" };

        var resultado = _servicio.ReemplazarVariables("<span>@prmIdentificacion</span>", catalogo, request);

        Assert.Equal("<span>1712345678</span>", resultado);
    }

    /// <summary>
    /// Debería reemplazar @prmTipoIdentificacion con TipoIdentificacion del request
    /// </summary>
    [Fact]
    public void ReemplazarVariables_PrmTipoIdentificacion_DeberiaReemplazar()
    {
        var catalogo = CrearCatalogoConVariables("@prmTipoIdentificacion");
        var request = CrearRequestBasico() with { TipoIdentificacion = "CÉDULA" };

        var resultado = _servicio.ReemplazarVariables("<td>@prmTipoIdentificacion</td>", catalogo, request);

        Assert.Equal("<td>CÉDULA</td>", resultado);
    }

    /// <summary>
    /// Debería reemplazar @prmEmail con SolicitanteEmail o AseguradoEmail
    /// </summary>
    [Fact]
    public void ReemplazarVariables_PrmEmail_DeberiaPreferirSolicitanteEmail()
    {
        var catalogo = CrearCatalogoConVariables("@prmEmail");
        var request = CrearRequestBasico() with
        {
            SolicitanteEmail = "solicitante@test.com",
            AseguradoEmail = "asegurado@test.com"
        };

        var resultado = _servicio.ReemplazarVariables("<p>@prmEmail</p>", catalogo, request);

        Assert.Equal("<p>solicitante@test.com</p>", resultado);
    }

    /// <summary>
    /// Debería usar AseguradoEmail como fallback si SolicitanteEmail es null
    /// </summary>
    [Fact]
    public void ReemplazarVariables_PrmEmail_DeberiaUsarFallbackAseguradoEmail()
    {
        var catalogo = CrearCatalogoConVariables("@prmEmail");
        var request = CrearRequestBasico() with { AseguradoEmail = "asegurado@test.com" };

        var resultado = _servicio.ReemplazarVariables("<p>@prmEmail</p>", catalogo, request);

        Assert.Equal("<p>asegurado@test.com</p>", resultado);
    }

    #endregion

    #region ReemplazarVariables - Variables de plan y póliza

    /// <summary>
    /// Debería reemplazar @prmPlan con NombrePlan
    /// </summary>
    [Fact]
    public void ReemplazarVariables_PrmPlan_DeberiaReemplazar()
    {
        var catalogo = CrearCatalogoConVariables("@prmPlan");
        var request = CrearRequestBasico() with { NombrePlan = "Familia Protegida" };

        var resultado = _servicio.ReemplazarVariables("<b>@prmPlan</b>", catalogo, request);

        Assert.Equal("<b>Familia Protegida</b>", resultado);
    }

    /// <summary>
    /// Debería reemplazar @prmNPoliza con NumeroPoliza
    /// </summary>
    [Fact]
    public void ReemplazarVariables_PrmNPoliza_DeberiaReemplazar()
    {
        var catalogo = CrearCatalogoConVariables("@prmNPoliza");
        var request = CrearRequestBasico() with { NumeroPoliza = "POL-2026-001" };

        var resultado = _servicio.ReemplazarVariables("<td>@prmNPoliza</td>", catalogo, request);

        Assert.Equal("<td>POL-2026-001</td>", resultado);
    }

    /// <summary>
    /// Debería reemplazar @prmPrecio con PrecioMensual formateado a 2 decimales
    /// </summary>
    [Fact]
    public void ReemplazarVariables_PrmPrecio_DeberiaFormatearConDosDecimales()
    {
        var catalogo = CrearCatalogoConVariables("@prmPrecio");
        var request = CrearRequestBasico() with { PrecioMensual = 125.5m };

        var resultado = _servicio.ReemplazarVariables("<td>@prmPrecio</td>", catalogo, request);

        Assert.Equal("<td>125.50</td>", resultado);
    }

    #endregion

    #region ReemplazarVariables - @directorio (URL base CDN)

    /// <summary>
    /// Debería reemplazar @directorio con la URL base del CDN
    /// </summary>
    [Fact]
    public void ReemplazarVariables_Directorio_DeberiaReemplazarConUrlCdn()
    {
        var catalogo = CrearCatalogoConVariables("[@directorio]");
        var request = CrearRequestBasico();

        var resultado = _servicio.ReemplazarVariables(
            "<img src='@directorio/logo.png' />", catalogo, request);

        Assert.Equal($"<img src='{URL_BASE_CDN}/logo.png' />", resultado);
    }

    #endregion

    #region ReemplazarVariables - Formato de variables con corchetes

    /// <summary>
    /// Debería manejar variables en formato [@variable] del catálogo (ya normalizado a @variable por pipeline)
    /// </summary>
    [Fact]
    public void ReemplazarVariables_VariableConCorchetesEnCatalogo_DeberiaReemplazar()
    {
        var catalogo = CrearCatalogoConVariables("[@prmNombres]");
        var request = CrearRequestBasico() with { NombresCompletos = "Ana María" };

        var resultado = _servicio.ReemplazarVariables("<p>@prmNombres</p>", catalogo, request);

        Assert.Equal("<p>Ana María</p>", resultado);
    }

    #endregion

    #region ReemplazarVariables - Variables de titular vs asegurado

    /// <summary>
    /// Debería reemplazar @prmNombresAsegurado con AseguradoNombresCompletos
    /// </summary>
    [Fact]
    public void ReemplazarVariables_PrmNombresAsegurado_DeberiaUsarAsegurado()
    {
        var catalogo = CrearCatalogoConVariables("@prmNombresAsegurado");
        var request = CrearRequestBasico() with
        {
            NombresCompletos = "Titular",
            AseguradoNombresCompletos = "Asegurado Nombre"
        };

        var resultado = _servicio.ReemplazarVariables("<p>@prmNombresAsegurado</p>", catalogo, request);

        Assert.Equal("<p>Asegurado Nombre</p>", resultado);
    }

    /// <summary>
    /// Debería usar NombresCompletos como fallback para @prmNombresAsegurado
    /// </summary>
    [Fact]
    public void ReemplazarVariables_PrmNombresAsegurado_FallbackATitular()
    {
        var catalogo = CrearCatalogoConVariables("@prmNombresAsegurado");
        var request = CrearRequestBasico() with { NombresCompletos = "Titular Nombre" };

        var resultado = _servicio.ReemplazarVariables("<p>@prmNombresAsegurado</p>", catalogo, request);

        Assert.Equal("<p>Titular Nombre</p>", resultado);
    }

    /// <summary>
    /// Debería reemplazar @prmNombresTitular con NombresCompletos del request
    /// </summary>
    [Fact]
    public void ReemplazarVariables_PrmNombresTitular_DeberiaReemplazar()
    {
        var catalogo = CrearCatalogoConVariables("@prmNombresTitular");
        var request = CrearRequestBasico() with { NombresCompletos = "Titular Completo" };

        var resultado = _servicio.ReemplazarVariables("<p>@prmNombresTitular</p>", catalogo, request);

        Assert.Equal("<p>Titular Completo</p>", resultado);
    }

    #endregion

    #region ReemplazarVariables - Variables de cuenta

    /// <summary>
    /// Debería reemplazar @prmTipoCuenta con limpieza aplicada
    /// </summary>
    [Fact]
    public void ReemplazarVariables_PrmTipoCuenta_DeberiaLimpiar()
    {
        var catalogo = CrearCatalogoConVariables("@prmTipoCuenta");
        var request = CrearRequestBasico() with { TipoCuenta = "CUENTA 1" };

        var resultado = _servicio.ReemplazarVariables("<td>@prmTipoCuenta</td>", catalogo, request);

        Assert.Equal("<td>CUENTA AHORROS</td>", resultado);
    }

    /// <summary>
    /// Debería marcar @prmEsCtaAhorro con X cuando TipoCuenta contiene AHORRO
    /// </summary>
    [Fact]
    public void ReemplazarVariables_PrmEsCtaAhorro_DeberiaMarcaConX()
    {
        var catalogo = CrearCatalogoConVariables("@prmEsCtaAhorro");
        var request = CrearRequestBasico() with { TipoCuenta = "CUENTA AHORROS" };

        var resultado = _servicio.ReemplazarVariables("<td>@prmEsCtaAhorro</td>", catalogo, request);

        Assert.Equal("<td>X</td>", resultado);
    }

    /// <summary>
    /// Debería dejar vacío @prmEsCtaCorriente cuando TipoCuenta es AHORROS
    /// </summary>
    [Fact]
    public void ReemplazarVariables_PrmEsCtaCorriente_VacioCuandoNoAplica()
    {
        var catalogo = CrearCatalogoConVariables("@prmEsCtaCorriente");
        var request = CrearRequestBasico() with { TipoCuenta = "CUENTA AHORROS" };

        var resultado = _servicio.ReemplazarVariables("<td>@prmEsCtaCorriente</td>", catalogo, request);

        Assert.Equal("<td></td>", resultado);
    }

    #endregion

    #region ReemplazarVariables - Variables de plan (marcado C/E/EC)

    /// <summary>
    /// Debería marcar @prmC1 con X para plan A con contenidos
    /// </summary>
    [Fact]
    public void ReemplazarVariables_PlanAContenido_DeberiaMarcaPrmC1()
    {
        var catalogo = CrearCatalogoConVariables("@prmC1", "@prmC2", "@prmC3", "@prmC4");
        var request = CrearRequestBasico() with
        {
            NombrePlan = "PLAN A ANUAL CONTENIDO",
            IsContentCovered = true,
            IsStructureCovered = false
        };

        var html = "@prmC1|@prmC2|@prmC3|@prmC4";
        var resultado = _servicio.ReemplazarVariables(html, catalogo, request);

        Assert.Equal("X|||", resultado);
    }

    /// <summary>
    /// Debería marcar @prmE2 con X para plan B con estructura
    /// </summary>
    [Fact]
    public void ReemplazarVariables_PlanBEstructura_DeberiaMarcaPrmE2()
    {
        var catalogo = CrearCatalogoConVariables("@prmE1", "@prmE2", "@prmE3", "@prmE4");
        var request = CrearRequestBasico() with
        {
            NombrePlan = "PLAN B ANUAL ESTRUCTURA",
            IsContentCovered = false,
            IsStructureCovered = true
        };

        var html = "@prmE1|@prmE2|@prmE3|@prmE4";
        var resultado = _servicio.ReemplazarVariables(html, catalogo, request);

        Assert.Equal("|X||", resultado);
    }

    /// <summary>
    /// Debería marcar @prmEC3 con X para plan C con estructura+contenidos
    /// </summary>
    [Fact]
    public void ReemplazarVariables_PlanCEstructuraYContenido_DeberiaMarcaPrmEC3()
    {
        var catalogo = CrearCatalogoConVariables("@prmEC1", "@prmEC2", "@prmEC3", "@prmEC4");
        var request = CrearRequestBasico() with
        {
            NombrePlan = "PLAN C ANUAL CONTENIDO Y ESTRUCTURA",
            IsContentCovered = true,
            IsStructureCovered = true
        };

        var html = "@prmEC1|@prmEC2|@prmEC3|@prmEC4";
        var resultado = _servicio.ReemplazarVariables(html, catalogo, request);

        Assert.Equal("||X|", resultado);
    }

    #endregion

    #region ReemplazarVariables - Múltiples variables simultáneas

    /// <summary>
    /// Debería reemplazar múltiples variables en un solo HTML
    /// </summary>
    [Fact]
    public void ReemplazarVariables_MultiplesVariables_DeberiaReemplazarTodas()
    {
        var catalogo = CrearCatalogoConVariables(
            "[@prmNombres]", "[@prmIdentificacion]", "[@prmPlan]", "[@directorio]");
        var request = CrearRequestBasico() with
        {
            NombresCompletos = "Juan Pérez",
            NumeroIdentificacion = "1700000000",
            NombrePlan = "Familia Protegida"
        };

        var html = "<p>@prmNombres - @prmIdentificacion</p><p>Plan: @prmPlan</p><img src='@directorio/logo.png'/>";
        var resultado = _servicio.ReemplazarVariables(html, catalogo, request);

        Assert.Contains("Juan Pérez", resultado);
        Assert.Contains("1700000000", resultado);
        Assert.Contains("Familia Protegida", resultado);
        Assert.Contains(URL_BASE_CDN, resultado);
    }

    #endregion

    #region ReemplazarVariables - Variables no mapeadas

    /// <summary>
    /// Variables del catálogo no mapeadas en el diccionario deberían resolverse como vacío
    /// </summary>
    [Fact]
    public void ReemplazarVariables_VariableNoMapeada_DeberiaResolverVacio()
    {
        var catalogo = CrearCatalogoConVariables("@variableInventada");
        var request = CrearRequestBasico();

        var resultado = _servicio.ReemplazarVariables("<p>@variableInventada</p>", catalogo, request);

        Assert.Equal("<p></p>", resultado);
    }

    #endregion

    #region ReemplazarVariables - Solo procesa variables activas del catálogo

    /// <summary>
    /// Variables inactivas del catálogo no deberían reemplazarse
    /// </summary>
    [Fact]
    public void ReemplazarVariables_VariableInactiva_NoDeberiaReemplazar()
    {
        var catalogo = new CatalogoCompleto
        {
            Codigo = "CERTIFICADOS",
            Variables =
            [
                new CatalogoVariable { CodigoVariable = "@prmNombres", EstaActiva = false, Orden = 1 }
            ]
        };
        var request = CrearRequestBasico() with { NombresCompletos = "Test" };

        var resultado = _servicio.ReemplazarVariables("<p>@prmNombres</p>", catalogo, request);

        Assert.Equal("<p>@prmNombres</p>", resultado);
    }

    #endregion

    #region ReemplazarVariables - Case insensitive

    /// <summary>
    /// El reemplazo debería ser case insensitive
    /// </summary>
    [Fact]
    public void ReemplazarVariables_DiferenteCasing_DeberiaReemplazar()
    {
        var catalogo = CrearCatalogoConVariables("@prmNombres");
        var request = CrearRequestBasico() with { NombresCompletos = "Test" };

        var resultado = _servicio.ReemplazarVariables("<p>@PRMNOMBRES</p>", catalogo, request);

        Assert.Equal("<p>Test</p>", resultado);
    }

    #endregion

    #region NormalizarCodigoVariable

    /// <summary>
    /// Debería eliminar corchetes y agregar @ si falta
    /// </summary>
    [Theory]
    [InlineData("[@prmNombres]", "@prmNombres")]
    [InlineData("@prmNombres", "@prmNombres")]
    [InlineData("prmNombres", "@prmNombres")]
    [InlineData("[@directorio]", "@directorio")]
    [InlineData(" @prmNombres ", "@prmNombres")]
    public void NormalizarCodigoVariable_DeberiaRetornarFormatoCanonico(string entrada, string esperado)
    {
        var resultado = ConstructorDiccionarioVariables.NormalizarCodigoVariable(entrada);
        Assert.Equal(esperado, resultado);
    }

    #endregion

    #region LimpiarTipoCuenta

    /// <summary>
    /// Debería normalizar los tipos de cuenta conocidos
    /// </summary>
    [Theory]
    [InlineData("CUENTA 1", "CUENTA AHORROS")]
    [InlineData("AHORROS", "CUENTA AHORROS")]
    [InlineData("CUENTA 2", "CUENTA CORRIENTE")]
    [InlineData("CORRIENTE", "CUENTA CORRIENTE")]
    [InlineData("TARJETA 13", "TARJETA MASTER CARD")]
    [InlineData("MASTERCARD", "TARJETA MASTER CARD")]
    [InlineData("MASTER CARD", "TARJETA MASTER CARD")]
    [InlineData("TARJETA 14", "TARJETA VISA")]
    [InlineData("VISA", "TARJETA VISA")]
    [InlineData("1", "CUENTA AHORROS")]
    [InlineData("2", "CUENTA CORRIENTE")]
    [InlineData("13", "TARJETA MASTER CARD")]
    [InlineData("14", "TARJETA VISA")]
    [InlineData("17", "CUENTA DIGITAL")]
    [InlineData("CUENTA AHORROS", "CUENTA AHORROS")]
    [InlineData("CUENTA CORRIENTE", "CUENTA CORRIENTE")]
    [InlineData("CUENTA DIGITAL", "CUENTA DIGITAL")]
    [InlineData("TARJETA MASTER CARD", "TARJETA MASTER CARD")]
    [InlineData("TARJETA VISA", "TARJETA VISA")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void LimpiarTipoCuenta_DeberiaRetornarValorNormalizado(string? entrada, string esperado)
    {
        var resultado = ConstructorDiccionarioVariables.LimpiarTipoCuenta(entrada ?? string.Empty);
        Assert.Equal(esperado, resultado);
    }

    #endregion

    #region ExtraerNombres y Apellidos

    /// <summary>
    /// Debería extraer la primera mitad como nombres
    /// </summary>
    [Theory]
    [InlineData("Juan Carlos Pérez López", "Juan Carlos")]
    [InlineData("Ana María", "Ana")]
    [InlineData("Nombre", "Nombre")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void ExtraerNombresDesdeNombreCompleto_DeberiaRetornarPrimeraMitad(string? entrada, string esperado)
    {
        var resultado = ConstructorDiccionarioVariables.ExtraerNombresDesdeNombreCompleto(entrada);
        Assert.Equal(esperado, resultado);
    }

    /// <summary>
    /// Debería extraer la segunda mitad como apellidos
    /// </summary>
    [Theory]
    [InlineData("Juan Carlos Pérez López", "Pérez López")]
    [InlineData("Ana María", "María")]
    [InlineData("Nombre", "")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void ExtraerApellidosDesdeNombreCompleto_DeberiaRetornarSegundaMitad(string? entrada, string esperado)
    {
        var resultado = ConstructorDiccionarioVariables.ExtraerApellidosDesdeNombreCompleto(entrada);
        Assert.Equal(esperado, resultado);
    }

    #endregion

    #region ReemplazarVariables - @valuesContent / @prmCoberturas

    /// <summary>
    /// Debería reemplazar @valuesContent con HtmlCoberturas procesado
    /// </summary>
    [Fact]
    public void ReemplazarVariables_ValuesContent_DeberiaReemplazarConCoberturas()
    {
        var catalogo = CrearCatalogoConVariables("@valuesContent");
        var request = CrearRequestBasico() with
        {
            HtmlCoberturas = "<table><tr><td>Cobertura 1</td><td>$1000</td></tr></table>"
        };

        var resultado = _servicio.ReemplazarVariables("<div>@valuesContent</div>", catalogo, request);

        Assert.DoesNotContain("@valuesContent", resultado);
        Assert.Contains("Cobertura 1", resultado);
    }

    #endregion

    #region ReemplazarVariables - Tarjetas

    /// <summary>
    /// Debería marcar @prmEsTarMastercard cuando tipoCuenta contiene MASTER
    /// </summary>
    [Fact]
    public void ReemplazarVariables_EsTarMastercard_DeberiaMarcaConX()
    {
        var catalogo = CrearCatalogoConVariables("@prmEsTarMastercard");
        var request = CrearRequestBasico() with { TipoCuenta = "TARJETA MASTER CARD" };

        var resultado = _servicio.ReemplazarVariables("<td>@prmEsTarMastercard</td>", catalogo, request);

        Assert.Equal("<td>X</td>", resultado);
    }

    /// <summary>
    /// Debería marcar @prmEsTarVisa cuando tipoCuenta contiene VISA
    /// </summary>
    [Fact]
    public void ReemplazarVariables_EsTarVisa_DeberiaMarcaConX()
    {
        var catalogo = CrearCatalogoConVariables("@prmEsTarVisa");
        var request = CrearRequestBasico() with { TipoCuenta = "TARJETA VISA" };

        var resultado = _servicio.ReemplazarVariables("<td>@prmEsTarVisa</td>", catalogo, request);

        Assert.Equal("<td>X</td>", resultado);
    }

    #endregion

    #region EsTipoCuenta / EsTipoTarjeta

    /// <summary>
    /// Debería identificar correctamente tipos de cuenta bancaria
    /// </summary>
    [Theory]
    [InlineData("CUENTA AHORROS", true)]
    [InlineData("CUENTA CORRIENTE", true)]
    [InlineData("CUENTA DIGITAL", true)]
    [InlineData("AHORROS", true)]
    [InlineData("CORRIENTE", true)]
    [InlineData("1", true)]
    [InlineData("2", true)]
    [InlineData("17", true)]
    [InlineData("CUENTA", true)]
    [InlineData("TARJETA VISA", false)]
    [InlineData("TARJETA MASTER CARD", false)]
    [InlineData("VISA", false)]
    [InlineData("13", false)]
    [InlineData("14", false)]
    [InlineData(null, false)]
    [InlineData("", false)]
    public void EsTipoCuenta_DeberiaIdentificarCorrectamente(string? tipoCuenta, bool esperado)
    {
        var resultado = ConstructorDiccionarioVariables.EsTipoCuenta(tipoCuenta);
        Assert.Equal(esperado, resultado);
    }

    /// <summary>
    /// Debería identificar correctamente tipos de tarjeta de crédito
    /// </summary>
    [Theory]
    [InlineData("TARJETA VISA", true)]
    [InlineData("TARJETA MASTER CARD", true)]
    [InlineData("VISA", true)]
    [InlineData("MASTERCARD", true)]
    [InlineData("TARJETA", true)]
    [InlineData("13", true)]
    [InlineData("14", true)]
    [InlineData("CUENTA AHORROS", false)]
    [InlineData("CUENTA CORRIENTE", false)]
    [InlineData("1", false)]
    [InlineData("2", false)]
    [InlineData(null, false)]
    [InlineData("", false)]
    public void EsTipoTarjeta_DeberiaIdentificarCorrectamente(string? tipoCuenta, bool esperado)
    {
        var resultado = ConstructorDiccionarioVariables.EsTipoTarjeta(tipoCuenta);
        Assert.Equal(esperado, resultado);
    }

    #endregion

    #region @prmNCuenta y @prmNTarjeta - Número según tipo de pago

    /// <summary>
    /// @prmNCuenta debería mostrar el número solo cuando es cuenta bancaria
    /// </summary>
    [Fact]
    public void ReemplazarVariables_NCuenta_CuandoEsCuenta_DeberiaMostrarNumero()
    {
        var catalogo = CrearCatalogoConVariables("@prmNCuenta");
        var request = CrearRequestBasico() with
        {
            TipoCuenta = "CUENTA AHORROS",
            NumeroCuenta = "1234567890"
        };

        var resultado = _servicio.ReemplazarVariables("<td>@prmNCuenta</td>", catalogo, request);

        Assert.Equal("<td>1234567890</td>", resultado);
    }

    /// <summary>
    /// @prmNCuenta debería mostrar el número cuando es tarjeta (para "Nro." en autorización de débito del certificado)
    /// </summary>
    [Fact]
    public void ReemplazarVariables_NCuenta_CuandoEsTarjeta_DeberiaMostrarNumero()
    {
        var catalogo = CrearCatalogoConVariables("@prmNCuenta");
        var request = CrearRequestBasico() with
        {
            TipoCuenta = "TARJETA VISA",
            NumeroCuenta = "4111111111111111"
        };

        var resultado = _servicio.ReemplazarVariables("<td>@prmNCuenta</td>", catalogo, request);

        Assert.Equal("<td>4111111111111111</td>", resultado);
    }

    /// <summary>
    /// @prmNTarjeta debería mostrar el número solo cuando es tarjeta
    /// </summary>
    [Fact]
    public void ReemplazarVariables_NTarjeta_CuandoEsTarjeta_DeberiaMostrarNumero()
    {
        var catalogo = CrearCatalogoConVariables("@prmNTarjeta");
        var request = CrearRequestBasico() with
        {
            TipoCuenta = "TARJETA MASTER CARD",
            NumeroCuenta = "5555444433332222"
        };

        var resultado = _servicio.ReemplazarVariables("<td>@prmNTarjeta</td>", catalogo, request);

        Assert.Equal("<td>5555444433332222</td>", resultado);
    }

    /// <summary>
    /// @prmNTarjeta debería estar vacío cuando es cuenta bancaria
    /// </summary>
    [Fact]
    public void ReemplazarVariables_NTarjeta_CuandoEsCuenta_DeberiaEstarVacio()
    {
        var catalogo = CrearCatalogoConVariables("@prmNTarjeta");
        var request = CrearRequestBasico() with
        {
            TipoCuenta = "CUENTA CORRIENTE",
            NumeroCuenta = "9876543210"
        };

        var resultado = _servicio.ReemplazarVariables("<td>@prmNTarjeta</td>", catalogo, request);

        Assert.Equal("<td></td>", resultado);
    }

    #endregion

    #region @prmMensual / @prmAnual - Forma de pago

    /// <summary>
    /// Debería identificar correctamente la forma de pago desde el nombre del plan
    /// </summary>
    [Theory]
    [InlineData("PLAN A MENSUAL CONTENIDO", "MENSUAL", "X")]
    [InlineData("PLAN A ANUAL CONTENIDO", "MENSUAL", "")]
    [InlineData("PLAN A ANUAL CONTENIDO", "ANUAL", "X")]
    [InlineData("PLAN A MENSUAL CONTENIDO", "ANUAL", "")]
    [InlineData(null, "MENSUAL", "")]
    [InlineData("", "ANUAL", "")]
    public void EsFormaPago_DeberiaResolverCorrectamente(string? nombrePlan, string frecuencia, string esperado)
    {
        var resultado = ConstructorDiccionarioVariables.EsFormaPago(nombrePlan, frecuencia);
        Assert.Equal(esperado, resultado);
    }

    /// <summary>
    /// @prmMensual debería marcarse con X cuando el plan es mensual
    /// </summary>
    [Fact]
    public void ReemplazarVariables_Mensual_PlanMensual_DeberiaMarcaConX()
    {
        var catalogo = CrearCatalogoConVariables("@prmMensual");
        var request = CrearRequestBasico() with { NombrePlan = "PLAN A MENSUAL CONTENIDO" };

        var resultado = _servicio.ReemplazarVariables("<td>@prmMensual</td>", catalogo, request);

        Assert.Equal("<td>X</td>", resultado);
    }

    /// <summary>
    /// @prmAnual debería marcarse con X cuando el plan es anual
    /// </summary>
    [Fact]
    public void ReemplazarVariables_Anual_PlanAnual_DeberiaMarcaConX()
    {
        var catalogo = CrearCatalogoConVariables("@prmAnual");
        var request = CrearRequestBasico() with { NombrePlan = "PLAN A ANUAL CONTENIDO" };

        var resultado = _servicio.ReemplazarVariables("<td>@prmAnual</td>", catalogo, request);

        Assert.Equal("<td>X</td>", resultado);
    }

    /// <summary>
    /// @prmMensual debería estar vacío cuando el plan es anual
    /// </summary>
    [Fact]
    public void ReemplazarVariables_Mensual_PlanAnual_DeberiaEstarVacio()
    {
        var catalogo = CrearCatalogoConVariables("@prmMensual");
        var request = CrearRequestBasico() with { NombrePlan = "PLAN B ANUAL ESTRUCTURA" };

        var resultado = _servicio.ReemplazarVariables("<td>@prmMensual</td>", catalogo, request);

        Assert.Equal("<td></td>", resultado);
    }

    #endregion

    #region DeterminarFormaPago

    /// <summary>
    /// Debería determinar la forma de pago correcta desde el nombre del plan
    /// </summary>
    [Theory]
    [InlineData("PLAN A MENSUAL CONTENIDO", "MENSUAL")]
    [InlineData("PLAN B ANUAL ESTRUCTURA", "ANUAL")]
    [InlineData("PLAN C CONTENIDO", "")]
    [InlineData(null, "")]
    [InlineData("", "")]
    public void DeterminarFormaPago_DeberiaResolverCorrectamente(string? nombrePlan, string esperado)
    {
        var resultado = ConstructorDiccionarioVariables.DeterminarFormaPago(nombrePlan);
        Assert.Equal(esperado, resultado);
    }

    #endregion

    #region @prmEsTarjeta - Marca genérica de tarjeta

    /// <summary>
    /// @prmEsTarjeta debería marcarse con X cuando es tarjeta
    /// </summary>
    [Fact]
    public void ReemplazarVariables_EsTarjeta_CuandoEsTarjeta_DeberiaMarcaConX()
    {
        var catalogo = CrearCatalogoConVariables("@prmEsTarjeta");
        var request = CrearRequestBasico() with { TipoCuenta = "TARJETA VISA" };

        var resultado = _servicio.ReemplazarVariables("<td>@prmEsTarjeta</td>", catalogo, request);

        Assert.Equal("<td>X</td>", resultado);
    }

    /// <summary>
    /// @prmEsTarjeta debería estar vacío cuando es cuenta
    /// </summary>
    [Fact]
    public void ReemplazarVariables_EsTarjeta_CuandoEsCuenta_DeberiaEstarVacio()
    {
        var catalogo = CrearCatalogoConVariables("@prmEsTarjeta");
        var request = CrearRequestBasico() with { TipoCuenta = "CUENTA AHORROS" };

        var resultado = _servicio.ReemplazarVariables("<td>@prmEsTarjeta</td>", catalogo, request);

        Assert.Equal("<td></td>", resultado);
    }

    #endregion

    #region Escenario completo - Sección Autorización de Débito

    /// <summary>
    /// Debería reemplazar correctamente todas las variables de pago cuando es cuenta corriente
    /// </summary>
    [Fact]
    public void ReemplazarVariables_SeccionPago_CuentaCorriente_DeberiaReemplazarTodo()
    {
        var catalogo = CrearCatalogoConVariables(
            "@prmEsCtaAhorro", "@prmEsCtaCorriente",
            "@prmNCuenta", "@prmEsTarVisa", "@prmEsTarMastercard",
            "@prmNTarjeta", "@prmMensual", "@prmAnual");

        var request = CrearRequestBasico() with
        {
            TipoCuenta = "CUENTA CORRIENTE",
            NumeroCuenta = "9876543210",
            NombrePlan = "PLAN A ANUAL CONTENIDO"
        };

        var html = "<td>@prmEsCtaAhorro</td><td>@prmEsCtaCorriente</td><td>@prmNCuenta</td>" +
                   "<td>@prmEsTarVisa</td><td>@prmEsTarMastercard</td><td>@prmNTarjeta</td>" +
                   "<td>@prmMensual</td><td>@prmAnual</td>";

        var resultado = _servicio.ReemplazarVariables(html, catalogo, request);

        Assert.Equal("<td></td><td>X</td><td>9876543210</td><td></td><td></td><td></td><td></td><td>X</td>", resultado);
    }

    /// <summary>
    /// Debería reemplazar correctamente todas las variables de pago cuando es tarjeta Visa
    /// </summary>
    [Fact]
    public void ReemplazarVariables_SeccionPago_TarjetaVisa_DeberiaReemplazarTodo()
    {
        var catalogo = CrearCatalogoConVariables(
            "@prmEsCtaAhorro", "@prmEsCtaCorriente",
            "@prmNCuenta", "@prmEsTarVisa", "@prmEsTarMastercard",
            "@prmNTarjeta", "@prmMensual", "@prmAnual");

        var request = CrearRequestBasico() with
        {
            TipoCuenta = "TARJETA VISA",
            NumeroCuenta = "4111111111111111",
            NombrePlan = "PLAN B MENSUAL ESTRUCTURA"
        };

        var html = "<td>@prmEsCtaAhorro</td><td>@prmEsCtaCorriente</td><td>@prmNCuenta</td>" +
                   "<td>@prmEsTarVisa</td><td>@prmEsTarMastercard</td><td>@prmNTarjeta</td>" +
                   "<td>@prmMensual</td><td>@prmAnual</td>";

        var resultado = _servicio.ReemplazarVariables(html, catalogo, request);

        // @prmNCuenta y @prmNTarjeta muestran el número cuando es tarjeta (columnas 3 y 6)
        Assert.Equal("<td></td><td></td><td>4111111111111111</td><td>X</td><td></td><td>4111111111111111</td><td>X</td><td></td>", resultado);
    }

    #endregion
}
