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
    private readonly ILoggerPort? _loggerEventGrid;
    private readonly string _servicioOrigen;
    private readonly Func<EntityEntry, AuditoriaEventoBase>? _eventoFactory;
    private readonly bool _runAuditoriaEnSegundoPlano;

    /// <summary>
    /// Inicializa una nueva instancia de <see cref="AuditoriaInterceptor"/>.
    /// </summary>
    /// <param name="auditoria">Puerto de auditoría para registrar eventos.</param>
    /// <param name="httpContextAccessor">Acceso al contexto HTTP (opcional).</param>
    /// <param name="servicioOrigen">Nombre del servicio que origina los eventos.</param>
    /// <param name="loggerEventGrid">Puerto de logging para registrar excepciones (opcional).</param>
    /// <param name="eventoFactory">Factory opcional para crear eventos de auditoría personalizados.</param>
    /// <param name="runAuditoriaEnSegundoPlano">Si es true, la auditoría se ejecuta en segundo plano (por defecto). Si es false, se espera a que termine; útil para pruebas unitarias.</param>
    public AuditoriaInterceptor(
        IAuditoriaPort auditoria,
        IHttpContextAccessor? httpContextAccessor,
        string servicioOrigen,
        ILoggerPort? loggerEventGrid = null,
        Func<EntityEntry, AuditoriaEventoBase>? eventoFactory = null,
        bool runAuditoriaEnSegundoPlano = true)
    {
        _auditoria = auditoria ?? throw new ArgumentNullException(nameof(auditoria));
        _httpContextAccessor = httpContextAccessor;
        _loggerEventGrid = loggerEventGrid;
        _servicioOrigen = servicioOrigen ?? throw new ArgumentNullException(nameof(servicioOrigen));
        _eventoFactory = eventoFactory;
        _runAuditoriaEnSegundoPlano = runAuditoriaEnSegundoPlano;
    }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context != null)
            await EjecutarAuditoriaSiHayCambiosAsync(eventData.Context, cancellationToken);

        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la auditoría si hay entradas con cambios, en segundo plano o de forma síncrona según configuración.
    /// </summary>
    private async Task EjecutarAuditoriaSiHayCambiosAsync(DbContext context, CancellationToken cancellationToken)
    {
        var snapshot = CapturarSnapshotEntradas(context);
        if (snapshot.Count == 0)
            return;

        if (_runAuditoriaEnSegundoPlano)
        {
            _ = Task.Run(async () =>
            {
                await ProcesarCambiosDesdeSnapshotAsync(snapshot);
            }, cancellationToken);
            return;
        }

        await ProcesarCambiosDesdeSnapshotAsync(snapshot);
    }

    /// <summary>
    /// Captura los datos de las entidades con cambios antes del save, para no depender del contexto después.
    /// </summary>
    private List<SnapshotEntradaAuditoria> CapturarSnapshotEntradas(DbContext context)
    {
        var entries = context.ChangeTracker.Entries()
            .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified || e.State == EntityState.Deleted)
            .ToList();

        var snapshot = new List<SnapshotEntradaAuditoria>(entries.Count);
        foreach (var entry in entries)
        {
            AuditoriaEventoBase evento = _eventoFactory != null
                ? _eventoFactory(entry)
                : new CambioCriticoEventoGenerico
                {
                    Entidad = entry.Entity.GetType().Name,
                    IdEntidad = ObtenerIdEntidad(entry),
                    Accion = ObtenerAccionAuditoria(entry.State),
                    ValoresAntes = ObtenerValoresAntes(entry),
                    ValoresDespues = ObtenerValoresDespues(entry)
                };
            snapshot.Add(new SnapshotEntradaAuditoria(evento));
        }
        return snapshot;
    }

    private async Task ProcesarCambiosDesdeSnapshotAsync(List<SnapshotEntradaAuditoria> snapshot)
    {
        try
        {
            var correlacionId = ObtenerCorrelacionId();
            var usuario = ObtenerUsuario();
            var ipCliente = ObtenerIpCliente();

            foreach (var evento in snapshot.Select(item => item.Evento))
            {
                evento.CorrelacionId = correlacionId;
                evento.ServicioOrigen = _servicioOrigen;
                evento.Usuario = usuario;
                evento.IpCliente = ipCliente;
                evento.FechaEvento = DateTime.UtcNow;
                evento.TipoEvento = "auditoria.cambio.critico";

                await _auditoria.RegistrarEventoAsync(evento);
            }

        }
        catch (Exception ex)
        {
            _loggerEventGrid?.Error("Error al procesar cambios desde snapshot", ex);
        }
    }

    private readonly record struct SnapshotEntradaAuditoria(AuditoriaEventoBase Evento);

    private static string ObtenerIdEntidad(EntityEntry entry) =>
        entry.Entity.GetType().GetProperty("Id")?.GetValue(entry.Entity)?.ToString() ?? Guid.NewGuid().ToString();

    private static string ObtenerAccionAuditoria(EntityState state) => state switch
    {
        EntityState.Added => "CREATE",
        EntityState.Modified => "UPDATE",
        EntityState.Deleted => "DELETE",
        _ => "UNKNOWN"
    };

    private static string? ObtenerValoresAntes(EntityEntry entry)
    {
        if (entry.State is not (EntityState.Modified or EntityState.Deleted))
            return null;
        return SerializarValores(entry.OriginalValues);
    }

    private static string? ObtenerValoresDespues(EntityEntry entry)
    {
        if (entry.State is not (EntityState.Added or EntityState.Modified))
            return null;
        return SerializarValores(entry.CurrentValues);
    }

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    private static string? SerializarValores(PropertyValues values)
    {
        try
        {
            var dict = new Dictionary<string, object?>();
            foreach (var property in values.Properties)
                dict[property.Name] = values[property];
            return JsonSerializer.Serialize(dict, JsonOptions);
        }
        catch { return null; }
    }

    private string ObtenerCorrelacionId()
    {
        var httpContext = _httpContextAccessor?.HttpContext;
        if (httpContext == null)
            return Guid.NewGuid().ToString();

        var correlationId = httpContext.Request.Headers["X-Correlation-Id"].FirstOrDefault();
        return correlationId ?? Guid.NewGuid().ToString();
    }

    private string? ObtenerUsuario()
    {
        var httpContext = _httpContextAccessor?.HttpContext;
        if (httpContext == null)
            return null;

        var user = httpContext.User;
        if (user == null)
            return null;

        return user.Identity?.Name;
    }

    private string? ObtenerIpCliente()
    {
        var httpContext = _httpContextAccessor?.HttpContext;
        if (httpContext == null)
            return null;

        var connection = httpContext.Connection;
        if (connection == null)
            return null;

        return connection.RemoteIpAddress?.ToString();
    }

    private sealed class CambioCriticoEventoGenerico : AuditoriaEventoBase
    {
        public string Entidad { get; set; } = default!;
        public string IdEntidad { get; set; } = default!;
        public string Accion { get; set; } = default!;
        public string? ValoresAntes { get; set; }
        public string? ValoresDespues { get; set; }
    }
}

