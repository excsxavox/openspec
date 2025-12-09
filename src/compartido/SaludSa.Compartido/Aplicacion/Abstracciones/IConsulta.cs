namespace SaludSa.Compartido.Aplicacion.Abstracciones;

/// <summary>
/// Interfaz para consultas sin parámetros
/// </summary>
public interface IConsulta<TRespuesta>
{
    Task<TRespuesta> EjecutarAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Interfaz para consultas con parámetros
/// </summary>
public interface IConsulta<in TParametros, TRespuesta>
{
    Task<TRespuesta> EjecutarAsync(TParametros parametros, CancellationToken cancellationToken = default);
}
