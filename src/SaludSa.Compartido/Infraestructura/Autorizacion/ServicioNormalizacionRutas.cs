using System.Text.RegularExpressions;
using SaludSa.Compartido.Aplicacion.Abstracciones;

namespace SaludSa.Compartido.Infraestructura.Autorizacion;

/// <summary>
/// Implementación del servicio de normalización de rutas API
/// </summary>
public partial class ServicioNormalizacionRutas : IServicioNormalizacionRutas
{
    // Patrón para detectar GUIDs en la ruta
    [GeneratedRegex(
        @"[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}",
        RegexOptions.IgnoreCase,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex GuidPattern();

    // Patrón para detectar números enteros en la ruta
    [GeneratedRegex(
        @"\b\d+\b",
        RegexOptions.None,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex IntegerPattern();

    /// <summary>
    /// Normaliza una ruta API removiendo parámetros y convirtiéndolos a patrones
    /// </summary>
    public string NormalizarRuta(string ruta, string metodoHttp)
    {
        if (string.IsNullOrWhiteSpace(ruta))
        {
            return ruta ?? string.Empty;
        }

        // 1. Remover query strings
        var rutaSinQuery = ruta.Split('?')[0];

        // 2. Convertir a lowercase para comparación consistente
        rutaSinQuery = rutaSinQuery.ToLowerInvariant().Trim();

        // 3. Remover trailing slash (excepto si es la raíz)
        if (rutaSinQuery.Length > 1 && rutaSinQuery.EndsWith('/'))
        {
            rutaSinQuery = rutaSinQuery.TrimEnd('/');
        }

        // 4. Normalizar parámetros existentes en la ruta ({idPerfil}, {idUsuario}, etc. -> {id})
        // Esto maneja rutas que ya están normalizadas en la base de datos
        rutaSinQuery = System.Text.RegularExpressions.Regex.Replace(
            rutaSinQuery,
            @"\{[a-zA-Z]+\}",
            "{id}",
            System.Text.RegularExpressions.RegexOptions.None,
            TimeSpan.FromMilliseconds(1000));

        // 5. Reemplazar GUIDs con {id}
        rutaSinQuery = GuidPattern().Replace(rutaSinQuery, "{id}");

        // 5b. Reemplazar "undefined" y "null" (errores comunes del frontend) con {id}
        // para que el permiso coincida; el controller devolverá 400 al parsear el ID
        rutaSinQuery = System.Text.RegularExpressions.Regex.Replace(
            rutaSinQuery,
            @"/(undefined|null)(?=/|$)",
            "/{id}",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase,
            TimeSpan.FromMilliseconds(1000));

        // 6. Reemplazar números enteros con {id} (solo si no es parte de una versión como v1, v2, etc.)
        // Evitar reemplazar versiones como "v1", "v2", etc.
        rutaSinQuery = IntegerPattern().Replace(rutaSinQuery, match =>
        {
            var valor = match.Value;
            var indice = match.Index;
            var rutaCompleta = rutaSinQuery;

            // Verificar si está precedido por 'v' (versión) o es parte de un número más grande
            if (indice > 0 && rutaCompleta[indice - 1] == 'v')
            {
                return valor; // Mantener versiones como v1, v2
            }

            // Verificar si está en una posición donde podría ser un ID
            // (después de un slash y antes de otro slash o fin de cadena)
            var antes = indice > 0 ? rutaCompleta[indice - 1] : ' ';
            var despues = indice + valor.Length < rutaCompleta.Length 
                ? rutaCompleta[indice + valor.Length] 
                : ' ';

            if (antes == '/' && (despues == '/' || despues == ' '))
            {
                return "{id}";
            }

            return valor;
        });
        
        return rutaSinQuery;
    }
}
