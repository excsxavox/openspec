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
                  "text": "Pasos recomendado para la carga: \n1. Revisar la pestaña Base - Catálogo con la información oficial de la empresa.\n2. Completar la información de los usuarios en la pestaña Plantilla para Carga Masiva.\n3. Validar que todos los códigos utilizados existan en el catálogo."
                },
                {
                  "type": "paragraph",
                  "text": "Consideraciones sobre la Jerarquía: \nLa jerarquía define el nivel hasta elcual el usuario podrá visualizar información en el sistema.\nDependiendo del nivel jerárquico seleccionado, se deben completar los campos correspondientes.\nEjemplos:\nSi la jerarquía es Agencia (A), el usuario podrá visualizar información de su agencia.\nSi la jerarquía es Zona (Z), podrá visualizar todas las agencias asociadas a esa zona.\nSi la jerarquía es Región (R), podrá visualizar todas las zonas y agencias de la región."
                },
                {
                  "type": "paragraph",
                  "text": "Reglas importantes para la carga: \nNo dejar filas vacías entre registros.\nNo usar fórmulas en las celdas.\nNo usar códigos que no existan en la pestaña Base - Catálogo.\nEl correo electrónico debe ser único por usuario.\nVerificar que no existan espacios adicionales antes o después de los valores."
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
                    ["Nombres", "Nombres completos del usuario", "Sí", "Texto libre"],
                    ["Apellidos", "Apellidos completos del usuario", "Sí", "Texto libre"],
                    ["Tipo de Identificación", "Tipo de identificación (cédula, pasaporte, RUC)", "Sí", "Base - Catálogo"],
                    ["Identificación", "Documento de identificación del usuario", "Sí", "Texto libre"],
                    ["Email", "Correo electrónico del usuario", "Sí", "Texto libre"],
                    ["Cod Usuario", "Código interno del usuario", "No", "Texto libre"],
                    ["Cod Perfil", "Código del perfil asignado", "Sí", "Base - Catálogo"],
                    ["Cod Jerarquía", "Código del nivel jerárquico del usuario", "Sí", "Base - Catálogo"],
                    ["Cod Zonificación", "Código de los niveles de zonificación", "Sí", "Base - Catálogo"]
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
                  "type": "paragraph",
                  "text": "Esta pestaña contiene los catálogos oficiales que deben utilizarse para completar los campos codificados de la plantilla para carga masiva."
                },
                {
                  "type": "paragraph",
                  "text": "Catálogo de ejemplo (dinámico por sponsor)"
                },
                {
                  "type": "subtitle",
                  "text": "Tipos de Identificación"
                },
                {
                  "type": "table",
                  "headers": ["COD", "Tipo de Identificación"],
                  "rows": [
                    ["CED", "Cédula de Identidad"],
                    ["PAS", "Pasaporte"],
                    ["RUC", "RUC"]
                  ]
                },
                {
                  "type": "subtitle",
                  "text": "Perfiles"
                },
                {
                  "type": "table",
                  "headers": ["COD", "Perfiles"],
                  "rows": [
                    ["AS1","Asesor"],
                    ["SUP1","Jefe Agencia"],
                    ["JF1","Jefe Zonal"],
                    ["GR1", "Gerente Regional"],
                    ["ADM1", "Administrador"]
                  ]
                },
                {
                  "type": "subtitle",
                  "text": "Jerarquía"
                },
                {
                  "type": "table",
                  "headers": ["COD", "Jerarquía (nivel usuario)"],
                  "rows": [
                    ["P","País"],
                    ["R","Región"],
                    ["Z","Zona"],
                    ["A", "Agencia"]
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
                  "text": "Esta pestaña contiene el formato que debe utilizarse para realizar la carga de usuarios. Debe revisarse la pestaña base - catálogo"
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
                    "COD PERFIL* (ver catálogo)",
                    "JERARQUÍA* (ver catálogo)",
                    "COD ZONIFICACIÓN NIVEL 1* (ver catálogo)",
                    "COD ZONIFICACIÓN NIVEL 2* (ver catálogo)",
                    "COD ZONIFICACIÓN NIVEL 3* (ver catálogo)",
                    "COD ZONIFICACIÓN NIVEL 4* (ver catálogo)"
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

