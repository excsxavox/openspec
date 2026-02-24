using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Validaciones;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.Validaciones;

/// <summary>
/// Pruebas unitarias para <see cref="ValidacionCaracteresEspecialesHandler"/>.
/// </summary>
public class ValidacionCaracteresEspecialesHandlerPruebasUnitarias
{
    private static FilaCargaMasivaDto Fila(int numeroFila, string? nombres = null, string? apellidos = null, string? tipoId = null, string? identificacion = null, string? codUsuario = null)
    {
        return new FilaCargaMasivaDto(numeroFila, nombres, apellidos, tipoId, identificacion, null, codUsuario, null, null, []);
    }

    [Fact]
    public void Validar_NombresValidosConTildesYGuion_NoAgregaErrores()
    {
        var handler = new ValidacionCaracteresEspecialesHandler();
        var fila = Fila(1, "María José", "García-López");
        var errores = new List<string>();

        var resultado = handler.Validar(fila, errores);

        Assert.True(resultado.EsValida);
        Assert.Empty(resultado.Errores);
    }

    [Fact]
    public void Validar_NombresConNumeros_AgregaError()
    {
        var handler = new ValidacionCaracteresEspecialesHandler();
        var fila = Fila(2, "Juan2", "Pérez");
        var errores = new List<string>();

        var resultado = handler.Validar(fila, errores);

        Assert.False(resultado.EsValida);
        Assert.Contains(resultado.Errores, e => e.Contains("NOMBRES") && e.Contains("2"));
    }

    [Fact]
    public void Validar_ApellidosConCaracteresEspeciales_AgregaError()
    {
        var handler = new ValidacionCaracteresEspecialesHandler();
        var fila = Fila(3, "Ana", "Pérez@Martínez");
        var errores = new List<string>();

        var resultado = handler.Validar(fila, errores);

        Assert.False(resultado.EsValida);
        Assert.Contains(resultado.Errores, e => e.Contains("APELLIDOS"));
    }

    [Fact]
    public void Validar_PasaporteConLetrasYNumeros_NoAgregaError()
    {
        var handler = new ValidacionCaracteresEspecialesHandler();
        var fila = Fila(4, "Luis", "Gómez", "PAS", "AB1234567");
        var errores = new List<string>();

        var resultado = handler.Validar(fila, errores);

        Assert.True(resultado.EsValida);
        Assert.Empty(resultado.Errores);
    }

    [Fact]
    public void Validar_PasaporteConGuion_AgregaError()
    {
        var handler = new ValidacionCaracteresEspecialesHandler();
        var fila = Fila(5, "Luis", "Gómez", "PASAPORTE", "AB-123");
        var errores = new List<string>();

        var resultado = handler.Validar(fila, errores);

        Assert.False(resultado.EsValida);
        Assert.Contains(resultado.Errores, e => e.Contains("IDENTIFICACIÓN") || e.Contains("pasaporte"));
    }

    [Fact]
    public void Validar_CodUsuarioAlfanumericoConGuionBajo_NoAgregaError()
    {
        var handler = new ValidacionCaracteresEspecialesHandler();
        var fila = Fila(6, "Ana", "López", codUsuario: "user_123-abc");
        var errores = new List<string>();

        var resultado = handler.Validar(fila, errores);

        Assert.True(resultado.EsValida);
        Assert.Empty(resultado.Errores);
    }

    [Fact]
    public void Validar_CodUsuarioConEspacios_AgregaError()
    {
        var handler = new ValidacionCaracteresEspecialesHandler();
        var fila = Fila(7, "Pedro", "Sánchez", codUsuario: "user 123");
        var errores = new List<string>();

        var resultado = handler.Validar(fila, errores);

        Assert.False(resultado.EsValida);
        Assert.Contains(resultado.Errores, e => e.Contains("CÓDIGO DE USUARIO"));
    }

    [Fact]
    public void Validar_CamposVaciosONull_NoAgregaErrores()
    {
        var handler = new ValidacionCaracteresEspecialesHandler();
        var fila = Fila(8, null, null, null, null, null);
        var errores = new List<string>();

        var resultado = handler.Validar(fila, errores);

        Assert.True(resultado.EsValida);
        Assert.Empty(resultado.Errores);
    }

    [Fact]
    public void Validar_ConSiguienteHandlerEnCadena_AcumulaErroresDeAmbos()
    {
        var handlerCaracteres = new ValidacionCaracteresEspecialesHandler();
        var handlerRequeridos = new ValidacionCamposRequeridosHandler(false, false);
        handlerCaracteres.SetNext(handlerRequeridos);
        var fila = Fila(9, "Juan", "Pérez", null, null, "cod"); // caracteres ok, pero faltan campos requeridos
        var errores = new List<string>();

        var resultado = handlerCaracteres.Validar(fila, errores);

        Assert.False(resultado.EsValida);
        Assert.Contains(resultado.Errores, e => e.Contains("EMAIL") || e.Contains("IDENTIFICACIÓN") || e.Contains("TIPO IDENTIFICACIÓN"));
    }
}
