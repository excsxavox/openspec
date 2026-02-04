using System.Text.RegularExpressions;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Validaciones;

/// <summary>
/// Valida que no se ingresen caracteres especiales en Nombres, Apellidos, Identificación (PAS) y Código de usuario.
/// Nombres y Apellidos: solo letras (incl. tildes y ñ), espacios, guión y apóstrofe.
/// Identificación (pasaporte): solo letras y números.
/// Código de usuario: solo letras, números, guión bajo y guión.
/// </summary>
public partial class ValidacionCaracteresEspecialesHandler : ValidacionHandlerBase
{
    /// <summary>Letras (Unicode), espacios, guión, apóstrofe. Sin números ni símbolos.</summary>
    [GeneratedRegex(@"^[\p{L}\s\-']+$")]
    private static partial Regex SoloLetrasEspaciosGuionApostrofe();

    /// <summary>Solo letras y números (pasaporte).</summary>
    [GeneratedRegex(@"^[a-zA-Z0-9]+$")]
    private static partial Regex SoloLetrasYNumeros();

    /// <summary>Alfanumérico, guión bajo y guión (código de usuario).</summary>
    [GeneratedRegex(@"^[a-zA-Z0-9_\-]*$")]
    private static partial Regex SoloAlfanumericoGuion();

    protected override void ValidarEspecifico(FilaCargaMasivaDto fila, List<string> errores)
    {
        if (!string.IsNullOrWhiteSpace(fila.Nombres) && !SoloLetrasEspaciosGuionApostrofe().IsMatch(fila.Nombres.Trim()))
        {
            errores.Add($"Fila {fila.NumeroFila}: NOMBRES no debe contener caracteres especiales ni números. Solo letras, espacios, guión (-) y apóstrofe (').");
        }

        if (!string.IsNullOrWhiteSpace(fila.Apellidos) && !SoloLetrasEspaciosGuionApostrofe().IsMatch(fila.Apellidos.Trim()))
        {
            errores.Add($"Fila {fila.NumeroFila}: APELLIDOS no debe contener caracteres especiales ni números. Solo letras, espacios, guión (-) y apóstrofe (').");
        }

        var tipoIdentificacion = fila.TipoIdentificacion?.Trim().ToUpperInvariant() ?? string.Empty;
        var esPasaporte = tipoIdentificacion == "PASAPORTE" || tipoIdentificacion == "PAS";
        if (esPasaporte && !string.IsNullOrWhiteSpace(fila.Identificacion) && !SoloLetrasYNumeros().IsMatch(fila.Identificacion.Trim()))
        {
            errores.Add($"Fila {fila.NumeroFila}: IDENTIFICACIÓN (pasaporte) no debe contener caracteres especiales. Solo letras y números.");
        }

        if (!string.IsNullOrWhiteSpace(fila.CodUsuario) && !SoloAlfanumericoGuion().IsMatch(fila.CodUsuario.Trim()))
        {
            errores.Add($"Fila {fila.NumeroFila}: CÓDIGO DE USUARIO no debe contener caracteres especiales. Solo letras, números, guión (-) y guión bajo (_).");
        }
    }
}
