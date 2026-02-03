using System.Text.Json;
using ClavesJsonCore = SaludSa.Ventas.Core.Certificado.Dominio.Constantes.ClavesJson;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Helper para buscar códigos de identificación en listas JSON
/// </summary>
public static class CodigoIdentificacionHelper
{
    /// <summary>
    /// Busca un código de identificación en una lista de tipos de identificación
    /// </summary>
    public static string? BuscarCodigoIdentificacionEnLista(List<JsonElement> tiposIdentificacion, string codigoBuscado)
    {
        foreach (var tipoIdentificacion in tiposIdentificacion)
        {
            var codigoEncontrado = BuscarCodigoEnJsonElement(tipoIdentificacion, codigoBuscado) 
                                   ?? BuscarNombreEnJsonElement(tipoIdentificacion, codigoBuscado);
            if (codigoEncontrado != null)
            {
                return codigoEncontrado;
            }
        }
        
        return null;
    }

    /// <summary>
    /// Busca el código de identificación por código
    /// </summary>
    private static string? BuscarCodigoEnJsonElement(JsonElement tipoIdentificacion, string codigoBuscado)
    {
        if (!tipoIdentificacion.TryGetProperty(ClavesJsonCore.Code, out var codeElement))
        {
            return null;
        }
        
        var codeValue = codeElement.GetString();
        return codeValue?.Equals(codigoBuscado, StringComparison.OrdinalIgnoreCase) == true 
            ? codeValue 
            : null;
    }

    /// <summary>
    /// Busca el código de identificación por nombre
    /// </summary>
    private static string? BuscarNombreEnJsonElement(JsonElement tipoIdentificacion, string codigoBuscado)
    {
        if (!tipoIdentificacion.TryGetProperty(ClavesJsonCore.Name, out var nameElement))
        {
            return null;
        }
        
        var nameValue = nameElement.GetString();
        if (nameValue?.Equals(codigoBuscado, StringComparison.OrdinalIgnoreCase) != true)
        {
            return null;
        }
        
        // Si encontramos por nombre, retornar el código
        if (tipoIdentificacion.TryGetProperty(ClavesJsonCore.Code, out var codeFromName))
        {
            return codeFromName.GetString();
        }
        
        return null;
    }
}
