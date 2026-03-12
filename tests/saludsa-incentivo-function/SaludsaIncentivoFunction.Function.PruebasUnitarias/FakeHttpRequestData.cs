using System.Collections.Specialized;
using System.Net;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

namespace SaludSa.IncentivoFunction.Function.PruebasUnitarias;

/// <summary>
/// Implementación fake de <see cref="HttpRequestData"/> para pruebas unitarias.
/// Permite configurar la URL (query string) y devuelve <see cref="FakeHttpResponseData"/> en CreateResponse.
/// </summary>
public sealed class FakeHttpRequestData : HttpRequestData
{
    private readonly Uri _url;

    public FakeHttpRequestData(FunctionContext context, string? queryString = null)
        : base(context)
    {
        var baseUri = new Uri("https://localhost/api/incentivos");
        _url = string.IsNullOrEmpty(queryString)
            ? baseUri
            : new Uri(baseUri, "?" + queryString.TrimStart('?'));
    }

    public override HttpResponseData CreateResponse() => new FakeHttpResponseData(FunctionContext);

    public override Uri Url => _url;
    public override Stream Body => Stream.Null;
    public override HttpHeadersCollection Headers => new();
    public override IReadOnlyCollection<IHttpCookie> Cookies => Array.Empty<IHttpCookie>();
    public override IEnumerable<System.Security.Claims.ClaimsIdentity> Identities => Array.Empty<System.Security.Claims.ClaimsIdentity>();
    public override string Method => "GET";
}
