namespace SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;

/// <summary>
/// Servicio para obtener el ID de trace y la ruta actual de la solicitud HTTP
/// </summary>
public interface IProveedorIdTrace
{
    /// <summary>
    /// Obtiene el ID de trace de la solicitud HTTP actual
    /// </summary>
    string ObtenerIdTrace();

    /// <summary>
    /// Obtiene la ruta actual de la solicitud HTTP
    /// </summary>
    string ObtenerRutaActual();
}

