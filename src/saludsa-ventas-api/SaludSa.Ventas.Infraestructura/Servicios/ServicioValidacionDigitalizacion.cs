using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Digitalizacion.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de validación de digitalización
/// </summary>
public class ServicioValidacionDigitalizacion : IServicioValidacionDigitalizacion
{
    private readonly ICatalogosGrpcClient _catalogosGrpcClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ServicioValidacionDigitalizacion> _logger;

    public ServicioValidacionDigitalizacion(
        ICatalogosGrpcClient catalogosGrpcClient,
        IConfiguration configuration,
        ILogger<ServicioValidacionDigitalizacion> logger)
    {
        _catalogosGrpcClient = catalogosGrpcClient;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<(bool EsValido, string Mensaje)> ValidarModuloHabilitadoAsync(
        long idSponsor,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Validando módulo de digitalización para sponsor {IdSponsor}", idSponsor);

            // TODO: Implementar validación real consultando catálogo o configuración
            // Por ahora, retornamos true para permitir la carga
            // En producción, esto debería consultar un catálogo o configuración específica
            
            // Ejemplo de cómo podría ser:
            // var catalogo = await _catalogosGrpcClient.ObtenerCatalogoCompletoAsync("MODULOS_DIGITALIZACION", cancellationToken);
            // var modulo = catalogo?.Variables.FirstOrDefault(v => v.CodigoVariable == $"SPONSOR_{idSponsor}");
            // return (modulo?.EstaActiva ?? false, modulo?.EstaActiva == true ? "Módulo habilitado" : "Módulo no habilitado para este sponsor");

            // Por ahora, permitimos todos los sponsors
            _logger.LogInformation("Módulo de digitalización habilitado para sponsor {IdSponsor}", idSponsor);
            return (true, "Módulo de digitalización habilitado");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al validar módulo de digitalización para sponsor {IdSponsor}", idSponsor);
            return (false, "Error al validar el módulo de digitalización");
        }
    }

    public async Task<(bool EsValido, string Mensaje)> ValidarPerfilUsuarioAsync(
        Guid idUsuario,
        long idSponsor,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Validando perfil de usuario {IdUsuario} para sponsor {IdSponsor}", idUsuario, idSponsor);

            // TODO: Implementar validación real consultando servicio de usuarios/perfiles
            // Por ahora, retornamos true para permitir la carga
            // En producción, esto debería consultar el servicio de perfiles o usuarios
            
            // Ejemplo de cómo podría ser:
            // var perfil = await _servicioPerfiles.ObtenerPerfilUsuarioAsync(idUsuario, cancellationToken);
            // var tienePermiso = perfil?.Permisos.Contains("DIGITALIZACION_CARGAR_CERTIFICADO") ?? false;
            // return (tienePermiso, tienePermiso ? "Perfil autorizado" : "El perfil del usuario no está autorizado para cargar certificados");

            // Por ahora, permitimos todos los usuarios autenticados
            _logger.LogInformation("Perfil de usuario {IdUsuario} autorizado para sponsor {IdSponsor}", idUsuario, idSponsor);
            return (true, "Perfil autorizado");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al validar perfil de usuario {IdUsuario} para sponsor {IdSponsor}", idUsuario, idSponsor);
            return (false, "Error al validar el perfil del usuario");
        }
    }
}

