using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace SaludSa.Compartido.Utilities;

/// <summary>
/// Utilidades para formateo de texto
/// </summary>
public static class FormatoTexto
{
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
        textoLimpio = Regex.Replace(textoLimpio, @"[^a-z0-9\s]", string.Empty);

        // Dividir por espacios y convertir a camelCase
        var palabras = textoLimpio.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        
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
}