namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para persistir <c>NombreCarpetaBlob</c> en <c>CompaniaNegocios</c> cuando ya existe carpeta en Blob.
/// </summary>
public interface IActualizarNombreCarpetaBlobCompaniaNegocioCasoDeUso
{
    /// <summary>
    /// Si el negocio existe, está activo y <c>NombreCarpetaBlob</c> sigue vacío, lo actualiza. Si ya tenía valor, no modifica (idempotente).
    /// </summary>
    /// <param name="idTenant">IdTenant de <c>CompaniaNegocio</c> (mismo criterio que en token/venta).</param>
    /// <param name="nombreCarpetaBlob">Nombre de carpeta raíz a persistir (sanitizado).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns><c>Exito</c> y <c>Mensaje</c> de error si aplica.</returns>
    Task<(bool Exito, string? Mensaje)> EjecutarAsync(
        Guid idTenant,
        string nombreCarpetaBlob,
        CancellationToken cancellationToken = default);
}
