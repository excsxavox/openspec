using System.Text.RegularExpressions;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;

namespace SaludSa.Autenticacion.Infraestructura.Servicios;

/// <summary>
/// Servicio para validar formato de correo electrónico
/// </summary>
public class ValidadorCorreoServicio : IValidadorCorreoServicio
{
    private static readonly Regex RegexCorreo = new(
        @"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase,
        TimeSpan.FromMilliseconds(250));

    /// <summary>
    /// Valida el formato de un correo electrónico usando expresión regular
    /// </summary>
    /// <param name="correo">Correo electrónico a validar</param>
    /// <returns>True si el formato es válido, False en caso contrario</returns>
    public bool ValidarFormato(string correo)
    {
        if (string.IsNullOrWhiteSpace(correo))
            return false;

        if (correo.Length > 254) // RFC 5321
            return false;

        try
        {
            return RegexCorreo.IsMatch(correo);
        }
        catch (RegexMatchTimeoutException)
        {
            return false;
        }
    }
}
