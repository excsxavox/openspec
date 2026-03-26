namespace SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline;

/// <summary>
/// Clase base abstracta para implementar el patrón Chain of Responsibility
/// en el flujo de callback OAuth
/// </summary>
public abstract class CallbackHandler
{
    private CallbackHandler? _siguiente;

    /// <summary>
    /// Establece el siguiente handler en la cadena
    /// </summary>
    /// <param name="siguiente">Handler siguiente en la cadena</param>
    /// <returns>El handler siguiente para permitir encadenamiento</returns>
    public CallbackHandler EstablecerSiguiente(CallbackHandler siguiente)
    {
        _siguiente = siguiente;
        return siguiente;
    }

    /// <summary>
    /// Maneja la solicitud y opcionalmente pasa al siguiente handler
    /// </summary>
    /// <param name="contexto">Contexto compartido con información del callback OAuth</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    public async Task ManejarAsync(CallbackContexto contexto, CancellationToken cancellationToken = default)
    {
        await EjecutarAsync(contexto, cancellationToken);

        if (_siguiente != null)
        {
            await _siguiente.ManejarAsync(contexto, cancellationToken);
        }
    }

    /// <summary>
    /// Método abstracto que cada handler concreto debe implementar
    /// </summary>
    /// <param name="contexto">Contexto compartido con información del callback OAuth</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    protected abstract Task EjecutarAsync(CallbackContexto contexto, CancellationToken cancellationToken);
}
