using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;

namespace SaludSa.Catalogos.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de construcción de claves de cache
/// </summary>
public class ConstruccionClaveCacheServicio : IConstruccionClaveCacheServicio
{
    public string Construir(string tipoCatalogo, Dictionary<string, string> parametros)
    {
        if (parametros.Count == 0)
        {
            return $"affinity:catalogos:{tipoCatalogo}";
        }

        var paramsOrdenados = string.Join("&",
            parametros.OrderBy(p => p.Key)
                      .Select(p => $"{p.Key}={p.Value}"));

        return $"affinity:catalogos:{tipoCatalogo}:{paramsOrdenados}";
    }
}

