namespace SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Puertos;

/// <summary>
/// Puerto para obtener el identificador de trace y ruta de la petición actual
/// </summary>
public interface IProveedorIdTrace
{
    /// <summary>
    /// Obtiene el identificador de trace actual
    /// </summary>
    string ObtenerIdTrace();

    /// <summary>
    /// Obtiene la ruta del request actual (para logging)
    /// </summary>
    string ObtenerRutaActual();
}

