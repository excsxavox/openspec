using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Compartido.Infraestructura.Persistencia;

/// <summary>
/// Interceptor de EF Core que rellena automáticamente los campos de auditoría (UsuarioCreacion, UsuarioModificacion, fechas)
/// en entidades que heredan de <see cref="EntidadAuditable"/>, tomando el idUsuario del token JWT (claim "sub" / NameIdentifier) vía <see cref="ClaimsExtensions.ObtenerIdUsuarioOpcional"/>.
/// Debe ejecutarse antes del guardado para que los valores se persistan en la base de datos.
/// </summary>
public class RellenarAuditoriaEntidadInterceptor : SaveChangesInterceptor
{
    private readonly IHttpContextAccessor? _httpContextAccessor;
    private const string UsuarioSistema = "SISTEMA";

    /// <summary>
    /// Inicializa una nueva instancia del interceptor.
    /// </summary>
    /// <param name="httpContextAccessor">Acceso al contexto HTTP para leer el usuario autenticado del token (opcional; si es null, se usará "sistema").</param>
    public RellenarAuditoriaEntidadInterceptor(IHttpContextAccessor? httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    /// <inheritdoc />
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        if (eventData.Context != null)
        {
            RellenarCamposAuditoria(eventData.Context);
        }

        return base.SavingChanges(eventData, result);
    }

    /// <inheritdoc />
    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context != null)
        {
            RellenarCamposAuditoria(eventData.Context);
        }

        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    /// <summary>
    /// Rellena UsuarioCreacion/UsuarioModificacion y fechas en todas las entradas auditable que están Added o Modified.
    /// </summary>
    private void RellenarCamposAuditoria(DbContext context)
    {
        var usuario = ObtenerUsuarioActual();

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.Entity is not EntidadAuditable auditable)
            {
                continue;
            }

            if (entry.State == EntityState.Added)
            {
                auditable.MarcarCreacion(usuario);
            }
            else if (entry.State == EntityState.Modified)
            {
                auditable.MarcarModificacion(usuario);
            }
        }
    }

    /// <summary>
    /// Obtiene el idUsuario actual desde el token usando la definición de claims de Compartido (ClaimsExtensions.ObtenerIdUsuarioOpcional).
    /// </summary>
    /// <returns>Guid del idUsuario como string; "sistema" si no hay contexto o el usuario no está autenticado con sub válido.</returns>
    private string ObtenerUsuarioActual()
    {
        var user = _httpContextAccessor?.HttpContext?.User;
        var idUsuario = user.ObtenerIdUsuarioOpcional();
        return idUsuario.HasValue ? idUsuario.Value.ToString() : UsuarioSistema;
    }
}
