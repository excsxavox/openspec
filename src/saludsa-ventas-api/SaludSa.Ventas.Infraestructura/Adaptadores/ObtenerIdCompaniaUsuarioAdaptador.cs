using Microsoft.AspNetCore.Http;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Adaptadores;

/// <summary>
/// Adaptador que obtiene el IdCompania del usuario actual desde el contexto HTTP (token).
/// </summary>
public class ObtenerIdCompaniaUsuarioAdaptador : IObtenerIdCompaniaUsuarioPort
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    /// <summary>
    /// Inicializa el adaptador.
    /// </summary>
    public ObtenerIdCompaniaUsuarioAdaptador(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor ?? throw new ArgumentNullException(nameof(httpContextAccessor));
    }

    /// <inheritdoc />
    public Task<Guid?> ObtenerAsync(CancellationToken cancellationToken = default)
    {
        var user = _httpContextAccessor.HttpContext?.User;
        var idCompania = user?.ObtenerIdCompania();
        return Task.FromResult(idCompania);
    }
}
