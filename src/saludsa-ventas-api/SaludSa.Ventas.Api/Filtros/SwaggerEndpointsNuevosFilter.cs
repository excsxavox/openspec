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

            var rutasAEliminar = swaggerDoc.Paths.Keys
                .Where(ruta => !EsRutaPermitida(ruta))
                .ToList();

            foreach (var ruta in rutasAEliminar)
            {
                swaggerDoc.Paths.Remove(ruta);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error en SwaggerEndpointsNuevosFilter: {ex.Message}");
        }
    }

    private static bool EsRutaPermitida(string ruta)
    {
        return PatronesRutasPermitidas.Any(patron => CoincideConPatron(ruta, patron));
    }

    private static bool CoincideConPatron(string ruta, string patron)
    {
        if (patron.EndsWith('{'))
            return ruta.StartsWith(patron, StringComparison.OrdinalIgnoreCase);

        return string.Equals(ruta, patron, StringComparison.OrdinalIgnoreCase);
    }
}
