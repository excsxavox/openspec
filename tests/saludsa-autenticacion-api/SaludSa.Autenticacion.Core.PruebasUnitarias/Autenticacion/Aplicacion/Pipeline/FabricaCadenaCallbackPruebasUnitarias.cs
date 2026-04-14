using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline.Handlers;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Repositorios;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Autenticacion.Core.PruebasUnitarias.Autenticacion.Aplicacion.Pipeline;

/// <summary>
/// Pruebas unitarias para <see cref="FabricaCadenaCallback"/>.
/// </summary>
public class FabricaCadenaCallbackPruebasUnitarias
{
    /// <summary>
    /// <see cref="FabricaCadenaCallback.CrearCadena"/> debe enlazar los handlers en el orden definido por el flujo OAuth.
    /// </summary>
    [Fact]
    public void CrearCadena_DebeEncadenarHandlersEnOrdenEsperado()
    {
        var fabrica = CrearFabricaConInstanciasDesacopladas();
        var primero = fabrica.CrearCadena();

        Assert.IsType<ValidarStateHandler>(primero);
        var segundo = CallbackPipelinePruebaAyudante.ObtenerSiguienteHandler(primero);
        Assert.IsType<IntercambiarTokenMicrosoftHandler>(segundo);
        var tercero = CallbackPipelinePruebaAyudante.ObtenerSiguienteHandler(segundo!);
        Assert.IsType<ValidarCorreoHashHandler>(tercero);
        var cuarto = CallbackPipelinePruebaAyudante.ObtenerSiguienteHandler(tercero!);
        Assert.IsType<ObtenerUsuarioHandler>(cuarto);
        var quinto = CallbackPipelinePruebaAyudante.ObtenerSiguienteHandler(cuarto!);
        Assert.IsType<GenerarTokenHandler>(quinto);
        var sexto = CallbackPipelinePruebaAyudante.ObtenerSiguienteHandler(quinto!);
        Assert.IsType<AlmacenarSesionHandler>(sexto);
        var septimo = CallbackPipelinePruebaAyudante.ObtenerSiguienteHandler(sexto!);
        Assert.IsType<RegistrarAuditoriaHandler>(septimo);
        Assert.Null(CallbackPipelinePruebaAyudante.ObtenerSiguienteHandler(septimo!));
    }

    private static FabricaCadenaCallback CrearFabricaConInstanciasDesacopladas()
    {
        var oauth = new Mock<IServicioEstadoOAuth>().Object;
        var intercambio = new Mock<IServicioIntercambioToken>().Object;
        var logEventGrid = new Mock<ILoggerPort>().Object;
        var clientes = new Mock<IServicioClienteUsuarios>().Object;
        var generador = new Mock<IServicioGeneradorToken>().Object;
        var refreshRepo = new Mock<IRefreshTokenRepositorio>().Object;
        var proveedorJwt = new Mock<IProveedorConfiguracionJwt>().Object;
        var sesionRepo = new Mock<ISesionRepositorio>().Object;
        var historial = new Mock<IUsuarioHistorialAccesoRepositorio>().Object;

        return new FabricaCadenaCallback(
            new ValidarStateHandler(oauth, NullLogger<ValidarStateHandler>.Instance),
            new IntercambiarTokenMicrosoftHandler(intercambio, NullLogger<IntercambiarTokenMicrosoftHandler>.Instance),
            new ValidarCorreoHashHandler(logEventGrid),
            new ObtenerUsuarioHandler(clientes, NullLogger<ObtenerUsuarioHandler>.Instance),
            new GenerarTokenHandler(generador, oauth, refreshRepo, proveedorJwt, logEventGrid),
            new AlmacenarSesionHandler(sesionRepo, refreshRepo, generador, proveedorJwt, logEventGrid),
            new RegistrarAuditoriaHandler(historial, NullLogger<RegistrarAuditoriaHandler>.Instance));
    }
}
