namespace SaludSa.Compartido.Aplicacion.Abstracciones;

/// <summary>
/// Interfaz para comandos sin retorno
/// </summary>
public interface IComando<in TComando>
{
    Task EjecutarAsync(TComando comando, CancellationToken cancellationToken = default);
}

/// <summary>
/// Interfaz para comandos con retorno
/// </summary>
public interface IComando<in TComando, TRespuesta>
{
    Task<TRespuesta> EjecutarAsync(TComando comando, CancellationToken cancellationToken = default);
}
