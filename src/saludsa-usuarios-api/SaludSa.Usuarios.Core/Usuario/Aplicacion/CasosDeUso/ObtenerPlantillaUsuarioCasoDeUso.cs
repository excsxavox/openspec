using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener la plantilla Excel de carga masiva de usuarios
/// </summary>
public class ObtenerPlantillaUsuarioCasoDeUso
{
    private readonly IServicioExcelPlantilla _servicioExcelPlantilla;
    private readonly ILogger<ObtenerPlantillaUsuarioCasoDeUso> _logger;

    public ObtenerPlantillaUsuarioCasoDeUso(
        IServicioExcelPlantilla servicioExcelPlantilla,
        ILogger<ObtenerPlantillaUsuarioCasoDeUso> logger)
    {
        _servicioExcelPlantilla = servicioExcelPlantilla ?? throw new ArgumentNullException(nameof(servicioExcelPlantilla));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Genera la plantilla Excel de usuarios usando la configuración por defecto
    /// </summary>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Array de bytes con el contenido del archivo Excel</returns>
    public Task<byte[]> EjecutarAsync(CancellationToken cancellationToken = default)
    {
        var jsonConfig = ObtenerConfiguracionPorDefecto();
        return EjecutarAsync(jsonConfig, cancellationToken);
    }

    /// <summary>
    /// Genera la plantilla Excel de usuarios a partir de la configuración JSON proporcionada
    /// </summary>
    /// <param name="jsonConfig">Configuración JSON con la estructura de la plantilla</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Array de bytes con el contenido del archivo Excel</returns>
    public Task<byte[]> EjecutarAsync(string jsonConfig, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Generando plantilla Excel de usuarios");

        try
        {
            var excelBytes = _servicioExcelPlantilla.GenerarExcelDesdeJson(jsonConfig);

            _logger.LogInformation(
                "Plantilla Excel generada exitosamente. Tamaño: {TamañoBytes} bytes",
                excelBytes.Length);

            return Task.FromResult(excelBytes);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al generar la plantilla Excel");
            throw;
        }
    }

    /// <summary>
    /// Obtiene la configuración JSON por defecto para la plantilla de usuarios
    /// </summary>
    /// <returns>Configuración JSON como string</returns>
    private static string ObtenerConfiguracionPorDefecto()
    {
        return """
        {
          "guide": {
            "columns": ["Campo", "Descripción", "Obligatorio"],
            "rows": [
              { "Campo": "Nombres", "Descripción": "Nombres del usuario", "Obligatorio": "SI" },
              { "Campo": "Apellidos", "Descripción": "Apellidos del usuario", "Obligatorio": "SI" },
              { "Campo": "Identificación", "Descripción": "Documento de identidad", "Obligatorio": "SI" },
              { "Campo": "Correo", "Descripción": "Correo electrónico válido", "Obligatorio": "SI" },
              { "Campo": "Rol", "Descripción": "Rol asignado al usuario", "Obligatorio": "SI" },
              { "Campo": "Estado", "Descripción": "Activo / Inactivo", "Obligatorio": "NO" }
            ]
          },
          "catalog": {
            "columns": ["Tipo", "Código", "Descripción"],
            "rows": [
              { "Tipo": "ROL", "Código": "ADMIN", "Descripción": "Administrador" },
              { "Tipo": "ROL", "Código": "USER", "Descripción": "Usuario" },
              { "Tipo": "ESTADO", "Código": "ACTIVO", "Descripción": "Usuario activo" },
              { "Tipo": "ESTADO", "Código": "INACTIVO", "Descripción": "Usuario inactivo" }
            ]
          },
          "template": {
            "columns": [
              { "key": "firstName", "label": "Nombres", "required": true },
              { "key": "lastName", "label": "Apellidos", "required": true },
              { "key": "identification", "label": "Identificación", "required": true },
              { "key": "email", "label": "Correo", "required": true },
              { "key": "role", "label": "Rol", "required": true },
              { "key": "status", "label": "Estado", "required": false }
            ],
            "emptyRows": 500
          }
        }
        """;
    }
}

