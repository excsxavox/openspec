using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline.Handlers;

namespace SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline;

/// <summary>
/// Interfaz para crear la cadena de handlers del callback OAuth
/// </summary>
public interface IFabricaCadenaCallback
{
    /// <summary>
    /// Crea la cadena de handlers en el orden correcto
    /// </summary>
    /// <returns>Primer handler de la cadena</returns>
    CallbackHandler CrearCadena();
}

/// <summary>
/// Factory para crear la cadena de handlers del callback OAuth usando el patrón Chain of Responsibility
/// </summary>
public class FabricaCadenaCallback : IFabricaCadenaCallback
{
    private readonly ValidarStateHandler _validarStateHandler;
    private readonly IntercambiarTokenMicrosoftHandler _intercambiarTokenHandler;
    private readonly ValidarCorreoHashHandler _validarCorreoHandler;
    private readonly ObtenerUsuarioHandler _obtenerUsuarioHandler;
    private readonly GenerarTokenHandler _generarTokenHandler;
    private readonly AlmacenarSesionHandler _almacenarSesionHandler;
    private readonly RegistrarAuditoriaHandler _registrarAuditoriaHandler;

    /// <summary>
    /// Constructor de la factory
    /// </summary>
    /// <param name="validarStateHandler">Handler para validar el state (CSRF protection)</param>
    /// <param name="intercambiarTokenHandler">Handler para intercambiar código por tokens de Microsoft</param>
    /// <param name="validarCorreoHandler">Handler para validar el correo hash</param>
    /// <param name="obtenerUsuarioHandler">Handler para obtener usuario desde BD vía gRPC</param>
    /// <param name="generarTokenHandler">Handler para generar tokens JWT propios</param>
    /// <param name="almacenarSesionHandler">Handler para almacenar sesión y refresh token</param>
    /// <param name="registrarAuditoriaHandler">Handler para registrar eventos de auditoría</param>
    public FabricaCadenaCallback(
        ValidarStateHandler validarStateHandler,
        IntercambiarTokenMicrosoftHandler intercambiarTokenHandler,
        ValidarCorreoHashHandler validarCorreoHandler,
        ObtenerUsuarioHandler obtenerUsuarioHandler,
        GenerarTokenHandler generarTokenHandler,
        AlmacenarSesionHandler almacenarSesionHandler,
        RegistrarAuditoriaHandler registrarAuditoriaHandler)
    {
        _validarStateHandler = validarStateHandler;
        _intercambiarTokenHandler = intercambiarTokenHandler;
        _validarCorreoHandler = validarCorreoHandler;
        _obtenerUsuarioHandler = obtenerUsuarioHandler;
        _generarTokenHandler = generarTokenHandler;
        _almacenarSesionHandler = almacenarSesionHandler;
        _registrarAuditoriaHandler = registrarAuditoriaHandler;
    }

    /// <summary>
    /// Crea la cadena de handlers en el orden correcto para procesar el callback OAuth
    /// </summary>
    /// <returns>Primer handler de la cadena (ValidarStateHandler)</returns>
    public CallbackHandler CrearCadena()
    {
        _validarStateHandler
            .EstablecerSiguiente(_intercambiarTokenHandler)
            .EstablecerSiguiente(_validarCorreoHandler)
            .EstablecerSiguiente(_obtenerUsuarioHandler)
            .EstablecerSiguiente(_generarTokenHandler)        // Genera + guarda RefreshToken en BD
            .EstablecerSiguiente(_almacenarSesionHandler)     // Crea sesión + vincula RefreshToken
            .EstablecerSiguiente(_registrarAuditoriaHandler); // Auditoría

        return _validarStateHandler;
    }
}
