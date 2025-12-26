namespace SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;

/// <summary>
/// Servicio para obtener los parámetros de query string de la solicitud HTTP
/// </summary>
public interface IProveedorParametrosQuery
{
    /// <summary>
    /// Obtiene los parámetros de query string de la solicitud HTTP actual
    /// </summary>
    Dictionary<string, string> ObtenerParametros();
}

