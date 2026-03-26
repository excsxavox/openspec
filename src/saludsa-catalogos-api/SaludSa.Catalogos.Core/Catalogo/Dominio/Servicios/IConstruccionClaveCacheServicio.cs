namespace SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;

/// <summary>
/// Servicio para construir claves de Redis
/// </summary>
public interface IConstruccionClaveCacheServicio
{
    string Construir(string tipoCatalogo, Dictionary<string, string> parametros);
}

