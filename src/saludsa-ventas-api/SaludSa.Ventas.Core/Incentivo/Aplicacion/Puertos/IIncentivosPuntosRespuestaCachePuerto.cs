namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

/// <summary>
/// Puerto de salida para almacenar y recuperar respuestas serializadas de consultas de incentivos por puntos (p. ej. Redis).
/// </summary>
public interface IIncentivosPuntosRespuestaCachePuerto
{
    /// <summary>
    /// Obtiene el JSON almacenado para la clave, o <see langword="null"/> si no existe o no aplica.
    /// </summary>
    Task<string?> ObtenerCadenaAsync(string clave, CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda el JSON con tiempo de vida; implementaciones nulas pueden no hacer nada.
    /// </summary>
    Task GuardarCadenaAsync(
        string clave,
        string valorJson,
        TimeSpan tiempoDeVida,
        CancellationToken cancellationToken = default);
}
