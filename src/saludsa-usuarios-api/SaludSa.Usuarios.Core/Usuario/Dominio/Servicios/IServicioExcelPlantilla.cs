namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;

/// <summary>
/// Servicio para generar plantillas Excel desde configuración JSON
/// </summary>
public interface IServicioExcelPlantilla
{
    /// <summary>
    /// Genera un archivo Excel a partir de una configuración JSON
    /// </summary>
    /// <param name="jsonConfig">Configuración en formato JSON</param>
    /// <returns>Array de bytes con el contenido del archivo Excel</returns>
    byte[] GenerarExcelDesdeJson(string jsonConfig);
}

