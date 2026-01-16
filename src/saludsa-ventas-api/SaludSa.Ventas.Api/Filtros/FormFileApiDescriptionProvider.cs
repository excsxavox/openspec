using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.Controllers;
using System.Linq;
using System.Reflection;

namespace SaludSa.Ventas.Api.Filtros;

/// <summary>
/// Provider para modificar la descripción de API antes de que Swagger la procese
/// </summary>
public class FormFileApiDescriptionProvider : IApiDescriptionProvider
{
    public int Order => -1000; // Ejecutar antes que otros providers

    public void OnProvidersExecuting(ApiDescriptionProviderContext context)
    {
        foreach (var apiDescription in context.Results)
        {
            var actionDescriptor = apiDescription.ActionDescriptor as ControllerActionDescriptor;
            if (actionDescriptor == null) continue;

            var methodInfo = actionDescriptor.MethodInfo;
            if (methodInfo == null) continue;

            var parameters = methodInfo.GetParameters();
            var formFileParams = parameters
                .Where(p => p.ParameterType == typeof(IFormFile) || p.ParameterType == typeof(IFormFile[]))
                .ToList();

            if (formFileParams.Count > 0)
            {
                // Remover parámetros IFormFile de la descripción
                var formFileParamNames = formFileParams.Select(fp => fp.Name).ToHashSet();
                var paramsToRemove = apiDescription.ParameterDescriptions
                    .Where(p => formFileParamNames.Contains(p.Name))
                    .ToList();

                foreach (var param in paramsToRemove)
                {
                    apiDescription.ParameterDescriptions.Remove(param);
                }
            }
        }
    }

    public void OnProvidersExecuted(ApiDescriptionProviderContext context)
    {
        // No hacer nada después
    }
}

