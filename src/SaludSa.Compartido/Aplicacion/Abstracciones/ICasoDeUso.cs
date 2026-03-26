namespace SaludSa.Compartido.Aplicacion.Abstracciones;

/// <summary>
/// Interfaz base para casos de uso sin retorno
/// </summary>
public interface ICasoDeUso<in TSolicitud>
{
    Task EjecutarAsync(TSolicitud solicitud, CancellationToken cancellationToken = default);
}

/// <summary>
/// Interfaz base para casos de uso con retorno
/// </summary>
public interface ICasoDeUso<in TSolicitud, TRespuesta>
{
    Task<TRespuesta> EjecutarAsync(TSolicitud solicitud, CancellationToken cancellationToken = default);
}
