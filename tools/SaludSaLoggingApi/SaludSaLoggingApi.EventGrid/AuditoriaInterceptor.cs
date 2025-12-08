using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SaludSa.LoggingApi.Abstractions;
using System.Text.Json;

namespace SaludSa.LoggingApi.EventGrid;

/// <summary>
/// Interceptor de EF Core que captura automáticamente cambios en entidades
/// y genera eventos de auditoría de forma asíncrona.
/// Este interceptor está en el NuGet para que sea reutilizable por todos los microservicios.
/// </summary>
public class AuditoriaInterceptor : SaveChangesInterceptor
{
    private readonly IAuditoriaPort _auditoria;
    private readonly IHttpContextAccessor? _httpContextAccessor;
    private readonly string _servicioOrigen;
    private readonly Func<EntityEntry, AuditoriaEventoBase>? _eventoFactory;

    /// <summary>
    /// Crea una instancia del interceptor de auditoría.
    /// </summary>
    /// <param name="auditoria">Puerto de auditoría para publicar eventos</param>
    /// <param name="httpContextAccessor">Acceso al contexto HTTP para obtener correlacionId, usuario, IP</param>
    /// <param name="servicioOrigen">Nombre del servicio que genera los eventos</param>
    /// <param name="eventoFactory">Función opcional para crear eventos personalizados. Si es null, se crea un evento genérico.</param>
    public AuditoriaInterceptor(
        IAuditoriaPort auditoria,
        IHttpContextAccessor? httpContextAccessor,
        string servicioOrigen,
        Func<EntityEntry, AuditoriaEventoBase>? eventoFactory = null)
    {
        _auditoria = auditoria ?? throw new ArgumentNullException(nameof(auditoria));
        _httpContextAccessor = httpContextAccessor;
        _servicioOrigen = servicioOrigen ?? throw new ArgumentNullException(nameof(servicioOrigen));
        _eventoFactory = eventoFactory;
    }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context != null)
        {
            // Procesar cambios de forma asíncrona (no bloquea)
            // Usar fire-and-forget para no afectar el flujo principal
            _ = Task.Run(async () =>
            {
                try
                {
                    await ProcesarCambiosAsync(eventData.Context);
                }
                catch
                {
                    // Fallo silencioso - no queremos que un error en auditoría afecte la aplicación
                }
            }, cancellationToken);
        }

        // Continuar con el guardado normal
        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private async Task ProcesarCambiosAsync(DbContext context)
    {
        var correlacionId = ObtenerCorrelacionId();
        var usuario = ObtenerUsuario();
        var ipCliente = ObtenerIpCliente();

        var entries = context.ChangeTracker.Entries()
            .Where(e => e.State == EntityState.Added ||
                       e.State == EntityState.Modified ||
                       e.State == EntityState.Deleted)
            .ToList();

        foreach (var entry in entries)
        {
            AuditoriaEventoBase evento;

            if (_eventoFactory != null)
            {
                // Usar factory personalizada del microservicio
                evento = _eventoFactory(entry);
            }
            else
            {
                // Crear evento genérico
                evento = new CambioCriticoEventoGenerico
                {
                    Entidad = entry.Entity.GetType().Name,
                    IdEntidad = ObtenerIdEntidad(entry),
                    Accion = entry.State switch
                    {
                        EntityState.Added => "CREATE",
                        EntityState.Modified => "UPDATE",
                        EntityState.Deleted => "DELETE",
                        _ => "UNKNOWN"
                    },
                    ValoresAntes = entry.State == EntityState.Modified || entry.State == EntityState.Deleted
                        ? SerializarValores(entry.OriginalValues)
                        : null,
                    ValoresDespues = entry.State == EntityState.Added || entry.State == EntityState.Modified
                        ? SerializarValores(entry.CurrentValues)
                        : null
                };
            }

            // Completar campos comunes
            evento.CorrelacionId = correlacionId;
            evento.ServicioOrigen = _servicioOrigen;
            evento.Usuario = usuario;
            evento.IpCliente = ipCliente;
            evento.FechaEvento = DateTime.UtcNow;
            evento.TipoEvento = "auditoria.cambio.critico";

            // Publicar evento de forma asíncrona
            await _auditoria.RegistrarEventoAsync(evento);
        }
    }

    private string ObtenerIdEntidad(EntityEntry entry)
    {
        var key = entry.Entity.GetType().GetProperty("Id")?.GetValue(entry.Entity);
        return key?.ToString() ?? Guid.NewGuid().ToString();
    }

    private string? SerializarValores(PropertyValues values)
    {
        try
        {
            var dict = new Dictionary<string, object?>();
            foreach (var property in values.Properties)
            {
                dict[property.Name] = values[property];
            }
            return JsonSerializer.Serialize(dict, new JsonSerializerOptions
            {
                WriteIndented = false
            });
        }
        catch
        {
            return null;
        }
    }

    private string ObtenerCorrelacionId()
    {
        var correlacionId = _httpContextAccessor?.HttpContext?.Request.Headers["X-Correlation-Id"].FirstOrDefault();
        return correlacionId ?? Guid.NewGuid().ToString();
    }

    private string? ObtenerUsuario()
    {
        return _httpContextAccessor?.HttpContext?.User?.Identity?.Name;
    }

    private string? ObtenerIpCliente()
    {
        return _httpContextAccessor?.HttpContext?.Connection?.RemoteIpAddress?.ToString();
    }

    /// <summary>
    /// Clase genérica para eventos de cambio crítico cuando no se proporciona una factory personalizada.
    /// </summary>
    private class CambioCriticoEventoGenerico : AuditoriaEventoBase
    {
        public string Entidad { get; set; } = default!;
        public string IdEntidad { get; set; } = default!;
        public string Accion { get; set; } = default!;
        public string? ValoresAntes { get; set; }
        public string? ValoresDespues { get; set; }
    }
}

