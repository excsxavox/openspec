using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.Puertos;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Opciones opcionales para RegistradorAuditoriaExportacionServicio.
/// Agrupa parámetros para cumplir regla SonarQube de máximo 7 parámetros por constructor.
/// </summary>
/// <param name="Configuration">Configuración para SecuencialDescargaDigitos.</param>
/// <param name="HttpContextAccessor">Acceso al contexto HTTP.</param>
/// <param name="ObtenerNombrePerfil">Servicio para obtener nombre de perfil.</param>
/// <param name="AsignadorSecuencial">Asignador de secuencial de descargas.</param>
public record OpcionesRegistradorAuditoria(
    Microsoft.Extensions.Configuration.IConfiguration? Configuration = null,
    Microsoft.AspNetCore.Http.IHttpContextAccessor? HttpContextAccessor = null,
    IObtenerNombrePerfilPorUsuario? ObtenerNombrePerfil = null,
    IAsignadorSecuencialDescargaServicio? AsignadorSecuencial = null);

/// <summary>
/// Implementación que registra eventos de auditoría de exportación,
/// enriqueciendo con contexto HTTP (usuario, perfil, IP).
/// Genera nombres de archivo con secuencial desde base de datos.
/// </summary>
public sealed class RegistradorAuditoriaExportacionServicio : IRegistradorAuditoriaExportacion
{
    private const string ClaveError = "Error";
    private const string ClaveTipoReporte = "TipoReporte";
    private const string ExtensionXlsx = ".xlsx";
    private const int SecuencialDigitosPorDefecto = 4;
    private const string NombreSponsorPorDefecto = "General";

    private static readonly JsonSerializerOptions OpcionesJson = new()
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
        AllowTrailingCommas = true,
        ReadCommentHandling = System.Text.Json.JsonCommentHandling.Skip
    };

    private readonly IAuditoriaPort _auditoria;
    private readonly ILoggerPort _logger;
    private readonly IAsignadorSecuencialDescargaServicio? _asignadorSecuencial;
    private readonly IHttpContextAccessor? _httpContextAccessor;
    private readonly IObtenerContextoHttpParaAuditoria _obtenerContextoHttp;
    private readonly IObtenerNombrePerfilPorUsuario? _obtenerNombrePerfil;
    private readonly string _servicioOrigen;
    private readonly int _secuencialDigitos;

    /// <summary>
    /// Inicializa el servicio.
    /// </summary>
    /// <param name="auditoria">Puerto de auditoría.</param>
    /// <param name="logger">Logger.</param>
    /// <param name="servicioOrigen">Nombre del servicio origen.</param>
    /// <param name="obtenerContextoHttp">Servicio para obtener contexto HTTP.</param>
    /// <param name="opciones">Opciones opcionales (configuración, contexto HTTP, perfil, asignador secuencial).</param>
    public RegistradorAuditoriaExportacionServicio(
        IAuditoriaPort auditoria,
        ILoggerPort logger,
        string servicioOrigen,
        IObtenerContextoHttpParaAuditoria obtenerContextoHttp,
        OpcionesRegistradorAuditoria? opciones = null)
    {
        _auditoria = auditoria ?? throw new ArgumentNullException(nameof(auditoria));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _servicioOrigen = servicioOrigen ?? throw new ArgumentNullException(nameof(servicioOrigen));
        _obtenerContextoHttp = obtenerContextoHttp ?? throw new ArgumentNullException(nameof(obtenerContextoHttp));
        _httpContextAccessor = opciones?.HttpContextAccessor;
        _obtenerNombrePerfil = opciones?.ObtenerNombrePerfil;
        _asignadorSecuencial = opciones?.AsignadorSecuencial;
        _secuencialDigitos = ObtenerSecuencialDigitos(opciones?.Configuration);
    }

    private static int ObtenerSecuencialDigitos(IConfiguration? configuration)
    {
        if (configuration == null)
            return SecuencialDigitosPorDefecto;
        var valor = configuration["Reportes:SecuencialDescargaDigitos"];
        if (string.IsNullOrWhiteSpace(valor) || !int.TryParse(valor, out var digitos))
            return SecuencialDigitosPorDefecto;
        return digitos is >= 3 and <= 8 ? digitos : SecuencialDigitosPorDefecto;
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

    /// <inheritdoc />
    public async Task<string> GenerarNombreArchivoAsync(
        string nombreTipoReporte,
        string? nombreSponsor = null,
        DateTime? fechaDesdeFiltro = null,
        DateTime? fechaHastaFiltro = null,
        CancellationToken cancellationToken = default)
    {
        var sponsor = SanitizarParaNombreArchivo(string.IsNullOrWhiteSpace(nombreSponsor) ? NombreSponsorPorDefecto : nombreSponsor);
        var usuario = ObtenerUsuarioSanitizado();
        var fecha = DateTime.UtcNow.ToString("yyyyMMdd");

        if (_asignadorSecuencial != null)
        {
            var secuencial = await _asignadorSecuencial.ObtenerSiguienteSecuencialAsync(
                nombreTipoReporte,
                usuario,
                fechaDesdeFiltro,
                fechaHastaFiltro,
                cancellationToken);
            var formatoSecuencial = "D" + _secuencialDigitos;
            return $"Rpt{nombreTipoReporte}_{sponsor}_{usuario}_{fecha}_{secuencial.ToString(formatoSecuencial)}{ExtensionXlsx}";
        }

        // Fallback cuando ReportesDescargasDatabase no está configurado: nombre con timestamp para que la exportación funcione igual
        var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        return $"Rpt{nombreTipoReporte}_{sponsor}_{usuario}_{fecha}_{timestamp}{ExtensionXlsx}";
    }

    /// <inheritdoc />
    public async Task<string> GenerarNombreArchivoParaDescargaExternaAsync(
        string nombreTipoReporte,
        string nombreSponsor,
        string usuario,
        DateTime? fechaDesdeFiltro = null,
        DateTime? fechaHastaFiltro = null,
        CancellationToken cancellationToken = default)
    {
        var sponsor = SanitizarParaNombreArchivo(string.IsNullOrWhiteSpace(nombreSponsor) ? NombreSponsorPorDefecto : nombreSponsor);
        var usuarioSanitizado = SanitizarUsuarioParaNombreArchivo(usuario);
        var fecha = DateTime.UtcNow.ToString("yyyyMMdd");

        if (_asignadorSecuencial != null)
        {
            var secuencial = await _asignadorSecuencial.ObtenerSiguienteSecuencialAsync(
                nombreTipoReporte,
                usuarioSanitizado,
                fechaDesdeFiltro,
                fechaHastaFiltro,
                cancellationToken);
            var formatoSecuencial = "D" + _secuencialDigitos;
            return $"Rpt{nombreTipoReporte}_{sponsor}_{usuarioSanitizado}_{fecha}_{secuencial.ToString(formatoSecuencial)}{ExtensionXlsx}";
        }

        var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        return $"Rpt{nombreTipoReporte}_{sponsor}_{usuarioSanitizado}_{fecha}_{timestamp}{ExtensionXlsx}";
    }

    /// <summary>
    /// Sanitiza un texto para usarlo en nombres de archivo (reemplaza caracteres inválidos por guion bajo).
    /// </summary>
    private static string SanitizarParaNombreArchivo(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return NombreSponsorPorDefecto;
        var caracteresInvalidos = Path.GetInvalidFileNameChars();
        var partes = texto.Trim().Split(caracteresInvalidos, StringSplitOptions.RemoveEmptyEntries);
        if (partes.Length == 0)
            return NombreSponsorPorDefecto;
        var sanitizado = string.Join("_", partes).Replace(" ", "_");
        return string.IsNullOrEmpty(sanitizado) ? NombreSponsorPorDefecto : sanitizado;
    }

    /// <summary>
    /// Sanitiza el usuario para usarlo en nombres de archivo.
    /// </summary>
    private static string SanitizarUsuarioParaNombreArchivo(string usuario)
    {
        if (string.IsNullOrWhiteSpace(usuario))
            return "anon";
        var caracteresInvalidos = Path.GetInvalidFileNameChars();
        var partes = usuario.Trim().Split(caracteresInvalidos, StringSplitOptions.RemoveEmptyEntries);
        if (partes.Length == 0)
            return "anon";
        var sanitizado = string.Join("_", partes).Replace(" ", "_");
        return string.IsNullOrEmpty(sanitizado) ? "anon" : sanitizado;
    }

    private string ObtenerUsuarioSanitizado()
    {
        var usuario = _obtenerContextoHttp.ObtenerUsuarioAuditoria(_httpContextAccessor?.HttpContext?.User) ?? "anon";
        if (string.IsNullOrWhiteSpace(usuario))
            return "anon";
        var caracteresInvalidos = Path.GetInvalidFileNameChars();
        var partes = usuario.Trim().Split(caracteresInvalidos, StringSplitOptions.RemoveEmptyEntries);
        if (partes.Length == 0)
            return "anon";
        // Unir con guion bajo y reemplazar espacios residuales para nombre de archivo seguro
        var sanitizado = string.Join("_", partes).Replace(" ", "_");
        return string.IsNullOrEmpty(sanitizado) ? "anon" : sanitizado;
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
