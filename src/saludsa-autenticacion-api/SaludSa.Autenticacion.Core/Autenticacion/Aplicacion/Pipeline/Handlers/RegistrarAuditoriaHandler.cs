using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Repositorios;

namespace SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline.Handlers;

/// <summary>
/// Handler que registra el evento de acceso en el historial de auditoría
/// </summary>
public class RegistrarAuditoriaHandler : CallbackHandler
{
    private readonly IUsuarioHistorialAccesoRepositorio _historialAccesoRepositorio;
    private readonly ILogger<RegistrarAuditoriaHandler> _logger;

    public RegistrarAuditoriaHandler(
        IUsuarioHistorialAccesoRepositorio historialAccesoRepositorio,
        ILogger<RegistrarAuditoriaHandler> logger)
    {
        _historialAccesoRepositorio = historialAccesoRepositorio;
        _logger = logger;
    }

    protected override async Task EjecutarAsync(CallbackContexto contexto, CancellationToken cancellationToken)
    {
        // Si hay errores previos o faltan datos, saltar este handler
        if (contexto.TieneErrores || contexto.Usuario == null)
        {
            return;
        }

        _logger.LogInformation("Registrando evento de auditoría para usuario: {IdUsuario}", contexto.Usuario.IdUsuario);

        try
        {
            // 1. Calcular hash del UserAgent
            var userAgentHash = ComputeSha256Hash(contexto.UserAgent ?? "unknown");

            // 2. Preparar detalles adicionales como JSON
            var detallesAdicionales = JsonSerializer.Serialize(new
            {
                proveedor = "MicrosoftEntraID",
                tipoAutenticacion = contexto.SesionOAuth?.EsInterno == true ? "Interno" : "Externo",
                idSesion = contexto.IdSesion?.ToString(),
                correoMicrosoft = contexto.InfoUsuarioMicrosoft?.Correo
            });

            // 3. Crear evento de auditoría
            var evento = new UsuarioHistorialAcceso
            {
                IdHistorialAcceso = Guid.NewGuid(),
                IdUsuario = contexto.Usuario.IdUsuario,
                TipoEvento = "LOGIN_SUCCESS",
                Descripcion = "Autenticación OAuth exitosa con Microsoft Entra ID",
                IpOrigen = contexto.IpOrigen ?? "unknown",
                Pais = null, // TODO: Agregar geolocalización si es necesario
                Ciudad = null,
                UserAgent = contexto.UserAgent ?? "unknown",
                UserAgentHash = userAgentHash,
                FechaEvento = DateTime.UtcNow,
                ResultadoEvento = "EXITOSO",
                NivelRiesgo = "BAJO",
                DetallesAdicionales = detallesAdicionales,
                CorrelationId = contexto.CorrelationId,
                CodigoRespuesta = 200,
                TiempoEjecucion = null // Se podría calcular si guardamos timestamp inicial
            };

            // 4. Registrar en BD
            await _historialAccesoRepositorio.RegistrarEventoAsync(evento, cancellationToken);

            _logger.LogInformation(
                "Evento de auditoría registrado: {TipoEvento} para usuario: {IdUsuario}",
                evento.TipoEvento,
                contexto.Usuario.IdUsuario);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al registrar evento de auditoría");
            // No agregamos error al contexto porque la auditoría no debe bloquear el login
            // Solo registramos el error en logs
        }
    }

    /// <summary>
    /// Calcula el hash SHA-256 de un string
    /// </summary>
    private static string ComputeSha256Hash(string input)
    {
        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(input);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}

