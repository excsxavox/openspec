using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Validaciones;

/// <summary>
/// Valida duplicados de email dentro del archivo Excel (solo email; la cédula no se considera para duplicados).
/// </summary>
public class ValidacionDuplicadosHandler : ValidacionHandlerBase
{
    private readonly Dictionary<string, List<int>> _emailsPorFila;

    /// <summary>
    /// Crea el handler con el mapa de emails por fila para detectar emails repetidos.
    /// </summary>
    public ValidacionDuplicadosHandler(Dictionary<string, List<int>> emailsPorFila)
    {
        _emailsPorFila = emailsPorFila ?? throw new ArgumentNullException(nameof(emailsPorFila));
    }

    protected override void ValidarEspecifico(FilaCargaMasivaDto fila, List<string> errores)
    {
        if (string.IsNullOrWhiteSpace(fila.Email))
        {
            return;
        }

        var emailNormalizado = fila.Email.Trim().ToLowerInvariant();
        if (_emailsPorFila.TryGetValue(emailNormalizado, out var filasConEmail) && filasConEmail.Count > 1)
        {
            var otrasFilas = filasConEmail.Where(f => f != fila.NumeroFila).ToList();
            errores.Add($"Fila {fila.NumeroFila}: El EMAIL '{fila.Email}' está duplicado en las filas: {string.Join(", ", otrasFilas)}");
        }
    }
}
