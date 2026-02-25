using SaludSa.Compartido.Dominio.Excepciones;

namespace SaludSa.Compartido.PruebasUnitarias.Dominio.Excepciones;

/// <summary>
/// Pruebas unitarias para las excepciones de dominio en <see cref="SaludSa.Compartido.Dominio.Excepciones"/>.
/// </summary>
public class ExcepcionDominioPruebasUnitarias
{
    #region EntidadNoEncontradaException

    [Fact]
    public void EntidadNoEncontradaException_DeberiaIncluirNombreEntidadYIdEnMensaje()
    {
        var ex = new EntidadNoEncontradaException("Usuario", 123);

        Assert.Contains("Usuario", ex.Message);
        Assert.Contains("123", ex.Message);
    }

    #endregion

    #region UsuarioNoEncontradoException

    [Fact]
    public void UsuarioNoEncontradoException_ConCorreo_DeberiaIncluirCorreoEnMensaje()
    {
        var ex = new UsuarioNoEncontradoException("u@test.com");

        Assert.Contains("u@test.com", ex.Message);
    }

    [Fact]
    public void UsuarioNoEncontradoException_ConGuid_DeberiaIncluirIdEnMensaje()
    {
        var id = Guid.NewGuid();
        var ex = new UsuarioNoEncontradoException(id);

        Assert.Contains(id.ToString(), ex.Message);
    }

    #endregion

    #region UsuarioNoExisteEnTenantException

    [Fact]
    public void UsuarioNoExisteEnTenantException_DeberiaIncluirCorreoYPropiedadCorreo()
    {
        const string correo = "u@tenant.com";
        var ex = new UsuarioNoExisteEnTenantException(correo);

        Assert.Contains(correo, ex.Message);
        Assert.Equal(correo, ex.Correo);
    }

    #endregion

    #region PermisoNegadoException

    [Fact]
    public void PermisoNegadoException_DeberiaIncluirRecursoYAccionEnMensaje()
    {
        var ex = new PermisoNegadoException("recurso", "lectura");

        Assert.Contains("recurso", ex.Message);
        Assert.Contains("lectura", ex.Message);
    }

    #endregion

    #region ValidacionDominioException

    [Fact]
    public void ValidacionDominioException_DeberiaIncluirMensaje()
    {
        const string mensaje = "El campo es requerido";
        var ex = new ValidacionDominioException(mensaje);

        Assert.Equal(mensaje, ex.Message);
    }

    #endregion

    #region EntidadYaExisteException

    [Fact]
    public void EntidadYaExisteException_DeberiaIncluirNombreEntidadEIdentificador()
    {
        var ex = new EntidadYaExisteException("Usuario", "u@test.com");

        Assert.Contains("Usuario", ex.Message);
        Assert.Contains("u@test.com", ex.Message);
    }

    #endregion

    #region UsuarioBloqueadoException

    [Fact]
    public void UsuarioBloqueadoException_DeberiaIncluirMensaje()
    {
        const string mensaje = "Usuario bloqueado por intentos fallidos";
        var ex = new UsuarioBloqueadoException(mensaje);

        Assert.Equal(mensaje, ex.Message);
    }

    #endregion

    #region AutenticacionFallidaException

    [Fact]
    public void AutenticacionFallidaException_DeberiaIncluirMensaje()
    {
        const string mensaje = "Credenciales inválidas";
        var ex = new AutenticacionFallidaException(mensaje);

        Assert.Equal(mensaje, ex.Message);
    }

    #endregion

    #region ErrorOperacionException

    [Fact]
    public void ErrorOperacionException_ConSoloMensaje_DeberiaIncluirMensaje()
    {
        const string mensaje = "Error de conexión";
        var ex = new ErrorOperacionException(mensaje);

        Assert.Equal(mensaje, ex.Message);
        Assert.Null(ex.InnerException);
    }

    [Fact]
    public void ErrorOperacionException_ConInnerException_DeberiaIncluirMensajeYInnerException()
    {
        const string mensaje = "Error envuelto";
        var inner = new InvalidOperationException("Error interno");
        var ex = new ErrorOperacionException(mensaje, inner);

        Assert.Equal(mensaje, ex.Message);
        Assert.Same(inner, ex.InnerException);
    }

    #endregion
}
