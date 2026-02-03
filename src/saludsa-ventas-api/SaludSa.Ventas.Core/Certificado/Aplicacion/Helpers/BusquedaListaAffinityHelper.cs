using System;
using System.Collections.Generic;
using System.Reflection;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Helper genérico para búsqueda en listas de DTOs de Affinity
/// Elimina duplicación entre métodos Buscar*EnLista
/// </summary>
public static class BusquedaListaAffinityHelper
{
    /// <summary>
    /// Busca un elemento en una lista de DTOs de Affinity por código o nombre
    /// </summary>
    public static int? BuscarEnLista<T>(
        List<T> elementos,
        string codigoNormalizado,
        bool incluirLogging = false,
        List<string>? elementosEncontrados = null) where T : class
    {
        foreach (var elemento in elementos)
        {
            var idLong = ObtenerIdLong(elemento);
            var idAffinity = ConversionCodigosAffinityHelper.ConvertirIdLongAInt(idLong);
            if (!idAffinity.HasValue)
            {
                continue;
            }

            // Agregar para logging si se requiere
            if (incluirLogging && elementosEncontrados != null)
            {
                AgregarParaLogging(elemento, idAffinity.Value, elementosEncontrados);
            }

            // Buscar por código
            var code = ObtenerPropiedadString(elemento, "Code");
            var resultadoPorCodigo = ConversionCodigosAffinityHelper.BuscarPorCodigo(code, codigoNormalizado, idAffinity.Value);
            if (resultadoPorCodigo.HasValue)
            {
                return resultadoPorCodigo.Value;
            }

            // Buscar por nombre
            var name = ObtenerPropiedadString(elemento, "Name");
            var resultadoPorNombre = ConversionCodigosAffinityHelper.BuscarPorNombre(name, codigoNormalizado, idAffinity.Value);
            if (resultadoPorNombre.HasValue)
            {
                return resultadoPorNombre.Value;
            }
        }

        return null;
    }

    /// <summary>
    /// Busca una provincia por nombre con búsqueda flexible (contiene/está contenido)
    /// </summary>
    public static int? BuscarProvinciaPorNombre(string? nameValue, string codigoNormalizado, int idAffinity)
    {
        if (string.IsNullOrWhiteSpace(nameValue))
        {
            return null;
        }

        var nameNormalizado = nameValue.Trim().ToUpperInvariant();
        if (nameNormalizado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase) ||
            nameNormalizado.Contains(codigoNormalizado, StringComparison.OrdinalIgnoreCase) ||
            codigoNormalizado.Contains(nameNormalizado, StringComparison.OrdinalIgnoreCase))
        {
            return idAffinity;
        }
        
        return null;
    }

    /// <summary>
    /// Agrega información de elemento para logging
    /// </summary>
    private static void AgregarParaLogging<T>(T elemento, int idAffinity, List<string> elementosEncontrados) where T : class
    {
        var code = ObtenerPropiedadString(elemento, "Code");
        var name = ObtenerPropiedadString(elemento, "Name");
        
        if (!string.IsNullOrWhiteSpace(code) || !string.IsNullOrWhiteSpace(name))
        {
            var tipoNombre = typeof(T).Name.Replace("Dto", "");
            elementosEncontrados.Add($"id:{idAffinity} code:{code ?? string.Empty} name:{name ?? string.Empty}");
        }
    }

    /// <summary>
    /// Obtiene el valor de la propiedad Id como long usando reflexión
    /// </summary>
    private static long ObtenerIdLong<T>(T elemento) where T : class
    {
        var propiedad = typeof(T).GetProperty("Id");
        if (propiedad != null)
        {
            var valor = propiedad.GetValue(elemento);
            if (valor != null)
            {
                return Convert.ToInt64(valor);
            }
        }
        return 0L;
    }

    /// <summary>
    /// Obtiene el valor de una propiedad string usando reflexión
    /// </summary>
    private static string? ObtenerPropiedadString<T>(T elemento, string nombrePropiedad) where T : class
    {
        var propiedad = typeof(T).GetProperty(nombrePropiedad);
        if (propiedad != null)
        {
            return propiedad.GetValue(elemento) as string;
        }
        return null;
    }
}
