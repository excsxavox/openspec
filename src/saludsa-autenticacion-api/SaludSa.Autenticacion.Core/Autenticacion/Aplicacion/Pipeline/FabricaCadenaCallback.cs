using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline.Handlers;

namespace SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline;

public interface IFabricaCadenaCallback
{
    CallbackHandler CrearCadena();
}

public class FabricaCadenaCallback : IFabricaCadenaCallback
{
    private readonly ValidarStateHandler _validarStateHandler;
    private readonly IntercambiarTokenMicrosoftHandler _intercambiarTokenHandler;
    private readonly ValidarCorreoHashHandler _validarCorreoHandler;
    private readonly ObtenerUsuarioHandler _obtenerUsuarioHandler;
    private readonly GenerarTokenHandler _generarTokenHandler;
    private readonly AlmacenarSesionHandler _almacenarSesionHandler;
    private readonly RegistrarAuditoriaHandler _registrarAuditoriaHandler;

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
