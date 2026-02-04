using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Validaciones;

/// <summary>
/// Interface para handlers de validación (Chain of Responsibility)
/// </summary>
public interface IValidacionHandler
{
    /// <summary>
    /// Establece el siguiente handler en la cadena
    /// </summary>
    IValidacionHandler SetNext(IValidacionHandler handler);

    /// <summary>
    /// Valida la fila y pasa al siguiente handler si es válida
    /// </summary>
    ResultadoValidacionFila Validar(FilaCargaMasivaDto fila, List<string> erroresAcumulados);
}
