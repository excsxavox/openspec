using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;

namespace SaludSa.Catalogos.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de transformación de parámetros
/// </summary>
public class TransformadorParametrosServicio : ITransformadorParametrosServicio
{
    public Dictionary<string, string> Transformar(
        Dictionary<string, string> parametrosOriginales,
        CatalogoConfig config)
    {
        var parametrosParaAffinity = new Dictionary<string, string>();

        if (parametrosOriginales.Count == 0)
        {
            return parametrosParaAffinity;
        }

        // Catálogo con múltiples parámetros configurados
        if (config.Parametros != null && config.Parametros.Count > 0)
        {
            return TransformarParametrosMultiples(parametrosOriginales, config, parametrosParaAffinity);
        }

        // Catálogo con 1 parámetro (backward compatibility)
        return TransformarParametroUnico(parametrosOriginales, config, parametrosParaAffinity);
    }

    private static Dictionary<string, string> TransformarParametrosMultiples(
        Dictionary<string, string> parametrosOriginales,
        CatalogoConfig config,
        Dictionary<string, string> parametrosParaAffinity)
    {
        foreach (var param in parametrosOriginales)
        {
            var parametroConfig = config.Parametros!
                .FirstOrDefault(p => p.EnviarComo == param.Key);

            if (parametroConfig != null)
            {
                parametrosParaAffinity[param.Key] = param.Value;
            }
            else
            {
                AgregarParametroPorIndiceOPorClave(param, config, parametrosParaAffinity);
            }
        }

        return parametrosParaAffinity;
    }

    private static void AgregarParametroPorIndiceOPorClave(
        KeyValuePair<string, string> param,
        CatalogoConfig config,
        Dictionary<string, string> parametrosParaAffinity)
    {
        var indiceParametro = int.TryParse(param.Key.Replace("param", ""), out var idx) ? idx - 1 : -1;

        if (indiceParametro >= 0 && indiceParametro < config.Parametros!.Count)
        {
            var paramConfig = config.Parametros[indiceParametro];
            parametrosParaAffinity[paramConfig.EnviarComo] = param.Value;
        }
        else
        {
            parametrosParaAffinity[param.Key] = param.Value;
        }
    }

    private static Dictionary<string, string> TransformarParametroUnico(
        Dictionary<string, string> parametrosOriginales,
        CatalogoConfig config,
        Dictionary<string, string> parametrosParaAffinity)
    {
        foreach (var param in parametrosOriginales)
        {
            if (string.IsNullOrEmpty(config.EnviarComo))
            {
                parametrosParaAffinity[param.Key] = param.Value;
                continue;
            }

            AgregarParametroUnico(param, config, parametrosParaAffinity);
        }

        return parametrosParaAffinity;
    }

    private static void AgregarParametroUnico(
        KeyValuePair<string, string> param,
        CatalogoConfig config,
        Dictionary<string, string> parametrosParaAffinity)
    {
        // Si el parámetro viene con el nombre exacto que Affinity espera, usarlo directamente
        if (!string.IsNullOrEmpty(config.EnviarComo) && param.Key.Equals(config.EnviarComo, StringComparison.OrdinalIgnoreCase))
        {
            parametrosParaAffinity[config.EnviarComo] = param.Value ?? string.Empty;
            return;
        }

        // Si viene como "id" genérico, mapearlo al nombre que Affinity espera
        if (!string.IsNullOrEmpty(config.EnviarComo) && param.Key.Equals("id", StringComparison.OrdinalIgnoreCase))
        {
            parametrosParaAffinity[config.EnviarComo] = param.Value ?? string.Empty;
            return;
        }

        // Generar nombre descriptivo dinámicamente basado en UsarDataDe y EnviarComo
        if (!string.IsNullOrEmpty(config.UsarDataDe) && !string.IsNullOrEmpty(config.EnviarComo))
        {
            var nombreDescriptivoEsperado = GenerarNombreDescriptivo(config.UsarDataDe, config.EnviarComo);
            
            // Si el parámetro coincide con el nombre descriptivo generado, mapearlo
            if (param.Key.Equals(nombreDescriptivoEsperado, StringComparison.OrdinalIgnoreCase))
            {
                parametrosParaAffinity[config.EnviarComo] = param.Value ?? string.Empty;
                return;
            }
        }

        // Si no coincide con ninguna regla, pasarlo tal cual (puede ser un parámetro adicional válido)
        parametrosParaAffinity[param.Key] = param.Value;
    }

    /// <summary>
    /// Genera un nombre descriptivo dinámicamente basado en el catálogo origen y el parámetro de Affinity
    /// Ejemplos:
    /// - UsarDataDe: "provincias", EnviarComo: "id" -> "idProvincia"
    /// - UsarDataDe: "empresas", EnviarComo: "sponsor_id" -> "idSponsor"
    /// - UsarDataDe: "empresas", EnviarComo: "company_id" -> "idSponsor" (para zonificación)
    /// </summary>
    private static string GenerarNombreDescriptivo(string usarDataDe, string enviarComo)
    {
        // Si EnviarComo contiene información específica (como "sponsor_id" o "company_id"), usarla
        if (enviarComo.Contains("sponsor", StringComparison.OrdinalIgnoreCase))
        {
            return "idSponsor";
        }
        
        // Para zonificación, aunque Affinity espera company_id, el usuario usa idSponsor
        if (enviarComo.Contains("company", StringComparison.OrdinalIgnoreCase))
        {
            // Si es para empresas y el catálogo es zonificación, usar idSponsor
            if (usarDataDe == "empresas")
            {
                return "idSponsor";
            }
            return "idEmpresa";
        }

        // Generar nombre descriptivo basado en UsarDataDe
        // Convertir a singular y capitalizar primera letra
        var nombreSingular = ConvertirASingular(usarDataDe);
        var nombreCapitalizado = CapitalizarPrimeraLetra(nombreSingular);
        
        return $"id{nombreCapitalizado}";
    }

    /// <summary>
    /// Convierte un nombre plural a singular de forma básica
    /// </summary>
    private static string ConvertirASingular(string plural)
    {
        if (string.IsNullOrEmpty(plural))
            return plural;

        plural = plural.ToLowerInvariant();

        // Reglas básicas de conversión
        if (plural.Length > 2 && plural.EndsWith("es", StringComparison.Ordinal))
        {
            // provincias -> provincia, empresas -> empresa
            return plural.Substring(0, plural.Length - 2);
        }
        
        if (plural.Length > 1 && plural.EndsWith('s'))
        {
            // generos -> genero
            return plural.Substring(0, plural.Length - 1);
        }

        return plural;
    }

    /// <summary>
    /// Capitaliza la primera letra de una cadena
    /// </summary>
    private static string CapitalizarPrimeraLetra(string texto)
    {
        if (string.IsNullOrEmpty(texto))
            return texto;

        if (texto.Length == 1)
            return texto.ToUpperInvariant();

        return char.ToUpperInvariant(texto[0]) + texto.Substring(1);
    }
}