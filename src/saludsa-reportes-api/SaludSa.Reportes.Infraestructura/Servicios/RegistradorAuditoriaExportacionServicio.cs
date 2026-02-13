using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Reportes.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using Reportes.Aplicacion.Puertos;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Aplicacion.Extensiones;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Implementación que registra eventos de auditoría de exportación,
/// enriqueciendo con contexto HTTP (usuario, perfil, IP).
/// </summary>
public sealed class RegistradorAuditoriaExportacionServicio : IRegistradorAuditoriaExportacion
{
    private const string ClaveError = "Error";
    private const string ClaveTipoReporte = "TipoReporte";
    private const string ExtensionXlsx = ".xlsx";

    private static readonly JsonSerializerOptions OpcionesJson = new()
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
        AllowTrailingCommas = true,
        ReadCommentHandling = System.Text.Json.JsonCommentHandling.Skip
    };

    private readonly IAuditoriaPort _auditoria;
    private readonly ILoggerPort _logger;
    private readonly IHttpContextAccessor? _httpContextAccessor;
    private readonly IObtenerContextoHttpParaAuditoria _obtenerContextoHttp;
    private readonly IObtenerNombrePerfilPorUsuario? _obtenerNombrePerfil;
    private readonly string _servicioOrigen;

    /// <summary>
    /// Inicializa el servicio.
    /// </summary>
    public RegistradorAuditoriaExportacionServicio(
        IAuditoriaPort auditoria,
        ILoggerPort logger,
        string servicioOrigen,
        IObtenerContextoHttpParaAuditoria obtenerContextoHttp,
        IHttpContextAccessor? httpContextAccessor = null,
        IObtenerNombrePerfilPorUsuario? obtenerNombrePerfil = null)
    {
        _auditoria = auditoria ?? throw new ArgumentNullException(nameof(auditoria));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _servicioOrigen = servicioOrigen ?? throw new ArgumentNullException(nameof(servicioOrigen));
        _obtenerContextoHttp = obtenerContextoHttp ?? throw new ArgumentNullException(nameof(obtenerContextoHttp));
        _httpContextAccessor = httpContextAccessor;
        _obtenerNombrePerfil = obtenerNombrePerfil;
    }

    /// <inheritdoc />
    public async Task RegistrarConsultaAsync(
        string tipoReporte,
        string? subreporte,
        object? filtros,
        int? cantidadRegistros,
        string resultadoOperacion,
        string? mensajeDetalle = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var evento = new ReporteEvento
            {
                TipoReporte = tipoReporte,
                Subreporte = subreporte,
                Accion = "Consultar",
                FiltrosAplicados = filtros != null ? JsonSerializer.Serialize(filtros, OpcionesJson) : null,
                CantidadRegistros = cantidadRegistros,
                ResultadoOperacion = resultadoOperacion,
                MensajeDetalle = mensajeDetalle,
                ServicioOrigen = _servicioOrigen,
                FechaEvento = DateTime.UtcNow
            };

            await EnriquecerEventoConHttpContextAsync(evento, cancellationToken);
            await _auditoria.RegistrarEventoAsync(evento);
        }
        catch (Exception ex)
        {
            RegistrarErrorAuditoria(ex, tipoReporte, subreporte);
        }
    }

    /// <inheritdoc />
    public async Task RegistrarAsync(
        RegistrarAuditoriaExportacionRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var evento = new ReporteEvento
            {
                TipoReporte = request.TipoReporte,
                Subreporte = request.Subreporte,
                Accion = "Exportar",
                FiltrosAplicados = request.Filtros != null ? JsonSerializer.Serialize(request.Filtros, OpcionesJson) : null,
                NombreArchivo = request.NombreArchivo,
                TamanoArchivoBytes = request.TamanoArchivoBytes,
                CantidadRegistros = request.CantidadRegistros,
                ResultadoOperacion = request.ResultadoOperacion,
                MensajeDetalle = request.MensajeDetalle,
                ServicioOrigen = _servicioOrigen,
                FechaEvento = DateTime.UtcNow
            };

            await EnriquecerEventoConHttpContextAsync(evento, cancellationToken);
            await _auditoria.RegistrarEventoAsync(evento);
        }
        catch (Exception ex)
        {
            RegistrarErrorAuditoria(ex, request.TipoReporte, request.Subreporte);
        }
    }

    /// <summary>
    /// Genera el nombre del archivo con estructura: Rpt{TipoReporte}_{usuario}_{fecha}_{num}.xlsx
    /// </summary>
    public string GenerarNombreArchivo(string nombreTipoReporte)
    {
        var usuario = ObtenerUsuarioSanitizado();
        var fecha = DateTime.UtcNow.ToString("yyyyMMdd");
        var num = Random.Shared.Next(1000, 9999).ToString();
        return $"Rpt{nombreTipoReporte}_{usuario}_{fecha}_{num}{ExtensionXlsx}";
    }

    private string ObtenerUsuarioSanitizado()
    {
        var usuario = _obtenerContextoHttp.ObtenerUsuarioAuditoria(_httpContextAccessor?.HttpContext?.User) ?? "anon";
        var caracteresInvalidos = Path.GetInvalidFileNameChars();
        return string.IsNullOrEmpty(usuario) ? "anon" : string.Join("_", usuario.Split(caracteresInvalidos, StringSplitOptions.RemoveEmptyEntries));
    }

    private async Task EnriquecerEventoConHttpContextAsync(ReporteEvento evento, CancellationToken cancellationToken)
    {
        if (_httpContextAccessor?.HttpContext == null)
        {
            evento.CorrelacionId = Guid.NewGuid().ToString();
            return;
        }

        var httpContext = _httpContextAccessor.HttpContext;
        evento.Usuario = _obtenerContextoHttp.ObtenerUsuarioAuditoria(httpContext.User);
        evento.IpCliente = _obtenerContextoHttp.ObtenerIpCliente(httpContext);
        evento.IdCompania = httpContext.User.ObtenerIdCompania();
        evento.CorrelacionId = httpContext.TraceIdentifier;

        if (_obtenerNombrePerfil == null)
            return;

        var idUsuario = httpContext.User.ObtenerIdUsuarioOpcional();
        if (!idUsuario.HasValue)
            return;

        try
        {
            using var ctsTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            ctsTimeout.CancelAfter(TimeSpan.FromSeconds(5));
            evento.Perfil = await _obtenerNombrePerfil.ObtenerNombrePerfilAsync(idUsuario.Value, ctsTimeout.Token);
        }
        catch (OperationCanceledException)
        {
            evento.Perfil = null;
        }
        catch (Exception exPerfil)
        {
            try
            {
                _logger.Warning("No se pudo obtener perfil para auditoría; se registrará sin Perfil", new Dictionary<string, string>
                {
                    { "IdUsuario", idUsuario.Value.ToString() },
                    { ClaveError, exPerfil.Message }
                });
            }
            catch
            {
                // Ignorar si el logger también falla
            }
            evento.Perfil = null;
        }
    }

    private void RegistrarErrorAuditoria(Exception ex, string tipoReporte, string? subreporte)
    {
        try
        {
            var contexto = new Dictionary<string, string>
            {
                { ClaveError, ex.Message },
                { "StackTrace", ex.StackTrace ?? "N/A" },
                { "TipoExcepcion", ex.GetType().Name }
            };
            if (!string.IsNullOrEmpty(tipoReporte))
                contexto[ClaveTipoReporte] = tipoReporte;
            if (!string.IsNullOrEmpty(subreporte))
                contexto["Subreporte"] = subreporte;
            _logger.Error("Error al registrar auditoría de exportación; no afecta la operación principal", ex, contexto);
        }
        catch (Exception)
        {
            // Ignorar si el logger también falla
        }
    }

}
