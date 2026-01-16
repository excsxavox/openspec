using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SaludSa.Compartido.Utilities;

/// <summary>
/// Utilidades para formateo de texto
/// </summary>
public static class FormatoTexto
{
    private static readonly char[] SeparadorEspacios = { ' ' };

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
        textoLimpio = Regex.Replace(textoLimpio, @"[^a-z0-9\s]", string.Empty, RegexOptions.None, TimeSpan.FromSeconds(1));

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
                    resultado.Append(palabras[i].Substring(1));
                }
            }
        }

        return resultado.ToString();
    }

    /// <summary>
    /// Convierte un nombre de propiedad en PascalCase a formato de encabezado con espacios y mayúsculas.
    /// Detecta letras mayúsculas y antepone un espacio antes de cada una (excepto la primera), luego convierte todo a mayúsculas.
    /// </summary>
    /// <param name="nombrePropiedad">Nombre de la propiedad en PascalCase (ej: "NumeroCertificado")</param>
    /// <returns>Nombre formateado para encabezado (ej: "NUMERO CERTIFICADO")</returns>
    /// <example>
    /// "NumeroCertificado" → "NUMERO CERTIFICADO"
    /// "FechaPrimerPago" → "FECHA PRIMER PAGO"
    /// "IdentificacionTitular" → "IDENTIFICACION TITULAR"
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
        
        // Convertir todo a mayúsculas
        return resultado.ToString().ToUpperInvariant();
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
            var diccionario = new Dictionary<string, object>();
            bool campoOrigenEncontrado = false;
            string? valorOrigen = null;

            // Copiar todas las propiedades, insertando el campo destino justo después del origen
            foreach (var propiedad in elemento.EnumerateObject())
            {
                object valor;
                
                // Procesar recursivamente arrays y objetos
                if (propiedad.Value.ValueKind == JsonValueKind.Array)
                {
                    valor = AgregarCampoDerivadoCamelCase(propiedad.Value, campoOrigen, campoDestino);
                    valor = JsonSerializer.Deserialize<object>(JsonSerializer.Serialize(valor))!;
                }
                else if (propiedad.Value.ValueKind == JsonValueKind.Object)
                {
                    valor = AgregarCampoDerivadoCamelCase(propiedad.Value, campoOrigen, campoDestino);
                    valor = JsonSerializer.Deserialize<object>(JsonSerializer.Serialize(valor))!;
                }
                else
                {
                    // Copiar valores primitivos directamente
                    valor = propiedad.Value.ValueKind switch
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

                diccionario[propiedad.Name] = valor;

                // Si encontramos el campo origen, agregar el campo destino justo después
                if (propiedad.Name == campoOrigen && valor is string textoOrigen && !string.IsNullOrEmpty(textoOrigen))
                {
                    campoOrigenEncontrado = true;
                    valorOrigen = textoOrigen;
                    var valorDestino = ConvertirACamelCase(textoOrigen);
                    diccionario[campoDestino] = valorDestino;
                }
            }

            // Si el campo origen existe pero no se agregó el destino (por alguna razón), agregarlo al final
            if (campoOrigenEncontrado && !diccionario.ContainsKey(campoDestino) && !string.IsNullOrEmpty(valorOrigen))
            {
                diccionario[campoDestino] = ConvertirACamelCase(valorOrigen);
            }

            var jsonString = JsonSerializer.Serialize(diccionario);
            return JsonSerializer.Deserialize<JsonElement>(jsonString);
        }

        return elemento;
    }
}