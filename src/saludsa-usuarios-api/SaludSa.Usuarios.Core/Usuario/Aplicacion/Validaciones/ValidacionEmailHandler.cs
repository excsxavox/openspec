using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Validaciones;

/// <summary>
/// Valida el formato del email
/// </summary>
public class ValidacionEmailHandler : ValidacionHandlerBase
{
    protected override void ValidarEspecifico(FilaCargaMasivaDto fila, List<string> errores)
    {
        if (string.IsNullOrWhiteSpace(fila.Email))
            return; // Ya se validó en el handler anterior

        try
        {
            var email = new System.Net.Mail.MailAddress(fila.Email);
            if (email.Address != fila.Email)
            {
                errores.Add($"Fila {fila.NumeroFila}: El formato del EMAIL no es válido: {fila.Email}");
            }
        }
        catch
        {
            errores.Add($"Fila {fila.NumeroFila}: El formato del EMAIL no es válido: {fila.Email}");
        }
    }
}
