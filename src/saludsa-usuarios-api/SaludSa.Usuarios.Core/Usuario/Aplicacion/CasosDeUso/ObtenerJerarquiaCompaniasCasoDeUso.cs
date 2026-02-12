using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso.Helpers;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener todas las compañías de la jerarquía desde el IdTenant del usuario autenticado
/// </summary>
public class ObtenerJerarquiaCompaniasCasoDeUso : IObtenerJerarquiaCompaniasCasoDeUso
{
    private readonly ObtenerCompaniasJerarquicasCasoDeUso _obtenerCompaniasJerarquicasCasoDeUso;
    private readonly ICompaniaNegocioRepositorio _companiaNegocioRepositorio;

    /// <summary>
    /// Constructor del caso de uso para obtener jerarquía de compañías
    /// </summary>
    /// <param name="obtenerCompaniasJerarquicasCasoDeUso">Caso de uso para obtener compañías jerárquicas</param>
    /// <param name="companiaNegocioRepositorio">Repositorio para acceso a relaciones compañía-negocio</param>
    public ObtenerJerarquiaCompaniasCasoDeUso(
        ObtenerCompaniasJerarquicasCasoDeUso obtenerCompaniasJerarquicasCasoDeUso,
        ICompaniaNegocioRepositorio companiaNegocioRepositorio)
    {
        _obtenerCompaniasJerarquicasCasoDeUso = obtenerCompaniasJerarquicasCasoDeUso;
        _companiaNegocioRepositorio = companiaNegocioRepositorio;
    }

    /// <summary>
    /// Obtiene todas las compañías de la jerarquía desde el IdTenant del usuario autenticado
    /// </summary>
    /// <param name="idTenant">IdTenant del usuario autenticado (obtenido del token JWT)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de todas las compañías de la jerarquía</returns>
    /// <exception cref="EntidadNoEncontradaExcepcion">Si no se encuentra el CompaniaNegocio o no está activo</exception>
    public async Task<List<CompaniaItemDto>> EjecutarAsync(
        Guid idTenant,
        CancellationToken cancellationToken = default)
    {
        // Validar que el tenant existe y está activo
        await CompaniaNegocioValidador.ObtenerIdTenantValidadoAsync(
            _companiaNegocioRepositorio,
            idTenant,
            cancellationToken);

        // Pasar directamente el IdTenant (el parámetro idCompaniaRaiz será tratado como IdTenant)
        return await _obtenerCompaniasJerarquicasCasoDeUso.EjecutarAsync(idTenant, cancellationToken);
    }
}
