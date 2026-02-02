using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Enums;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Repositorios;

namespace SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline.Handlers;

/// <summary>
/// Handler que registra el evento de acceso en el historial de auditoría
/// </summary>
public class RegistrarAuditoriaHandler : CallbackHandler
{
    private readonly IUsuarioHistorialAccesoRepositorio _historialAccesoRepositorio;
    private readonly ILogger<RegistrarAuditoriaHandler> _logger;

    /// <summary>
    /// Constructor del handler
    /// </summary>
    /// <param name="historialAccesoRepositorio">Repositorio para historial de accesos</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public RegistrarAuditoriaHandler(
        IUsuarioHistorialAccesoRepositorio historialAccesoRepositorio,
        ILogger<RegistrarAuditoriaHandler> logger)
    {
        _historialAccesoRepositorio = historialAccesoRepositorio;
        _logger = logger;
    }

    /// <summary>
    /// Registra el evento de acceso en el historial de auditoría
    /// </summary>
    /// <param name="contexto">Contexto compartido del callback OAuth</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    protected override async Task EjecutarAsync(CallbackContexto contexto, CancellationToken cancellationToken)
    {
        // Si hay errores previos o faltan datos, saltar este handler
        if (contexto.TieneErrores || contexto.Usuario == null)
        {
            return;
        }

        try
        {
            // 1. Calcular hash del UserAgent
            var userAgentHash = ComputeSha256Hash(contexto.UserAgent ?? "unknown");

            // 2. Preparar detalles adicionales como JSON
            var detallesAdicionales = JsonSerializer.Serialize(new
            {
                proveedor = ProveedorOAuth.MicrosoftEntraId.ToStringValue(),
                tipoAutenticacion = contexto.SesionOAuth?.EsInterno == true ? "Interno" : "Externo",
                idSesion = contexto.IdSesion?.ToString(),
                correoMicrosoft = contexto.InfoUsuarioMicrosoft?.Correo
            });

            // 3. Crear evento de auditoría
            var evento = new UsuarioHistorialAcceso
            {
                IdHistorialAcceso = Guid.NewGuid(),
                IdUsuario = contexto.Usuario.IdUsuario,
                TipoEvento = TipoEventoAuditoria.LoginSuccess.ToStringValue(),
                Descripcion = "Autenticación OAuth exitosa con Microsoft Entra ID",
                IpOrigen = contexto.IpOrigen ?? "unknown",
                Pais = null,
                Ciudad = null,
                UserAgent = contexto.UserAgent ?? "unknown",
                UserAgentHash = userAgentHash,
                FechaEvento = DateTime.UtcNow,
                ResultadoEvento = ResultadoEventoAuditoria.Exitoso.ToStringValue(),
                NivelRiesgo = NivelRiesgoAuditoria.Bajo.ToStringValue(),
                DetallesAdicionales = detallesAdicionales,
                CorrelationId = contexto.CorrelationId,
                CodigoRespuesta = (int)HttpStatusCode.OK,
                TiempoEjecucion = null // Se podría calcular si guardamos timestamp inicial
            };

            // 4. Registrar en BD
            await _historialAccesoRepositorio.RegistrarEventoAsync(evento, cancellationToken);
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al registrar evento de auditoría: {Mensaje}", mensaje);
            }
            // No agregamos error al contexto porque la auditoría no debe bloquear el login
            // Solo registramos el error en logs
        }
    }

    /// <summary>
    /// Calcula el hash SHA-256 de un string
    /// </summary>
    /// <param name="input">String a hashear</param>
    /// <returns>Hash SHA-256 en formato hexadecimal en minúsculas</returns>
    private static string ComputeSha256Hash(string input)
    {
        var bytes = Encoding.UTF8.GetBytes(input);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}

