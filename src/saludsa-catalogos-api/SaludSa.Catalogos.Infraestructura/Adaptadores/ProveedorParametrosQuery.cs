using Microsoft.AspNetCore.Http;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;

namespace SaludSa.Catalogos.Infraestructura.Adaptadores;

/// <summary>
/// Adaptador que proporciona acceso a los parámetros de query string del HttpContext
/// </summary>
public class ProveedorParametrosQuery : IProveedorParametrosQuery
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public ProveedorParametrosQuery(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Dictionary<string, string> ObtenerParametros()
    {
        var httpContext = _httpContextAccessor.HttpContext;
        
        if (httpContext == null)
        {
            return new Dictionary<string, string>();
        }

        return httpContext.Request.Query
            .ToDictionary(p => p.Key, p => p.Value.ToString());
    }
}
