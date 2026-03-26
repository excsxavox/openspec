namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Helpers;

/// <summary>
/// Handler HTTP personalizado para pruebas que permite configurar respuestas mockeadas
/// </summary>
internal class MockHttpMessageHandler : DelegatingHandler
{
    private readonly Func<HttpRequestMessage, Task<HttpResponseMessage>> _handlerFunc;

    /// <summary>
    /// Inicializa una nueva instancia del handler mockeado
    /// </summary>
    public MockHttpMessageHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> handlerFunc)
    {
        _handlerFunc = handlerFunc;
    }

    /// <summary>
    /// Envía la solicitud HTTP usando el handler configurado
    /// </summary>
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        return _handlerFunc(request);
    }
}
