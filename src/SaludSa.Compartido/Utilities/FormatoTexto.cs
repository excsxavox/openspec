using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SaludSa.Compartido.Utilities;

/// <summary>
/// Utilidades para formateo de texto
/// </summary>
public static partial class FormatoTexto
{
    private static readonly char[] SeparadorEspacios = { ' ' };

    /// <summary>
    /// Palabras típicas en nombres de propiedades (ASCII) y su forma correcta en mayúsculas con tilde o ñ en español.
    /// </summary>
    private static readonly Dictionary<string, string> PalabrasEncabezadoEspanolConTilde =
        new(StringComparer.Ordinal)
        {
            ["ANIO"] = "AÑO",
            ["APLICACION"] = "APLICACIÓN",
            ["ASIGNACION"] = "ASIGNACIÓN",
            ["AUTORIZACION"] = "AUTORIZACIÓN",
            ["CANCELACION"] = "CANCELACIÓN",
            ["CATEGORIA"] = "CATEGORÍA",
            ["COMPANIA"] = "COMPAÑÍA",
            ["COMPOSICION"] = "COMPOSICIÓN",
            ["COTIZACION"] = "COTIZACIÓN",
            ["DESCRIPCION"] = "DESCRIPCIÓN",
            ["DEVOLUCION"] = "DEVOLUCIÓN",
            ["DIAS"] = "DÍAS",
            ["DIRECCION"] = "DIRECCIÓN",
            ["DISCRIMINACION"] = "DISCRIMINACIÓN",
            ["EMISION"] = "EMISIÓN",
            ["IDENTIFICACION"] = "IDENTIFICACIÓN",
            ["LIQUIDACION"] = "LIQUIDACIÓN",
            ["MEDICION"] = "MEDICIÓN",
            ["NOTIFICACION"] = "NOTIFICACIÓN",
            ["NUMERO"] = "NÚMERO",
            ["OBSERVACION"] = "OBSERVACIÓN",
            ["OBTENCION"] = "OBTENCIÓN",
            ["OPERACION"] = "OPERACIÓN",
            ["POLIZA"] = "PÓLIZA",
            ["REGION"] = "REGIÓN",
            ["RELACION"] = "RELACIÓN",
            ["RETENCION"] = "RETENCIÓN",
            ["SITUACION"] = "SITUACIÓN",
            ["TELEFONO"] = "TELÉFONO",
            ["TRANSACCION"] = "TRANSACCIÓN",
            ["UBICACION"] = "UBICACIÓN",
            ["VERIFICACION"] = "VERIFICACIÓN",
        };

    [GeneratedRegex(@"[^a-z0-9\s]", RegexOptions.None)]
    private static partial Regex CaracteresEspecialesRegex();

    /// <summary>
    /// Convierte un texto a formato lowerCamelCase sin tildes, espacios ni caracteres especiales
    /// Ejemplo: "REGIÓN 03 AUSTRO" → "region03Austro"
    /// </summary>
    /// <param name="texto">Texto a convertir</param>
    /// <returns>Texto en formato lowerCamelCase sin tildes</returns>
    public static string ConvertirACamelCase(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return string.Empty;

        // Normalizar y remover tildes
        var textoNormalizado = texto.Normalize(NormalizationForm.FormD);
        var sinTildes = new StringBuilder();
        
        foreach (var caracter in textoNormalizado)
        {
            var categoria = CharUnicodeInfo.GetUnicodeCategory(caracter);
            if (categoria != UnicodeCategory.NonSpacingMark)
            {
                sinTildes.Append(caracter);
            }
        }

        var textoLimpio = sinTildes.ToString();

        // Convertir a minúsculas
        textoLimpio = textoLimpio.ToLowerInvariant();

        // Remover caracteres especiales excepto letras, números y espacios
        textoLimpio = CaracteresEspecialesRegex().Replace(textoLimpio, string.Empty);

        // Dividir por espacios y convertir a camelCase
        var palabras = textoLimpio.Split(SeparadorEspacios, StringSplitOptions.RemoveEmptyEntries);
        
        if (palabras.Length == 0)
            return string.Empty;

        var resultado = new StringBuilder();
        
        // Primera palabra en minúsculas
        resultado.Append(palabras[0]);
        
        // Resto de palabras con primera letra mayúscula
        for (int i = 1; i < palabras.Length; i++)
        {
            if (palabras[i].Length > 0)
            {
                resultado.Append(char.ToUpperInvariant(palabras[i][0]));
                if (palabras[i].Length > 1)
                {
                    resultado.Append(palabras[i].AsSpan(1));
                }
            }
        }

        return resultado.ToString();
    }

    /// <summary>
    /// Convierte un nombre de propiedad en PascalCase a formato de encabezado con espacios y mayúsculas.
    /// Detecta letras mayúsculas y antepone un espacio antes de cada una (excepto la primera), luego convierte el resultado completo a mayúsculas
    /// y aplica tildes o ñ en palabras españolas frecuentes (p. ej. NÚMERO, IDENTIFICACIÓN, PÓLIZA).
    /// Si el texto ya incluye caracteres acentuados, <see cref="string.ToUpperInvariant"/> los conserva.
    /// </summary>
    /// <param name="nombrePropiedad">Nombre de la propiedad en PascalCase (ej: "NumeroCertificado")</param>
    /// <returns>Nombre formateado para encabezado (ej: "NÚMERO CERTIFICADO")</returns>
    /// <example>
    /// "NumeroCertificado" → "NÚMERO CERTIFICADO"
    /// "FechaPrimerPago" → "FECHA PRIMER PAGO"
    /// "IdentificacionTitular" → "IDENTIFICACIÓN TITULAR"
    /// </example>
    public static string ConvertirAFormatoEncabezado(string? nombrePropiedad)
    {
        if (string.IsNullOrWhiteSpace(nombrePropiedad))
            return string.Empty;

        var resultado = new StringBuilder();

        for (int i = 0; i < nombrePropiedad.Length; i++)
        {
            char caracter = nombrePropiedad[i];

            // Si es una letra mayúscula y no es el primer carácter, agregar un espacio antes
            if (char.IsUpper(caracter) && i > 0)
            {
                resultado.Append(' ');
            }

            resultado.Append(caracter);
        }

        var enMayusculas = resultado.ToString().ToUpperInvariant();
        return AplicarTildesEncabezadoPalabrasConocidas(enMayusculas);
    }

    /// <summary>
    /// Sustituye tokens separados por espacio que coincidan con formas sin tilde por la ortografía en mayúsculas con tilde o ñ.
    /// </summary>
    private static string AplicarTildesEncabezadoPalabrasConocidas(string encabezadoEnMayusculas)
    {
        if (string.IsNullOrEmpty(encabezadoEnMayusculas))
            return encabezadoEnMayusculas;

        var partes = encabezadoEnMayusculas.Split(SeparadorEspacios, StringSplitOptions.RemoveEmptyEntries);
        if (partes.Length == 0)
            return encabezadoEnMayusculas;

        for (var i = 0; i < partes.Length; i++)
        {
            if (PalabrasEncabezadoEspanolConTilde.TryGetValue(partes[i], out var conTilde))
            {
                partes[i] = conTilde;
            }
        }

        return string.Join(' ', partes);
    }

    /// <summary>
    /// Agrega un campo derivado en camelCase a objetos JSON recursivamente.
    /// Busca el campo origen y agrega el campo destino con el valor convertido a camelCase justo después del origen.
    /// </summary>
    /// <param name="elemento">Elemento JSON a procesar</param>
    /// <param name="campoOrigen">Nombre del campo origen (ej: "hierarchy_label")</param>
    /// <param name="campoDestino">Nombre del campo destino a agregar (ej: "hierarchy_code")</param>
    /// <returns>JsonElement modificado con el campo destino agregado</returns>
    /// <example>
    /// Si tienes: { "hierarchy_label": "REGIÓN", "name": "..." }
    /// Y llamas: AgregarCampoDerivadoCamelCase(elemento, "hierarchy_label", "hierarchy_code")
    /// Obtienes: { "hierarchy_label": "REGIÓN", "hierarchy_code": "region", "name": "..." }
    /// </example>
    public static JsonElement AgregarCampoDerivadoCamelCase(
        JsonElement elemento, 
        string campoOrigen, 
        string campoDestino)
    {
        if (elemento.ValueKind == JsonValueKind.Array)
        {
            var elementosModificados = new List<JsonElement>();
            foreach (var item in elemento.EnumerateArray())
            {
                elementosModificados.Add(AgregarCampoDerivadoCamelCase(item, campoOrigen, campoDestino));
            }
            var jsonArray = JsonSerializer.Serialize(elementosModificados);
            return JsonSerializer.Deserialize<JsonElement>(jsonArray);
        }
        else if (elemento.ValueKind == JsonValueKind.Object)
        {
            return ProcesarObjetoJson(elemento, campoOrigen, campoDestino);
        }

        return elemento;
    }

    private static JsonElement ProcesarObjetoJson(JsonElement elemento, string campoOrigen, string campoDestino)
    {
        var diccionario = new Dictionary<string, object>();

        // Copiar todas las propiedades, insertando el campo destino justo después del origen
        foreach (var propiedad in elemento.EnumerateObject())
        {
            var valor = ObtenerValorPropiedad(propiedad, campoOrigen, campoDestino);
            diccionario[propiedad.Name] = valor;

            // Si encontramos el campo origen, agregar el campo destino justo después
            if (propiedad.Name == campoOrigen && valor is string textoOrigen && !string.IsNullOrEmpty(textoOrigen))
            {
                diccionario[campoDestino] = ConvertirACamelCase(textoOrigen);
            }
        }

        var jsonString = JsonSerializer.Serialize(diccionario);
        return JsonSerializer.Deserialize<JsonElement>(jsonString);
    }

    private static object ObtenerValorPropiedad(JsonProperty propiedad, string campoOrigen, string campoDestino)
    {
        // Procesar recursivamente arrays y objetos
        if (propiedad.Value.ValueKind == JsonValueKind.Array || 
            propiedad.Value.ValueKind == JsonValueKind.Object)
        {
            var valorRecursivo = AgregarCampoDerivadoCamelCase(propiedad.Value, campoOrigen, campoDestino);
            return JsonSerializer.Deserialize<object>(JsonSerializer.Serialize(valorRecursivo))!;
        }

        // Copiar valores primitivos directamente
        return propiedad.Value.ValueKind switch
        {
            JsonValueKind.String => propiedad.Value.GetString() ?? string.Empty,
            JsonValueKind.Number => propiedad.Value.TryGetInt64(out var intVal) 
                ? (object)intVal 
                : propiedad.Value.GetDouble(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Null => null!,
            _ => propiedad.Value.GetRawText()
        };
    }
}