using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace SaludSa.Ventas.Api.Filtros;

/// <summary>
/// Filtro para mostrar solo los endpoints nuevos (orquestados) en Swagger
/// </summary>
public class SwaggerEndpointsNuevosFilter : IDocumentFilter
{
    /// <summary>
    /// Lista de patrones de rutas permitidas (solo endpoints nuevos marcados con 🆕 NUEVO)
    /// </summary>
    private static readonly HashSet<string> PatronesRutasPermitidas = new()
    {
        // Ventas Orquestadas - POST, GET /api/ventas/v1/ventas
        "/api/ventas/v1/ventas",
        // Ventas Orquestadas - PUT /api/ventas/v1/ventas/{idVenta}
        "/api/ventas/v1/ventas/{",
        
        // Personas Orquestadas - POST, GET /api/ventas/v1/personas
        "/api/ventas/v1/personas",
        // Personas Orquestadas - PUT /api/ventas/v1/personas/{idPersona}
        "/api/ventas/v1/personas/{"
    };

    public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
    {
        try
        {
            if (swaggerDoc.Paths == null) return;

            // Obtener todas las rutas que deben ser eliminadas
            var rutasAEliminar = new List<string>();
            
            foreach (var path in swaggerDoc.Paths)
            {
                var ruta = path.Key;
                bool esRutaPermitida = false;

                // Verificar si la ruta coincide con algún patrón permitido
                foreach (var patron in PatronesRutasPermitidas)
                {
                    // Si el patrón termina en "{", verificar que la ruta comience con ese patrón
                    if (patron.EndsWith("{"))
                    {
                        if (ruta.StartsWith(patron, StringComparison.OrdinalIgnoreCase))
                        {
                            esRutaPermitida = true;
                            break;
                        }
                    }
                    // Si el patrón es exacto, verificar coincidencia exacta
                    else if (string.Equals(ruta, patron, StringComparison.OrdinalIgnoreCase))
                    {
                        esRutaPermitida = true;
                        break;
                    }
                }

                // Si la ruta no está permitida, marcarla para eliminación
                if (!esRutaPermitida)
                {
                    rutasAEliminar.Add(ruta);
                }
            }

            // Eliminar rutas no permitidas
            foreach (var ruta in rutasAEliminar)
            {
                swaggerDoc.Paths.Remove(ruta);
            }
        }
        catch (Exception ex)
        {
            // Log del error pero no fallar - esto permite que Swagger continúe
            System.Diagnostics.Debug.WriteLine($"Error en SwaggerEndpointsNuevosFilter: {ex.Message}");
        }
    }
}
