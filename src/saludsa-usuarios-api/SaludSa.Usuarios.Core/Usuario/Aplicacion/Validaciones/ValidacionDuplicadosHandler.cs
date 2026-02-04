using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Validaciones;

/// <summary>
/// Valida duplicados de email y cédula dentro del archivo Excel
/// </summary>
public class ValidacionDuplicadosHandler : ValidacionHandlerBase
{
    private readonly Dictionary<string, List<int>> _emailsPorFila;
    private readonly Dictionary<string, List<int>> _cedulasPorFila;

    public ValidacionDuplicadosHandler(
        Dictionary<string, List<int>> emailsPorFila,
        Dictionary<string, List<int>> cedulasPorFila)
    {
        _emailsPorFila = emailsPorFila ?? throw new ArgumentNullException(nameof(emailsPorFila));
        _cedulasPorFila = cedulasPorFila ?? throw new ArgumentNullException(nameof(cedulasPorFila));
    }

    protected override void ValidarEspecifico(FilaCargaMasivaDto fila, List<string> errores)
    {
        // Validar email duplicado
        if (!string.IsNullOrWhiteSpace(fila.Email))
        {
            var emailNormalizado = fila.Email.Trim().ToLowerInvariant();
            if (_emailsPorFila.TryGetValue(emailNormalizado, out var filasConEmail) && filasConEmail.Count > 1)
            {
                var otrasFilas = filasConEmail.Where(f => f != fila.NumeroFila).ToList();
                errores.Add($"Fila {fila.NumeroFila}: El EMAIL '{fila.Email}' está duplicado en las filas: {string.Join(", ", otrasFilas)}");
            }
        }

        // Validar cédula duplicada
        if (!string.IsNullOrWhiteSpace(fila.Identificacion))
        {
            var identificacionNormalizada = fila.Identificacion.Trim();
            if (_cedulasPorFila.TryGetValue(identificacionNormalizada, out var filasConCedula) && filasConCedula.Count > 1)
            {
                var otrasFilas = filasConCedula.Where(f => f != fila.NumeroFila).ToList();
                errores.Add($"Fila {fila.NumeroFila}: La IDENTIFICACIÓN '{fila.Identificacion}' está duplicada en las filas: {string.Join(", ", otrasFilas)}");
            }
        }
    }
}
