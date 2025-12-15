namespace SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Puertos;

/// <summary>
/// Puerto para almacenamiento en caché (Redis)
/// </summary>
public interface ICachePort
{
    Task<T?> ObtenerAsync<T>(string clave, CancellationToken cancellationToken = default);
    Task GuardarAsync<T>(string clave, T valor, TimeSpan? expiracion = null, CancellationToken cancellationToken = default);
    Task<bool> ExisteAsync(string clave, CancellationToken cancellationToken = default);
    Task EliminarAsync(string clave, CancellationToken cancellationToken = default);
}


