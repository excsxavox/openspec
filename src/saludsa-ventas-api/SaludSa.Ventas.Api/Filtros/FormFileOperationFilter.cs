using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Linq;
using System.Reflection;

namespace SaludSa.Ventas.Api.Filtros;

/// <summary>
/// Filtro para manejar IFormFile en Swagger
/// </summary>
public class FormFileOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        try
        {
            var methodInfo = context.MethodInfo;
            if (methodInfo == null) return;

            var parameters = methodInfo.GetParameters();
            if (parameters == null) return;

            // Buscar parámetros IFormFile directos o DTOs que contengan IFormFile
            // Buscar parámetros IFormFile directos o DTOs [FromForm] que contengan IFormFile
            var formFileParams = parameters
                .Where(p => p.ParameterType == typeof(IFormFile) || 
                           p.ParameterType == typeof(IFormFile[]))
                .ToList();

            // Buscar DTOs [FromForm] que contengan propiedades IFormFile
            var formFileDtoParams = new List<ParameterInfo>();
            foreach (var param in parameters)
            {
                if (param.GetCustomAttribute<FromFormAttribute>() != null &&
                    param.ParameterType.IsClass &&
                    TienePropiedadIFormFile(param.ParameterType))
                {
                    formFileDtoParams.Add(param);
                }
            }

            if (!TieneFormFiles(formFileParams, formFileDtoParams)) return;

            // Remover parámetros IFormFile y DTOs de la lista de parámetros
            if (operation.Parameters != null)
            {
                var allFormParams = formFileParams.Concat(formFileDtoParams).ToList();
                var allFormParamNames = allFormParams.Select(fp => fp.Name).ToHashSet();
                var paramsToRemove = operation.Parameters
                    .Where(p => p.Name != null && allFormParamNames.Contains(p.Name))
                    .ToList();
                
                foreach (var param in paramsToRemove)
                {
                    operation.Parameters.Remove(param);
                }
            }

            // Crear RequestBody para multipart/form-data
            var properties = new Dictionary<string, OpenApiSchema>();
            var required = new HashSet<string>();

            // Manejar parámetros IFormFile directos
            foreach (var param in formFileParams)
            {
                var paramName = param.Name ?? "file";
                properties[paramName] = new OpenApiSchema
                {
                    Type = "string",
                    Format = "binary",
                    Description = $"Archivo {paramName}"
                };
                required.Add(paramName);
            }

            // Manejar DTOs que contienen IFormFile
            foreach (var propName in formFileDtoParams
                .SelectMany(param => param.ParameterType.GetProperties()
                    .Where(prop => prop.PropertyType == typeof(IFormFile))
                    .Select(prop => prop.Name)))
            {
                properties[propName] = new OpenApiSchema
                {
                    Type = "string",
                    Format = "binary",
                    Description = $"Archivo {propName}"
                };
                required.Add(propName);
            }

            operation.RequestBody = new OpenApiRequestBody
            {
                Required = true,
                Content = new Dictionary<string, OpenApiMediaType>
                {
                    ["multipart/form-data"] = new OpenApiMediaType
                    {
                        Schema = new OpenApiSchema
                        {
                            Type = "object",
                            Properties = properties,
                            Required = required
                        }
                    }
                }
            };
        }
        catch
        {
            // Ignorar errores en el filtro para no romper Swagger
        }
    }

    private static bool TienePropiedadIFormFile(Type parameterType)
    {
        var properties = parameterType.GetProperties();
        foreach (var prop in properties)
        {
            if (prop.PropertyType == typeof(IFormFile))
                return true;
        }
        return false;
    }

    private static bool TieneFormFiles(List<ParameterInfo> formFileParams, List<ParameterInfo> formFileDtoParams)
    {
        foreach (var _ in formFileParams)
        {
            return true;
        }
        
        foreach (var _ in formFileDtoParams)
        {
            return true;
        }
        
        return false;
    }
}

