namespace SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Puertos;

/// <summary>
/// Puerto para abstraer el acceso a los parámetros de query string del request HTTP
/// </summary>
public interface IProveedorParametrosQuery
{
    /// <summary>
    /// Obtiene todos los parámetros de query string del request actual
    /// </summary>
    /// <returns>Diccionario con los parámetros (clave, valor)</returns>
    Dictionary<string, string> ObtenerParametros();
}

