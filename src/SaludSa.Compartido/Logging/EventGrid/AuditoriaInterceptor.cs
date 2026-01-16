using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SaludSa.Compartido.Logging.Abstractions;
using System.Text.Json;

namespace SaludSa.Compartido.Logging.EventGrid;

/// <summary>
/// Interceptor de EF Core que captura automáticamente cambios en entidades
/// y genera eventos de auditoría de forma asíncrona.
/// </summary>
public class AuditoriaInterceptor : SaveChangesInterceptor
{
    private readonly IAuditoriaPort _auditoria;
    private readonly IHttpContextAccessor? _httpContextAccessor;
    private readonly string _servicioOrigen;
    private readonly Func<EntityEntry, AuditoriaEventoBase>? _eventoFactory;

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
            _ = Task.Run(async () =>
            {
                try { await ProcesarCambiosAsync(eventData.Context); }
                catch { /* Fallo silencioso */ }
            }, cancellationToken);
        }

        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private async Task ProcesarCambiosAsync(DbContext context)
    {
        var correlacionId = ObtenerCorrelacionId();
        var usuario = ObtenerUsuario();
        var ipCliente = ObtenerIpCliente();

        var entries = context.ChangeTracker.Entries()
            .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified || e.State == EntityState.Deleted)
            .ToList();

        foreach (var entry in entries)
        {
            AuditoriaEventoBase evento = _eventoFactory != null
                ? _eventoFactory(entry)
                : new CambioCriticoEventoGenerico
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
                    ValoresAntes = entry.State is EntityState.Modified or EntityState.Deleted ? SerializarValores(entry.OriginalValues) : null,
                    ValoresDespues = entry.State is EntityState.Added or EntityState.Modified ? SerializarValores(entry.CurrentValues) : null
                };

            evento.CorrelacionId = correlacionId;
            evento.ServicioOrigen = _servicioOrigen;
            evento.Usuario = usuario;
            evento.IpCliente = ipCliente;
            evento.FechaEvento = DateTime.UtcNow;
            evento.TipoEvento = "auditoria.cambio.critico";

            await _auditoria.RegistrarEventoAsync(evento);
        }
    }

    private string ObtenerIdEntidad(EntityEntry entry) =>
        entry.Entity.GetType().GetProperty("Id")?.GetValue(entry.Entity)?.ToString() ?? Guid.NewGuid().ToString();

    private string? SerializarValores(PropertyValues values)
    {
        try
        {
            var dict = new Dictionary<string, object?>();
            foreach (var property in values.Properties)
                dict[property.Name] = values[property];
            return JsonSerializer.Serialize(dict, new JsonSerializerOptions { WriteIndented = false });
        }
        catch { return null; }
    }

    private string ObtenerCorrelacionId() =>
        _httpContextAccessor?.HttpContext?.Request.Headers["X-Correlation-Id"].FirstOrDefault() ?? Guid.NewGuid().ToString();

    private string? ObtenerUsuario() =>
        _httpContextAccessor?.HttpContext?.User?.Identity?.Name;

    private string? ObtenerIpCliente() =>
        _httpContextAccessor?.HttpContext?.Connection?.RemoteIpAddress?.ToString();

    private sealed class CambioCriticoEventoGenerico : AuditoriaEventoBase
    {
        public string Entidad { get; set; } = default!;
        public string IdEntidad { get; set; } = default!;
        public string Accion { get; set; } = default!;
        public string? ValoresAntes { get; set; }
        public string? ValoresDespues { get; set; }
    }
}

