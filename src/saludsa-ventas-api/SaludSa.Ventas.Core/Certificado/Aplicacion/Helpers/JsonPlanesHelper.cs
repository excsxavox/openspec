using System.Text.Json;
using ClavesJsonCore = SaludSa.Ventas.Core.Certificado.Dominio.Constantes.ClavesJson;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Helper para extraer arrays de planes desde respuestas JSON de diferentes formatos
/// </summary>
public static class JsonPlanesHelper
{
    /// <summary>
    /// Extrae el array de planes desde una respuesta JSON que puede tener diferentes estructuras
    /// </summary>
    public static JsonElement? ExtraerArrayPlanes(JsonElement planesResponse)
    {
        // Si la respuesta es directamente un array, retornarlo
        if (planesResponse.ValueKind == JsonValueKind.Array)
        {
            return planesResponse;
        }

        // Intentar estructura POST (data.planes o data.productos)
        var resultadoData = ExtraerArrayPlanesDesdeData(planesResponse);
        if (resultadoData.HasValue)
        {
            return resultadoData.Value;
        }

        // También intentar con "datos" (versión en español)
        var resultadoDatos = ExtraerArrayPlanesDesdeDatos(planesResponse);
        if (resultadoDatos.HasValue)
        {
            return resultadoDatos.Value;
        }

        // Intentar buscar productos o planes directamente en la raíz
        var resultadoRaiz = BuscarArrayEnRaiz(planesResponse);
        if (resultadoRaiz.HasValue)
        {
            return resultadoRaiz.Value;
        }

        return null;
    }

    /// <summary>
    /// Busca array de planes en propiedades de la raíz
    /// </summary>
    private static JsonElement? BuscarArrayEnRaiz(JsonElement planesResponse)
    {
        var propiedadesRaiz = new[] 
        { 
            (ClavesJsonCore.PlanesAgrupados, "raíz.planesAgrupados"),
            (ClavesJsonCore.Productos, "raíz.productos"),
            (ClavesJsonCore.Planes, "raíz.planes")
        };

        foreach (var (propiedad, _) in propiedadesRaiz)
        {
            var resultado = BuscarArrayEnPropiedad(planesResponse, propiedad);
            if (resultado.HasValue)
            {
                return resultado.Value;
            }
        }

        return null;
    }

    /// <summary>
    /// Extrae el array de planes desde la propiedad "data"
    /// </summary>
    private static JsonElement? ExtraerArrayPlanesDesdeData(JsonElement planesResponse)
    {
        if (!planesResponse.TryGetProperty(ClavesJsonCore.Data, out var dataElement))
            return null;

        // Buscar planesAgrupados primero (estructura de planes-con-precios)
        var resultado = BuscarArrayEnPropiedad(dataElement, ClavesJsonCore.PlanesAgrupados);
        if (resultado.HasValue)
            return resultado.Value;

        resultado = BuscarArrayEnPropiedad(dataElement, ClavesJsonCore.Productos);
        if (resultado.HasValue)
            return resultado.Value;

        resultado = BuscarArrayEnPropiedad(dataElement, ClavesJsonCore.Planes);
        if (resultado.HasValue)
            return resultado.Value;

        // Intentar estructura GET (data es array directamente)
        if (dataElement.ValueKind == JsonValueKind.Array)
        {
            return dataElement;
        }

        return null;
    }

    /// <summary>
    /// Extrae el array de planes desde la propiedad "datos" (versión en español)
    /// </summary>
    private static JsonElement? ExtraerArrayPlanesDesdeDatos(JsonElement planesResponse)
    {
        if (!planesResponse.TryGetProperty(ClavesJsonCore.Datos, out var datosElement))
            return null;

        var resultado = BuscarArrayEnPropiedad(datosElement, ClavesJsonCore.PlanesAgrupados);
        if (resultado.HasValue)
            return resultado.Value;

        resultado = BuscarArrayEnPropiedad(datosElement, ClavesJsonCore.Productos);
        if (resultado.HasValue)
            return resultado.Value;

        resultado = BuscarArrayEnPropiedad(datosElement, ClavesJsonCore.Planes);
        if (resultado.HasValue)
            return resultado.Value;

        return null;
    }

    /// <summary>
    /// Busca un array en una propiedad específica del JSON
    /// </summary>
    private static JsonElement? BuscarArrayEnPropiedad(JsonElement root, string propiedad)
    {
        if (root.TryGetProperty(propiedad, out var elemento) &&
            elemento.ValueKind == JsonValueKind.Array)
        {
            return elemento;
        }
        return null;
    }
}
