using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Validaciones;

/// <summary>
/// Handler base abstracto para validaciones
/// </summary>
public abstract class ValidacionHandlerBase : IValidacionHandler
{
    private IValidacionHandler? _nextHandler;

    public IValidacionHandler SetNext(IValidacionHandler handler)
    {
        _nextHandler = handler;
        return handler;
    }

    /// <summary>
    /// Ejecuta la validación de este handler y continúa con el siguiente para acumular todos los errores.
    /// No se detiene en el primer error: se ejecutan todos los handlers y se devuelve un único listado de errores por fila.
    /// </summary>
    public virtual ResultadoValidacionFila Validar(FilaCargaMasivaDto fila, List<string> erroresAcumulados)
    {
        var errores = new List<string>(erroresAcumulados);

        // Ejecutar validación específica del handler (siempre se ejecuta para acumular errores)
        ValidarEspecifico(fila, errores);

        // Pasar al siguiente handler si existe (no retornar aquí: acumular todos los errores)
        if (_nextHandler != null)
        {
            return _nextHandler.Validar(fila, errores);
        }

        // Último handler: devolver resultado con todos los errores acumulados
        return new ResultadoValidacionFila(fila.NumeroFila, errores.Count == 0, errores);
    }

    /// <summary>
    /// Método abstracto que cada handler debe implementar
    /// </summary>
    protected abstract void ValidarEspecifico(FilaCargaMasivaDto fila, List<string> errores);
}
