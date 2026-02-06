using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using System.Linq;
using System.Text.Json;

namespace SaludSa.Usuarios.Infraestructura.Servicios;

/// <summary>
/// Implementación del constructor de plantilla Excel para usuarios
/// </summary>
public class ConstructorPlantillaUsuarioExcel : IConstructorPlantillaUsuarioExcel
{
    // Constantes para literales repetidos (S1192)
    private const string TipoParagraph = "paragraph";
    private const string TipoTable = "table";
    private const string TipoSubtitle = "subtitle";
    private const string OrigenTextoLibre = "Texto libre";
    private const string OrigenBaseCatalogo = "Base - Catálogo";
    
    // Constantes para datos de ejemplo en la plantilla
    private const string EjemploNombre = "Alejandra";
    private const string EjemploApellido = "León";
    private const string EjemploIdentificacion = "1715222277";
    private const string EjemploEmail = "aleon@prueba.com";
    private const string EjemploCodUsuario = "ABC001";
    private const string TipoZonaAgencia = "AGENCIA";
    private const string StringVacio = "";

    private static readonly JsonSerializerOptions JsonOptionsCamelCase = new JsonSerializerOptions
    {
        WriteIndented = false,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    /// <summary>
    /// Construye la configuración JSON para la plantilla Excel de usuarios
    /// </summary>
    public string ConstruirConfiguracion(DatosPlantillaUsuarioExcel datosPlantilla)
    {
        // Construir el documento Excel usando objetos en lugar de strings
        var documento = new ExcelDocument
        {
            Sheets = new List<SheetConfig>
            {
                // Hoja 1: Guía de plantilla
                new SheetConfig
                {
                    Name = "1.Guía de plantilla",
                    Sections = new List<SectionConfig>
                    {
                        new SectionConfig { Type = "title", Text = "GUÍA DE PLANTILLA" },
                        new SectionConfig
                        {
                            Type = "paragraph",
                            Text = "Introducción: La presente guía tiene como objetivo explicar el uso correcto del archivo Plantilla para Carga Masiva de Usuarios, el cual permite registrar múltiples usuarios en el sistema de forma simultánea mediante un archivo Excel."
                        },
                        new SectionConfig
                        {
                            Type = "note",
                            Text = "Ver ejemplo en la pestaña Plantilla para Carga Masiva. En la base-catálogo se encontrará un ejemplo de como se llena la matriz"
                        },
                        new SectionConfig
                        {
                            Type = TipoParagraph,
                            Text = "Pasos recomendado para la carga: \n1. Revisar la pestaña Base - Catálogo con la información oficial de la empresa.\n2. Completar la información de los usuarios en la pestaña Plantilla para Carga Masiva.\n3. Validar que todos los códigos utilizados existan en el catálogo.\n4. Guardar el archivo y proceder con la carga en el sistema."
                        },
                        new SectionConfig
                        {
                            Type = TipoParagraph,
                            Text = "Consideraciones sobre la Jerarquía: \nLa jerarquía define el nivel hasta elcual el usuario podrá visualizar información en el sistema.\nDependiendo del nivel jerárquico seleccionado, se deben completar los campos correspondientes.\nEjemplos:\nSi la jerarquía es Agencia (A), el usuario podrá visualizar información de su agencia.\nSi la jerarquía es Zona (Z), podrá visualizar todas las agencias asociadas a esa zona.\nSi la jerarquía es Región (R), podrá visualizar todas las zonas y agencias de la región."
                        },
                        new SectionConfig
                        {
                            Type = TipoParagraph,
                            Text = "Reglas importantes para la carga: \nNo dejar filas vacías entre registros.\nNo usar fórmulas en las celdas.\nNo usar códigos que no existan en la pestaña Base - Catálogo.\nEl correo electrónico debe ser único por usuario.\nVerificar que no existan espacios adicionales antes o después de los valores."
                        },
                        new SectionConfig
                        {
                            Type = "table",
                            Headers = new List<string> { "NOMBRE DEL CAMPO", "DESCRIPCIÓN", "OBLIGATORIO", "ORIGEN DEL VALOR" },
                            Rows = new List<List<string>>
                            {
                                new List<string> { "Nombres", "Nombres completos del usuario", "Sí", OrigenTextoLibre },
                                new List<string> { "Apellidos", "Apellidos completos del usuario", "Sí", OrigenTextoLibre },
                                new List<string> { "Tipo de Identificación", "Tipo de identificación (cédula, pasaporte, RUC)", "Sí", OrigenBaseCatalogo },
                                new List<string> { "Identificación", "Documento de identificación del usuario", "Sí", OrigenTextoLibre },
                                new List<string> { "Email", "Correo electrónico del usuario", "Sí", OrigenTextoLibre },
                                new List<string> { "Cod Usuario", "Código interno del usuario", "No", OrigenTextoLibre },
                                new List<string> { "IdPerfil", "ID del perfil asignado (GUID)", "Sí", OrigenBaseCatalogo },
                                new List<string> { "Cod Jerarquía", "Código del nivel jerárquico del usuario", "Sí", OrigenBaseCatalogo },
                                new List<string> { "Cod Zonificación", "Código de los niveles de zonificación", "Sí", OrigenBaseCatalogo }
                            }
                        }
                    }
                },
                // Hoja 2: Base - Catálogo
                new SheetConfig
                {
                    Name = "2.Base - Catálogo",
                    Sections = new List<SectionConfig>
                    {
                        new SectionConfig { Type = "title", Text = "BASE - CATÁLOGO" },
                        new SectionConfig
                        {
                            Type = TipoParagraph,
                            Text = "Esta pestaña contiene los catálogos oficiales que deben utilizarse para completar los campos codificados de la plantilla para carga masiva."
                        },
                        new SectionConfig { Type = TipoSubtitle, Text = "Tipos de Identificación" },
                        new SectionConfig
                        {
                            Type = TipoTable,
                            Headers = new List<string> { "COD", "Tipo de Identificación" },
                            Rows = datosPlantilla.TiposIdentificacion
                                .Select(t => new List<string> { t.Codigo, t.Descripcion })
                                .ToList()
                        },
                        new SectionConfig { Type = TipoSubtitle, Text = "Perfiles" },
                        new SectionConfig
                        {
                            Type = TipoTable,
                            Headers = new List<string> { "ID", "Perfiles" },
                            Rows = datosPlantilla.Perfiles
                                .Select(p => new List<string> { p.Codigo, p.Descripcion })
                                .ToList()
                        },
                        new SectionConfig { Type = TipoSubtitle, Text = "Jerarquía" },
                        new SectionConfig
                        {
                            Type = TipoTable,
                            Headers = new List<string> { "TipoZona", "NombreZona" },
                            Rows = datosPlantilla.Jerarquias
                                .Select(j => new List<string> { j.IdZona.ToString(), j.NombreZona })
                                .ToList()
                        },
                        new SectionConfig { Type = TipoSubtitle, Text = "Zonificación / Jerarquía" },
                        new SectionConfig
                        {
                            Type = TipoTable,
                            Headers = ConstruirCabecerasZonificacion(datosPlantilla.TiposZonaPorNivel),
                            Rows = datosPlantilla.ZonificacionFilas
                        },
                        new SectionConfig { Type = TipoSubtitle, Text = "Ejemplo de uso en la plantilla" },
                        new SectionConfig
                        {
                            Type = "example",
                            Headers = ConstruirCabecerasPlantillaCargaMasiva(datosPlantilla.TiposZonaPorNivel),
                            Row = ConstruirFilaEjemplo(datosPlantilla)
                        }
                    }
                },
                // Hoja 3: Plantilla para Carga Masiva
                new SheetConfig
                {
                    Name = "3.Plantilla para Carga Masiva",
                    Sections = new List<SectionConfig>
                    {
                        new SectionConfig { Type = "title", Text = "PLANTILLA CARGA MASIVA USUARIOS" },
                        new SectionConfig
                        {
                            Type = "paragraph",
                            Text = "Esta pestaña contiene el formato que debe utilizarse para realizar la carga de usuarios. Debe revisarse la pestaña base - catálogo"
                        },
                        new SectionConfig
                        {
                            Type = "note",
                            Text = "Nota: se debe validar número de digitos de cedula"
                        },
                        new SectionConfig
                        {
                            Type = TipoTable,
                            Headers = ConstruirCabecerasPlantillaCargaMasiva(datosPlantilla.TiposZonaPorNivel),
                            EmptyRows = 500
                        }
                    }
                }
            }
        };

        // Serializar el documento completo a JSON
        return JsonSerializer.Serialize(documento, JsonOptionsCamelCase);
    }

    /// <summary>
    /// Construye las cabeceras dinámicas para la tabla de zonificación
    /// Formato: COD | Provincia | COD | CIUDAD | COD | ZONA | COD | AGENCIA
    /// </summary>
    private static List<string> ConstruirCabecerasZonificacion(List<string> tiposZonaPorNivel)
    {
        var cabeceras = new List<string>();

        foreach (var tipoZona in tiposZonaPorNivel)
        {
            cabeceras.Add("COD");
            cabeceras.Add(tipoZona.ToUpper()); // Provincia, CIUDAD, ZONA, AGENCIA, etc.
        }

        return cabeceras;
    }

    /// <summary>
    /// Construye las cabeceras para la plantilla de carga masiva y el ejemplo
    /// Incluye las columnas de zonificación dinámicas después de JERARQUÍA
    /// Formato: COD. {NOMBRE_ZONA}* (ver catálogo) - solo el primer nivel tiene asterisco
    /// </summary>
    private static List<string> ConstruirCabecerasPlantillaCargaMasiva(List<string> tiposZonaPorNivel)
    {
        var cabeceras = new List<string>
        {
            "NOMBRES*",
            "APELLIDOS*",
            "TIPO IDENTIFICACIÓN*",
            "IDENTIFICACIÓN*",
            "EMAIL*",
            "CÓD USUARIO",
            "IDPERFIL* (ver catálogo)",
            "JERARQUÍA* (ver catálogo)"
        };

        // Agregar columnas de zonificación dinámicas según los tipos de zona encontrados
        // Solo el primer nivel tiene asterisco
        for (int i = 0; i < tiposZonaPorNivel.Count; i++)
        {
            var nombreZona = tiposZonaPorNivel[i].ToUpper();
            var asterisco = i == 0 ? "*" : "";
            cabeceras.Add($"COD. {nombreZona}{asterisco} (ver catálogo)");
        }

        return cabeceras;
    }

    /// <summary>
    /// Construye la fila de ejemplo usando datos reales de los catálogos
    /// </summary>
    private static List<string> ConstruirFilaEjemplo(DatosPlantillaUsuarioExcel datosPlantilla)
    {
        var fila = new List<string>();

        // Nombres (ejemplo)
        fila.Add(EjemploNombre);
        
        // Apellidos (ejemplo)
        fila.Add(EjemploApellido);

        // Tipo Identificación (usar código del primer tipo de identificación)
        var tipoIdentificacion = datosPlantilla.TiposIdentificacion.FirstOrDefault();
        fila.Add(!string.IsNullOrEmpty(tipoIdentificacion.Codigo) ? tipoIdentificacion.Codigo : StringVacio);

        // Identificación (ejemplo)
        fila.Add(EjemploIdentificacion);

        // Email (ejemplo)
        fila.Add(EjemploEmail);

        // Cod Usuario (ejemplo)
        fila.Add(EjemploCodUsuario);

        // IdPerfil (usar ID del primer perfil)
        var perfil = datosPlantilla.Perfiles.FirstOrDefault();
        fila.Add(!string.IsNullOrEmpty(perfil.Codigo) ? perfil.Codigo : StringVacio); // Codigo ahora contiene el IdPerfil como string

        // Jerarquía (usar IdZona de Agencia si existe, sino el primero)
        var jerarquia = datosPlantilla.Jerarquias.FirstOrDefault(j => j.TipoZona.Equals(TipoZonaAgencia, StringComparison.OrdinalIgnoreCase));
        if (jerarquia.IdZona == Guid.Empty && datosPlantilla.Jerarquias.Count > 0)
        {
            jerarquia = datosPlantilla.Jerarquias.FirstOrDefault();
        }
        fila.Add(jerarquia.IdZona != Guid.Empty ? jerarquia.IdZona.ToString() : StringVacio);

        // Valores de zonificación (usar la primera fila de zonificación si existe)
        if (datosPlantilla.ZonificacionFilas.Count > 0 && datosPlantilla.TiposZonaPorNivel.Count > 0)
        {
            var primeraFilaZonificacion = datosPlantilla.ZonificacionFilas[0];
            // La fila de zonificación tiene pares COD/NOMBRE, necesitamos solo los códigos
            // Cada tipo de zona tiene COD y NOMBRE, así que tomamos los códigos (índices pares: 0, 2, 4, ...)
            for (int i = 0; i < datosPlantilla.TiposZonaPorNivel.Count && i * 2 < primeraFilaZonificacion.Count; i++)
            {
                var codigoZona = primeraFilaZonificacion[i * 2];
                fila.Add(codigoZona ?? StringVacio);
            }
        }
        else
        {
            // Si no hay datos de zonificación, agregar strings vacíos
            foreach (var _ in datosPlantilla.TiposZonaPorNivel)
            {
                fila.Add(StringVacio);
            }
        }

        return fila;
    }
}
