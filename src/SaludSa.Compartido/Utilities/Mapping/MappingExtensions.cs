using System.Linq;
using AutoMapper;

namespace SaludSa.Compartido.Utilities.Mapping;

/// <summary>
/// Extensiones para facilitar la configuración de AutoMapper
/// 
/// Estas extensiones simplifican la configuración común de mapeos,
/// permitiendo que los desarrolladores configuren AutoMapper de forma más sencilla.
/// </summary>
public static class MappingExtensions
{
    /// <summary>
    /// Configura el mapeo automático de propiedades DateTime? a string? usando Formato.DateTimeToString
    /// 
    /// Esta extensión detecta automáticamente todas las propiedades de tipo DateTime? o DateTime
    /// en el origen que tengan una propiedad correspondiente de tipo string? en el destino
    /// con el mismo nombre, y las convierte automáticamente usando Formato.DateTimeToString.
    /// 
    /// Ejemplo:
    /// Si tienes:
    ///   Origen: public DateTime? FechaVenta { get; set; }
    ///   Destino: public string? FechaVenta { get; set; }
    /// 
    /// Esta extensión automáticamente mapeará:
    ///   FechaVenta (DateTime?) → FechaVenta (string?) usando Formato.DateTimeToString
    /// 
    /// No necesitas configurar manualmente cada campo DateTime? si tiene el mismo nombre.
    /// </summary>
    /// <typeparam name="TSource">Tipo de origen</typeparam>
    /// <typeparam name="TDestination">Tipo de destino</typeparam>
    /// <param name="mappingExpression">Expresión de mapeo de AutoMapper</param>
    /// <returns>La misma expresión de mapeo para permitir encadenamiento</returns>
    public static IMappingExpression<TSource, TDestination> AutoMapDateTimeToString<TSource, TDestination>(
        this IMappingExpression<TSource, TDestination> mappingExpression)
    {
        var sourceType = typeof(TSource);
        var destType = typeof(TDestination);
        var converter = new DateTimeToStringConverter();

        // Buscar todas las propiedades DateTime? en el origen que tengan correspondencia string? en el destino
        foreach (var sourceProp in sourceType.GetProperties())
        {
            var sourcePropType = sourceProp.PropertyType;
            // Verificar si es DateTime? o DateTime
            var isDateTime = sourcePropType == typeof(DateTime) || 
                           (sourcePropType.IsGenericType && 
                            sourcePropType.GetGenericTypeDefinition() == typeof(Nullable<>) &&
                            sourcePropType.GetGenericArguments()[0] == typeof(DateTime));
            
            if (isDateTime)
            {
                var destProp = destType.GetProperty(sourceProp.Name);
                if (destProp != null)
                {
                    var destPropType = destProp.PropertyType;
                    var isString = destPropType == typeof(string) ||
                                  (destPropType.IsGenericType &&
                                   destPropType.GetGenericTypeDefinition() == typeof(Nullable<>) &&
                                   destPropType.GetGenericArguments()[0] == typeof(string));
                    
                    if (isString)
                    {
                        mappingExpression.ForMember(
                            destProp.Name,
                            opt => opt.ConvertUsing(converter, sourceProp.Name));
                    }
                }
            }
        }

        return mappingExpression;
    }

    /// <summary>
    /// Ignora todas las propiedades del destino que no existan en el origen
    /// 
    /// Esta extensión evita errores de AutoMapper cuando el DTO tiene propiedades
    /// que no existen en la entidad de origen. Sin esto, AutoMapper lanzaría una excepción
    /// indicando que no sabe cómo mapear esas propiedades.
    /// 
    /// Ejemplo:
    /// Si tienes:
    ///   Origen: public class Entidad { public string Nombre { get; set; } }
    ///   Destino: public class Dto { public string Nombre { get; set; } public string Extra { get; set; } }
    /// 
    /// Esta extensión automáticamente ignorará la propiedad "Extra" del destino
    /// porque no existe en el origen, evitando errores de mapeo.
    /// 
    /// NOTA: Si necesitas mapear una propiedad del destino que no existe en el origen,
    /// debes configurarla manualmente con .ForMember() antes de llamar a esta extensión,
    /// o usar .ForMember(dest => dest.Propiedad, opt => opt.Ignore()) para ignorarla explícitamente.
    /// </summary>
    /// <typeparam name="TSource">Tipo de origen</typeparam>
    /// <typeparam name="TDestination">Tipo de destino</typeparam>
    /// <param name="mappingExpression">Expresión de mapeo de AutoMapper</param>
    /// <returns>La misma expresión de mapeo para permitir encadenamiento</returns>
    public static IMappingExpression<TSource, TDestination> IgnoreNonMatchingProperties<TSource, TDestination>(
        this IMappingExpression<TSource, TDestination> mappingExpression)
    {
        var sourceType = typeof(TSource);
        var destType = typeof(TDestination);

        foreach (var propName in destType.GetProperties().Select(destProp => destProp.Name))
        {
            var sourceProp = sourceType.GetProperty(propName);
            if (sourceProp == null)
            {
                mappingExpression.ForMember(propName, opt => opt.Ignore());
            }
        }

        return mappingExpression;
    }
}

