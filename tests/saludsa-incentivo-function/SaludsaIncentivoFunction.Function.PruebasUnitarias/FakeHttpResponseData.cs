using System.Net;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Moq;

namespace SaludSa.IncentivoFunction.Function.PruebasUnitarias;

/// <summary>
/// Implementación fake de <see cref="HttpResponseData"/> para pruebas unitarias.
/// </summary>
public sealed class FakeHttpResponseData : HttpResponseData
{
    public FakeHttpResponseData(FunctionContext context)
        : base(context)
    {
        Body = new MemoryStream();
        Headers = new HttpHeadersCollection();
        Cookies = Mock.Of<HttpCookies>();
    }

    public override HttpStatusCode StatusCode { get; set; }
    public override HttpHeadersCollection Headers { get; set; }
    public override Stream Body { get; set; }
    public override HttpCookies Cookies { get; }
}
