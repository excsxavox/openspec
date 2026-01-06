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
          "sheets": [
            {
              "name": "1.Guía de plantilla",
              "sections": [
                {
                  "type": "title",
                  "text": "GUÍA DE PLANTILLA"
                },
                {
                  "type": "paragraph",
                  "text": "Introducción: La presente guía tiene como objetivo explicar el uso correcto de la plantilla para carga masiva de usuarios y proporcionar un ejemplo de cómo se llena la matriz."
                },
                {
                  "type": "paragraph",
                  "text": "Pasos recomendado para la carga:\n1. Revisar la pestaña Base - Catálogo\n2. Completar la información requerida\n3. Validar los datos antes de cargar en el sistema."
                },
                {
                  "type": "paragraph",
                  "text": "Consideraciones sobre la Jerarquía:\nLa jerarquía definida debe respetar la estructura organizacional y de la región."
                },
                {
                  "type": "paragraph",
                  "text": "Reglas importantes para la carga:\n- No dejar filas vacías\n- No modificar los encabezados\n- Verificar que los códigos existan en la base"
                },
                {
                  "type": "table",
                  "headers": [
                    "NOMBRE DEL CAMPO",
                    "DESCRIPCIÓN",
                    "OBLIGATORIO",
                    "ORIGEN DEL VALOR"
                  ],
                  "rows": [
                    ["Nombres", "Nombres completos del usuario", "SI", "Texto libre"],
                    ["Apellidos", "Apellidos completos del usuario", "SI", "Texto libre"],
                    ["Tipo Identificación", "Tipo de identificación (cédula, pasaporte, RUC)", "SI", "Base - Catálogo"],
                    ["Identificación", "Documento de identificación del usuario", "SI", "Texto libre"],
                    ["Email", "Correo electrónico del usuario", "SI", "Texto libre"],
                    ["Cod Usuario", "Código interno del usuario", "NO", "Texto libre"],
                    ["Cod Perfil", "Código del perfil asignado", "SI", "Base - Catálogo"],
                    ["Cod Jerarquía", "Código del nivel jerárquico", "SI", "Base - Catálogo"]
                  ]
                },
                {
                  "type": "example",
                  "headers": [
                    "Nombres",
                    "Apellidos",
                    "Tipo Identificación",
                    "Identificación",
                    "Email",
                    "Cod Perfil"
                  ],
                  "row": [
                    "Juan",
                    "Pérez",
                    "CED",
                    "0912345678",
                    "juan.perez@email.com",
                    "ADMIN"
                  ]
                }
              ]
            },
            {
              "name": "2.Base - Catálogo",
              "sections": [
                {
                  "type": "title",
                  "text": "BASE - CATÁLOGO"
                },
                {
                  "type": "subtitle",
                  "text": "Tipos de Identificación"
                },
                {
                  "type": "table",
                  "headers": ["CÓDIGO", "DESCRIPCIÓN"],
                  "rows": [
                    ["CED", "Cédula"],
                    ["PAS", "Pasaporte"],
                    ["RUC", "Registro Único de Contribuyentes"]
                  ]
                },
                {
                  "type": "subtitle",
                  "text": "Perfiles"
                },
                {
                  "type": "table",
                  "headers": ["CÓDIGO PERFIL", "DESCRIPCIÓN"],
                  "rows": [
                    ["ADMIN", "Administrador"],
                    ["USER", "Usuario estándar"]
                  ]
                },
                {
                  "type": "subtitle",
                  "text": "Zonificación / Jerarquía"
                },
                {
                  "type": "table",
                  "headers": [
                    "COD NIVEL 1",
                    "COD NIVEL 2",
                    "COD NIVEL 3",
                    "COD NIVEL 4",
                    "DESCRIPCIÓN"
                  ],
                  "rows": [
                    ["REG01", "ZON01", "SUB01", "AGE01", "Región Sierra - Zona Norte"],
                    ["REG02", "ZON02", "SUB02", "AGE02", "Región Costa - Zona Sur"]
                  ]
                },
                {
                  "type": "subtitle",
                  "text": "Ejemplo de uso en la plantilla"
                },
                {
                  "type": "example",
                  "headers": [
                    "Nombres",
                    "Apellidos",
                    "Tipo Identificación",
                    "Identificación",
                    "Email",
                    "Cod Perfil"
                  ],
                  "row": [
                    "Juan",
                    "Pérez",
                    "CED",
                    "0912345678",
                    "juan.perez@email.com",
                    "ADMIN"
                  ]
                }
              ]
            },
            {
              "name": "3.Plantilla para Carga Masiva",
              "sections": [
                {
                  "type": "title",
                  "text": "PLANTILLA CARGA MASIVA USUARIOS"
                },
                {
                  "type": "paragraph",
                  "text": "Esta pestaña contiene el formato que debe utilizarse para realizar la carga masiva de usuarios."
                },
                {
                  "type": "note",
                  "text": "Nota: se debe validar número de dígitos de cédula."
                },
                {
                  "type": "table",
                  "headers": [
                    "NOMBRES*",
                    "APELLIDOS*",
                    "TIPO IDENTIFICACIÓN*",
                    "IDENTIFICACIÓN*",
                    "EMAIL*",
                    "COD USUARIO",
                    "COD PERFIL*",
                    "COD ZONIFICACIÓN NIVEL 1*",
                    "COD ZONIFICACIÓN NIVEL 2*",
                    "COD ZONIFICACIÓN NIVEL 3*",
                    "COD ZONIFICACIÓN NIVEL 4*"
                  ],
                  "emptyRows": 500
                }
              ]
            }
          ]
        }
        """;
    }
}

