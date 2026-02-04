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

    public virtual ResultadoValidacionFila Validar(FilaCargaMasivaDto fila, List<string> erroresAcumulados)
    {
        var errores = new List<string>(erroresAcumulados);

        // Ejecutar validación específica del handler
        ValidarEspecifico(fila, errores);

        // Si hay errores, retornar inmediatamente
        if (errores.Count > erroresAcumulados.Count)
        {
            return new ResultadoValidacionFila(fila.NumeroFila, false, errores);
        }

        // Pasar al siguiente handler si existe
        if (_nextHandler != null)
        {
            return _nextHandler.Validar(fila, errores);
        }

        // Si no hay más handlers y no hay errores, la fila es válida
        return new ResultadoValidacionFila(fila.NumeroFila, true, errores);
    }

    /// <summary>
    /// Método abstracto que cada handler debe implementar
    /// </summary>
    protected abstract void ValidarEspecifico(FilaCargaMasivaDto fila, List<string> errores);
}
