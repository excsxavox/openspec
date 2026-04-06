using System.Reflection;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Contratos;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;

namespace SaludSa.Autenticacion.Core.PruebasUnitarias.Autenticacion.Aplicacion.Pipeline;

/// <summary>
/// Utilidades compartidas para pruebas del pipeline de callback OAuth.
/// </summary>
public static class CallbackPipelinePruebaAyudante
{
    /// <summary>
    /// Crea un <see cref="CallbackContexto"/> mínimo con lista de errores mutable.
    /// </summary>
    public static CallbackContexto CrearContexto(string codigo = "codigo-oauth", string state = "state-prueba")
    {
        return new CallbackContexto
        {
            Solicitud = new DevolucionLlamadaSolicitud(codigo, state),
            Errores = new List<string>()
        };
    }

    /// <summary>
    /// Crea una sesión OAuth de prueba (interna si <paramref name="tipo"/> es 1).
    /// </summary>
    public static SesionOAuth CrearSesionOAuth(
        string correo,
        int tipo = 1,
        string redirectUri = "https://app.test/callback",
        string? codeVerifier = "code-verifier-prueba")
    {
        return new SesionOAuth(new DatosSesionOAuth
        {
            State = "state-prueba",
            Nonce = "nonce-prueba",
            IdUsuario = Guid.NewGuid(),
            Tipo = tipo,
            IdCompania = Guid.Empty,
            RedirectUri = redirectUri,
            TtlSegundos = 600,
            CodeVerifier = codeVerifier,
            Correo = correo
        });
    }

    /// <summary>
    /// Obtiene el siguiente eslabón de la cadena mediante reflexión sobre <see cref="CallbackHandler"/>.
    /// </summary>
    public static CallbackHandler? ObtenerSiguienteHandler(CallbackHandler actual)
    {
        var campo = typeof(CallbackHandler).GetField(
            "_siguiente",
            BindingFlags.Instance | BindingFlags.NonPublic);
        return campo?.GetValue(actual) as CallbackHandler;
    }
}
