using System.Net;
using System.Text;
using Moq;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;
using SaludSa.Autenticacion.Infraestructura.Servicios;

namespace SaludSa.Autenticacion.Core.PruebasUnitarias.Infraestructura.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioIntercambioTokenMicrosoft"/>.
/// </summary>
public class ServicioIntercambioTokenMicrosoftPruebasUnitarias
{
    private const string UrlTokenInterno = "https://login.microsoftonline.com/tenant/oauth2/v2.0/token";
    private const string UrlGraphInterno = "https://graph.microsoft.com/v1.0/me";

    /// <summary>
    /// Usuario externo (CIAM): no llama a configuración interna ni a Graph; retorna placeholder vacío.
    /// </summary>
    [Fact]
    public async Task ObtenerInfoUsuarioAsync_CuandoEsExterno_DeberiaRetornarPlaceholderSinLlamarGraph()
    {
        var proveedor = new Mock<IProveedorConfiguracionOAuth>();
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient("MicrosoftOAuth")).Returns(new HttpClient());

        var servicio = new ServicioIntercambioTokenMicrosoft(proveedor.Object, factory.Object);

        var resultado = await servicio.ObtenerInfoUsuarioAsync("token-fake", esInterno: false);

        Assert.NotNull(resultado);
        Assert.Equal(string.Empty, resultado.Correo);
        Assert.Equal(string.Empty, resultado.NombreCompleto);
        Assert.Equal(string.Empty, resultado.IdExterno);
        proveedor.Verify(p => p.ObtenerConfiguracionInternaAsync(), Times.Never);
    }

    /// <summary>
    /// Intercambio exitoso debe mapear access token, tipo y expiración.
    /// </summary>
    [Fact]
    public async Task IntercambiarCodigoPorTokenAsync_RespuestaValida_DebeMapearToken()
    {
        const string json = """{"access_token":"access-xyz","token_type":"Bearer","expires_in":7200,"refresh_token":"ref-1","id_token":"id-1"}""";
        var handler = new ManejadorHttpPrueba(req =>
        {
            Assert.Equal(HttpMethod.Post, req.Method);
            Assert.Equal(UrlTokenInterno, req.RequestUri!.ToString());
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
        });
        var servicio = CrearServicio(handler, crearConfiguracionInternaCompleta());

        var token = await servicio.IntercambiarCodigoPorTokenAsync(
            "codigo-auth",
            esInterno: true,
            "https://app/callback",
            "pkce-verifier");

        Assert.Equal("access-xyz", token.AccessToken);
        Assert.Equal("Bearer", token.TokenType);
        Assert.Equal(7200, token.ExpiresIn);
        Assert.Equal("ref-1", token.RefreshToken);
        Assert.Equal("id-1", token.IdToken);
    }

    /// <summary>
    /// El cuerpo POST debe incluir code_verifier cuando se proporciona (PKCE).
    /// </summary>
    [Fact]
    public async Task IntercambiarCodigoPorTokenAsync_ConCodeVerifier_DebeEnviarPkceEnFormulario()
    {
        HttpRequestMessage? capturada = null;
        var handler = new ManejadorHttpPrueba(req =>
        {
            capturada = req;
            return RespuestaTokenMinima();
        });
        var servicio = CrearServicio(handler, crearConfiguracionInternaCompleta());

        await servicio.IntercambiarCodigoPorTokenAsync("c", true, "https://r", "verifier-pkce");

        Assert.NotNull(capturada);
        var cuerpo = await capturada!.Content!.ReadAsStringAsync();
        Assert.Contains("code_verifier=verifier-pkce", cuerpo, StringComparison.Ordinal);
        Assert.Contains("client_secret=secreto", cuerpo, StringComparison.Ordinal);
    }

    /// <summary>
    /// Configuración interna sin ClientId debe fallar antes de HTTP.
    /// </summary>
    [Fact]
    public async Task IntercambiarCodigoPorTokenAsync_ConfiguracionSinClientId_DebeLanzar()
    {
        var handler = new ManejadorHttpPrueba(_ => throw new InvalidOperationException("no debe llamarse"));
        var cfg = new ConfiguracionOAuthInterno(
            TenantId: "t",
            ClientId: "",
            ClientSecret: "s",
            RedirectUri: "https://r",
            TokenEndpoint: UrlTokenInterno,
            UserInfoEndpoint: UrlGraphInterno);
        var servicio = CrearServicio(handler, cfg);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.IntercambiarCodigoPorTokenAsync("c", true, "https://r"));

        Assert.Contains("incompleta", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Respuesta HTTP de error del STS debe lanzar con código de estado.
    /// </summary>
    [Fact]
    public async Task IntercambiarCodigoPorTokenAsync_ErrorHttp_DebeLanzarInvalidOperationException()
    {
        var handler = new ManejadorHttpPrueba(_ => new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = new StringContent("{\"error\":\"invalid_grant\"}", Encoding.UTF8, "application/json")
        });
        var servicio = CrearServicio(handler, crearConfiguracionInternaCompleta());

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.IntercambiarCodigoPorTokenAsync("c", true, "https://r"));

        Assert.Contains("BadRequest", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// JSON sin access_token debe fallar al mapear.
    /// </summary>
    [Fact]
    public async Task IntercambiarCodigoPorTokenAsync_SinAccessToken_DebeLanzar()
    {
        var json = """{"token_type":"Bearer","expires_in":3600}""";
        var handler = new ManejadorHttpPrueba(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });
        var servicio = CrearServicio(handler, crearConfiguracionInternaCompleta());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.IntercambiarCodigoPorTokenAsync("c", true, "https://r"));
    }

    /// <summary>
    /// Usuario interno: Graph devuelve perfil y se mapea correo y nombre.
    /// </summary>
    [Fact]
    public async Task ObtenerInfoUsuarioAsync_Interno_GraphOk_DebeMapearUsuario()
    {
        var jsonUsuario = """{"id":"oid-1","userPrincipalName":"interno@empresa.com","displayName":"Usuario Prueba"}""";
        var handler = new ManejadorHttpPrueba(req =>
        {
            Assert.Equal(HttpMethod.Get, req.Method);
            Assert.Equal(UrlGraphInterno, req.RequestUri!.ToString());
            Assert.Equal("Bearer", req.Headers.Authorization!.Scheme);
            Assert.Equal("graph-token", req.Headers.Authorization.Parameter);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(jsonUsuario, Encoding.UTF8, "application/json")
            };
        });
        var servicio = CrearServicio(handler, crearConfiguracionInternaCompleta());

        var info = await servicio.ObtenerInfoUsuarioAsync("graph-token", esInterno: true);

        Assert.Equal("interno@empresa.com", info.Correo);
        Assert.Equal("Usuario Prueba", info.NombreCompleto);
        Assert.Equal("oid-1", info.IdExterno);
    }

    /// <summary>
    /// Graph responde error: debe propagar excepción.
    /// </summary>
    [Fact]
    public async Task ObtenerInfoUsuarioAsync_Interno_GraphError_DebeLanzar()
    {
        var handler = new ManejadorHttpPrueba(_ => new HttpResponseMessage(HttpStatusCode.Unauthorized));
        var servicio = CrearServicio(handler, crearConfiguracionInternaCompleta());

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.ObtenerInfoUsuarioAsync("token", esInterno: true));

        Assert.Contains("Unauthorized", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Sin UserInfoEndpoint en configuración interna no debe llamar a Graph.
    /// </summary>
    [Fact]
    public async Task ObtenerInfoUsuarioAsync_Interno_SinUserInfoEndpoint_DebeLanzar()
    {
        var handler = new ManejadorHttpPrueba(_ => throw new InvalidOperationException("no http"));
        var cfg = new ConfiguracionOAuthInterno("t", "cid", "sec", "https://r", UrlTokenInterno, UserInfoEndpoint: "");
        var servicio = CrearServicio(handler, cfg);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.ObtenerInfoUsuarioAsync("t", esInterno: true));

        Assert.Contains("UserInfoEndpoint", ex.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// Respuesta Graph vacía o no deserializable debe fallar.
    /// </summary>
    [Fact]
    public async Task ObtenerInfoUsuarioAsync_Interno_JsonInvalido_DebeLanzar()
    {
        var handler = new ManejadorHttpPrueba(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("null", Encoding.UTF8, "application/json")
        });
        var servicio = CrearServicio(handler, crearConfiguracionInternaCompleta());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.ObtenerInfoUsuarioAsync("t", esInterno: true));
    }

    /// <summary>
    /// Flujo externo usa configuración externa y endpoint de token externo.
    /// </summary>
    [Fact]
    public async Task IntercambiarCodigoPorTokenAsync_Externo_DebeUsarConfiguracionExterna()
    {
        const string urlTokenExterno = "https://tenant.ciamlogin.com/oauth2/token";
        var handler = new ManejadorHttpPrueba(req =>
        {
            Assert.Equal(urlTokenExterno, req.RequestUri!.ToString());
            return RespuestaTokenMinima();
        });
        var proveedor = new Mock<IProveedorConfiguracionOAuth>();
        proveedor.Setup(p => p.ObtenerConfiguracionExternaAsync()).ReturnsAsync(
            new ConfiguracionOAuthExterno(
                "miTenant",
                "tid",
                "pol",
                "cid-ext",
                "sec-ext",
                "https://cb",
                urlTokenExterno,
                "https://userinfo"));
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient("MicrosoftOAuth")).Returns(new HttpClient(handler));

        var servicio = new ServicioIntercambioTokenMicrosoft(proveedor.Object, factory.Object);

        await servicio.IntercambiarCodigoPorTokenAsync("code-ext", esInterno: false, "https://cb");

        proveedor.Verify(p => p.ObtenerConfiguracionInternaAsync(), Times.Never);
    }

    private static ConfiguracionOAuthInterno crearConfiguracionInternaCompleta()
    {
        return new ConfiguracionOAuthInterno(
            TenantId: "tenant",
            ClientId: "cliente-id",
            ClientSecret: "secreto",
            RedirectUri: "https://app/cb",
            TokenEndpoint: UrlTokenInterno,
            UserInfoEndpoint: UrlGraphInterno);
    }

    private static ServicioIntercambioTokenMicrosoft CrearServicio(
        HttpMessageHandler handler,
        ConfiguracionOAuthInterno configuracionInterna)
    {
        var proveedor = new Mock<IProveedorConfiguracionOAuth>();
        proveedor.Setup(p => p.ObtenerConfiguracionInternaAsync()).ReturnsAsync(configuracionInterna);
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient("MicrosoftOAuth")).Returns(new HttpClient(handler));
        return new ServicioIntercambioTokenMicrosoft(proveedor.Object, factory.Object);
    }

    private static HttpResponseMessage RespuestaTokenMinima()
    {
        const string json = """{"access_token":"a","token_type":"Bearer","expires_in":60}""";
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
    }

    /// <summary>
    /// Delegación de respuestas HTTP determinísticas para pruebas.
    /// </summary>
    private sealed class ManejadorHttpPrueba : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

        /// <summary>
        /// Crea un manejador que delega en la función indicada.
        /// </summary>
        public ManejadorHttpPrueba(Func<HttpRequestMessage, HttpResponseMessage> responder)
        {
            _responder = responder;
        }

        /// <inheritdoc />
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(_responder(request));
        }
    }
}
