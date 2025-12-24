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

        if (!parametrosOriginales.Any())
        {
            return parametrosParaAffinity;
        }

        // Catálogo con múltiples parámetros configurados
        if (config.Parametros != null && config.Parametros.Any())
        {
            foreach (var param in parametrosOriginales)
            {
                var parametroConfig = config.Parametros
                    .FirstOrDefault(p => p.EnviarComo == param.Key);

                if (parametroConfig != null)
                {
                    parametrosParaAffinity[param.Key] = param.Value;
                }
                else
                {
                    var indiceParametro = int.TryParse(param.Key.Replace("param", ""), out var idx) ? idx - 1 : -1;

                    if (indiceParametro >= 0 && indiceParametro < config.Parametros.Count)
                    {
                        var paramConfig = config.Parametros[indiceParametro];
                        parametrosParaAffinity[paramConfig.EnviarComo] = param.Value;
                    }
                    else
                    {
                        parametrosParaAffinity[param.Key] = param.Value;
                    }
                }
            }

            return parametrosParaAffinity;
        }

        // Catálogo con 1 parámetro (backward compatibility)
        foreach (var param in parametrosOriginales)
        {
            if (param.Key == "id" && !string.IsNullOrEmpty(config.EnviarComo))
            {
                parametrosParaAffinity[config.EnviarComo] = param.Value;
            }
            else
            {
                parametrosParaAffinity[param.Key] = param.Value;
            }
        }

        return parametrosParaAffinity;
    }
}

