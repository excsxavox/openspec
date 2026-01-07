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
            var formFileDtoParams = parameters
                .Where(p => p.GetCustomAttribute<FromFormAttribute>() != null &&
                           p.ParameterType.IsClass &&
                           p.ParameterType.GetProperties().Any(prop => prop.PropertyType == typeof(IFormFile)))
                .ToList();

            if (!formFileParams.Any() && !formFileDtoParams.Any()) return;

            // Remover parámetros IFormFile y DTOs de la lista de parámetros
            if (operation.Parameters != null)
            {
                var allFormParams = formFileParams.Concat(formFileDtoParams).ToList();
                var paramsToRemove = operation.Parameters
                    .Where(p => allFormParams.Any(fp => fp.Name == p.Name))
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
            foreach (var param in formFileDtoParams)
            {
                var dtoType = param.ParameterType;
                var formFileProps = dtoType.GetProperties()
                    .Where(prop => prop.PropertyType == typeof(IFormFile))
                    .ToList();

                foreach (var prop in formFileProps)
                {
                    var propName = prop.Name;
                    properties[propName] = new OpenApiSchema
                    {
                        Type = "string",
                        Format = "binary",
                        Description = $"Archivo {propName}"
                    };
                    required.Add(propName);
                }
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
}

