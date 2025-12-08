namespace SaludSa.Autenticacion.Nucleo.Autenticacion.Aplicacion.Pipeline;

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
    public CallbackHandler EstablecerSiguiente(CallbackHandler siguiente)
    {
        _siguiente = siguiente;
        return siguiente;
    }

    /// <summary>
    /// Maneja la solicitud y opcionalmente pasa al siguiente handler
    /// </summary>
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
    protected abstract Task EjecutarAsync(CallbackContexto contexto, CancellationToken cancellationToken);
}
