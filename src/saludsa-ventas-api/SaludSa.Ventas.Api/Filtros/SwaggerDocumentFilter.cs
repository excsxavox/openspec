using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Linq;
using System.Reflection;

namespace SaludSa.Ventas.Api.Filtros;

/// <summary>
/// DocumentFilter para manejar errores en la generación de Swagger sin fallar
/// </summary>
public class SwaggerDocumentFilter : IDocumentFilter
{
    public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
    {
        try
        {
            // Limpiar esquemas problemáticos que puedan causar errores
            if (swaggerDoc.Components?.Schemas != null)
            {
                var schemasToRemove = new List<string>();
                
                foreach (var schema in swaggerDoc.Components.Schemas)
                {
                    try
                    {
                        // Validar que el esquema tenga al menos una propiedad o tipo válido
                        if (schema.Value.Properties == null && 
                            schema.Value.Type == null && 
                            schema.Value.Reference == null)
                        {
                            schemasToRemove.Add(schema.Key);
                        }
                    }
                    catch
                    {
                        // Si hay un error al procesar un esquema, marcarlo para remover
                        schemasToRemove.Add(schema.Key);
                    }
                }
                
                // Remover esquemas problemáticos
                foreach (var key in schemasToRemove)
                {
                    swaggerDoc.Components.Schemas.Remove(key);
                }
            }
        }
        catch (Exception ex)
        {
            // Log del error pero no fallar - esto permite que Swagger continúe
            System.Diagnostics.Debug.WriteLine($"Error en SwaggerDocumentFilter: {ex.Message}");
        }
    }
}

