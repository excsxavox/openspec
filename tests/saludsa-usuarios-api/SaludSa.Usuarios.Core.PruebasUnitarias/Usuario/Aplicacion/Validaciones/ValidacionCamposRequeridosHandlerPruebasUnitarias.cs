using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Validaciones;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.Validaciones;

/// <summary>
/// Pruebas unitarias para <see cref="ValidacionCamposRequeridosHandler"/>.
/// </summary>
public class ValidacionCamposRequeridosHandlerPruebasUnitarias
{
    private static FilaCargaMasivaDto Fila(int numeroFila, string? nombres, string? apellidos, string? tipoId, string? identificacion, string? email, Guid? idPerfil, Guid? idJerarquia, List<Guid>? idsLugares)
    {
        return new FilaCargaMasivaDto(numeroFila, nombres, apellidos, tipoId, identificacion, email, "COD", idPerfil, idJerarquia, idsLugares ?? []);
    }

    [Fact]
    public void Validar_TodosLosCamposRequeridosPresentes_NoAgregaErrores()
    {
        var handler = new ValidacionCamposRequeridosHandler(false, false);
        var idPerfil = Guid.NewGuid();
        var fila = Fila(1, "Ana", "López", "CED", "1234567890", "a@b.com", idPerfil, null, []);
        var errores = new List<string>();

        var resultado = handler.Validar(fila, errores);

        Assert.True(resultado.EsValida);
        Assert.Empty(resultado.Errores);
    }

    [Fact]
    public void Validar_NombresVacios_AgregaError()
    {
        var handler = new ValidacionCamposRequeridosHandler(false, false);
        var fila = Fila(2, "", "López", "CED", "123", "a@b.com", Guid.NewGuid(), null, []);
        var errores = new List<string>();

        var resultado = handler.Validar(fila, errores);

        Assert.False(resultado.EsValida);
        Assert.Contains(resultado.Errores, e => e.Contains("NOMBRES"));
    }

    [Fact]
    public void Validar_IdPerfilVacio_AgregaError()
    {
        var handler = new ValidacionCamposRequeridosHandler(false, false);
        var fila = Fila(3, "Ana", "López", "CED", "123", "a@b.com", null, null, []);
        var errores = new List<string>();

        var resultado = handler.Validar(fila, errores);

        Assert.False(resultado.EsValida);
        Assert.Contains(resultado.Errores, e => e.Contains("IDPERFIL"));
    }

    [Fact]
    public void Validar_TieneZonasYIdJerarquiaVacio_AgregaError()
    {
        var handler = new ValidacionCamposRequeridosHandler(tieneZonasDisponibles: true, false);
        var fila = Fila(4, "Ana", "López", "CED", "123", "a@b.com", Guid.NewGuid(), null, []);
        var errores = new List<string>();

        var resultado = handler.Validar(fila, errores);

        Assert.False(resultado.EsValida);
        Assert.Contains(resultado.Errores, e => e.Contains("JERARQUÍA") || e.Contains("zonas"));
    }

    [Fact]
    public void Validar_TieneLugaresYIdsLugaresVacio_AgregaError()
    {
        var handler = new ValidacionCamposRequeridosHandler(false, tieneLugaresDisponibles: true);
        var fila = Fila(5, "Ana", "López", "CED", "123", "a@b.com", Guid.NewGuid(), null, []);
        var errores = new List<string>();

        var resultado = handler.Validar(fila, errores);

        Assert.False(resultado.EsValida);
        Assert.Contains(resultado.Errores, e => e.Contains("ZONIFICACIÓN") || e.Contains("lugar"));
    }
}
