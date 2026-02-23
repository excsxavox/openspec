namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para el caso de uso de obtener la plantilla Excel de carga masiva de usuarios
/// </summary>
public interface IObtenerPlantillaUsuarioCasoDeUso
{
    /// <summary>
    /// Genera la plantilla Excel de usuarios usando datos dinámicos
    /// </summary>
    /// <param name="idCompania">ID de la compañía para filtrar datos</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Array de bytes con el contenido del archivo Excel</returns>
    Task<byte[]> EjecutarAsync(Guid idCompania, CancellationToken cancellationToken = default);
}
