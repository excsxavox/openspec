using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Infraestructura.Servicios;

/// <summary>
/// Contrato para mapear filas de carga masiva a solicitudes de creación de usuario.
/// </summary>
public interface IBulkLoadMapperService
{
    /// <summary>
    /// Mapea una fila del Excel a CrearUsuarioSolicitud.
    /// </summary>
    /// <param name="fila">Fila del Excel con datos del usuario.</param>
    /// <param name="idCompania">ID de la compañía a la que pertenece el usuario.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>CrearUsuarioSolicitud si el mapeo fue exitoso, null en caso contrario.</returns>
    Task<CrearUsuarioSolicitud?> MapearFilaAUsuarioAsync(
        FilaCargaMasivaDto fila,
        Guid idCompania,
        CancellationToken cancellationToken = default);
}
