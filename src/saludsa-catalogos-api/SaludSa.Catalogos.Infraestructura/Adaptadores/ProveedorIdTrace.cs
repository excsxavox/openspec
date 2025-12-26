using Microsoft.AspNetCore.Http;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;

namespace SaludSa.Catalogos.Infraestructura.Adaptadores;

/// <summary>
/// Implementación del proveedor de ID de trace y ruta usando HttpContext
/// </summary>
public class ProveedorIdTrace : IProveedorIdTrace
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public ProveedorIdTrace(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public string ObtenerIdTrace()
    {
        return _httpContextAccessor.HttpContext?.TraceIdentifier ?? string.Empty;
    }

    public string ObtenerRutaActual()
    {
        return _httpContextAccessor.HttpContext?.Request.Path.Value ?? string.Empty;
    }
}

