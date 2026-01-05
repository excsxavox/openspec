using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Linq;
using System.Reflection;

namespace SaludSa.Ventas.Api.Filtros;

/// <summary>
/// DocumentFilter para manejar IFormFile antes de que Swagger intente leer los parámetros
/// </summary>
public class SwaggerDocumentFilter : IDocumentFilter
{
    public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
    {
        // Este filtro se ejecuta después de que se generan todas las operaciones
        // Por lo tanto, el OperationFilter debería manejar esto mejor
    }
}

