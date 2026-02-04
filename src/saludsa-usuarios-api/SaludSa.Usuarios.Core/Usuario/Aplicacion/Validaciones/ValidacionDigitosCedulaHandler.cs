using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Validaciones;

/// <summary>
/// Valida el número de dígitos de la identificación según el tipo: cédula (10 dígitos) y RUC (13 dígitos).
/// </summary>
public class ValidacionDigitosCedulaHandler : ValidacionHandlerBase
{
    private const int DigitosCedulaEcuador = 10;
    private const int DigitosRucEcuador = 13;

    protected override void ValidarEspecifico(FilaCargaMasivaDto fila, List<string> errores)
    {
        if (string.IsNullOrWhiteSpace(fila.Identificacion))
            return; // Ya se validó en el handler anterior

        var tipoNormalizado = fila.TipoIdentificacion?.Trim().ToUpperInvariant() ?? string.Empty;
        var esCedula = tipoNormalizado == "CEDULA" || tipoNormalizado == "CÉDULA" || tipoNormalizado == "CED";
        var esRuc = tipoNormalizado == "RUC";

        // Cédula y RUC deben contener solo números
        if ((esCedula || esRuc) && !fila.Identificacion.All(char.IsDigit))
        {
            errores.Add($"Fila {fila.NumeroFila}: La IDENTIFICACIÓN debe contener solo números para {(esCedula ? "CÉDULA" : "RUC")}.");
            return;
        }

        if (esCedula && fila.Identificacion.Length != DigitosCedulaEcuador)
        {
            errores.Add($"Fila {fila.NumeroFila}: La CÉDULA debe tener {DigitosCedulaEcuador} dígitos. Valor actual: {fila.Identificacion.Length}");
            return;
        }

        if (esRuc && fila.Identificacion.Length != DigitosRucEcuador)
        {
            errores.Add($"Fila {fila.NumeroFila}: El RUC debe tener {DigitosRucEcuador} dígitos. Valor actual: {fila.Identificacion.Length}");
        }
    }
}
