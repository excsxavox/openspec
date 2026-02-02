using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso.Helpers;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener relaciones de negocio con filtros opcionales (rol y Affinity)
/// Solo retorna las relaciones de negocio que pertenecen a la jerarquía del usuario autenticado
/// </summary>
public class ObtenerNegociosCasoDeUso : IObtenerNegociosCasoDeUso
{
    private readonly ObtenerCompaniasJerarquicasCasoDeUso _obtenerCompaniasJerarquicasCasoDeUso;
    private readonly ICompaniaNegocioRepositorio _companiaNegocioRepositorio;

    public ObtenerNegociosCasoDeUso(
        ObtenerCompaniasJerarquicasCasoDeUso obtenerCompaniasJerarquicasCasoDeUso,
        ICompaniaNegocioRepositorio companiaNegocioRepositorio)
    {
        _obtenerCompaniasJerarquicasCasoDeUso = obtenerCompaniasJerarquicasCasoDeUso;
        _companiaNegocioRepositorio = companiaNegocioRepositorio;
    }

    /// <summary>
    /// Obtiene las relaciones de negocio activas con filtros opcionales
    /// Solo retorna las relaciones de negocio que pertenecen a la jerarquía del usuario autenticado
    /// </summary>
    /// <param name="idTenant">IdTenant del usuario autenticado (obtenido del token JWT)</param>
    /// <param name="idCodigoRol">Filtro opcional por ID de código de rol</param>
    /// <param name="idAffinity">Filtro opcional por ID de Affinity</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de relaciones de negocio activas para los filtros especificados con información de compañía</returns>
    /// <exception cref="ArgumentException">Si el IdTenant es inválido</exception>
    /// <exception cref="EntidadNoEncontradaExcepcion">Si no se encuentra el CompaniaNegocio o no está activo</exception>
    public async Task<List<CompaniaNegocioConCompaniaDto>> EjecutarAsync(
        Guid idTenant,
        Guid? idCodigoRol = null,
        int? idAffinity = null,
        CancellationToken cancellationToken = default)
    {
        // Validar que el tenant existe y está activo
        await CompaniaNegocioValidador.ObtenerIdTenantValidadoAsync(
            _companiaNegocioRepositorio,
            idTenant,
            cancellationToken);

        // Pasar directamente el IdTenant (el parámetro idCompaniaRaiz será tratado como IdTenant)
        var companiasJerarquia = await _obtenerCompaniasJerarquicasCasoDeUso.EjecutarAsync(idTenant, cancellationToken);
        var idsCompaniasJerarquia = companiasJerarquia.Select(c => c.IdCompania).ToHashSet();

        // Obtener negocios con filtros opcionales
        var negociosConCompania = await _companiaNegocioRepositorio.ObtenerConFiltrosOpcionalesAsync(
            idCodigoRol,
            idAffinity,
            cancellationToken);

        // Filtrar por jerarquía del usuario
        return FiltrarNegociosPorJerarquia(negociosConCompania, idsCompaniasJerarquia);
    }

    private static List<CompaniaNegocioConCompaniaDto> FiltrarNegociosPorJerarquia(
        List<(CompaniaNegocio Negocio, Compania Compania)> negociosConCompania,
        HashSet<Guid> idsCompaniasJerarquia)
    {
        return negociosConCompania
            .Where(tuple => idsCompaniasJerarquia.Contains(tuple.Negocio.IdCompania))
            .Select(tuple => MapearNegocioADto(tuple.Negocio, tuple.Compania))
            .ToList();
    }

    private static CompaniaNegocioConCompaniaDto MapearNegocioADto(CompaniaNegocio negocio, Compania compania)
    {
        return new CompaniaNegocioConCompaniaDto(
            negocio.IdTenant,
            negocio.IdCompania,
            negocio.IdCompaniaRelacionada,
            negocio.IdCodigoRol,
            negocio.CodigoRol,
            negocio.NombreRol,
            negocio.IdAffinity,
            negocio.Activo,
            negocio.FechaCreacion,
            negocio.FechaModificacion,
            compania.CodigoCompania,
            compania.RazonSocial,
            (int)compania.TipoCompania);
    }
}
