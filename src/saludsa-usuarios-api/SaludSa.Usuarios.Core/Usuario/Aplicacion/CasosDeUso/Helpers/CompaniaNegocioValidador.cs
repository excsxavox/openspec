using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso.Helpers;

/// <summary>
/// Helper estático para validar CompaniaNegocio y obtener IdCompania desde IdTenant
/// </summary>
internal static class CompaniaNegocioValidador
{
    /// <summary>
    /// Valida y obtiene el IdCompania real desde un IdTenant
    /// </summary>
    /// <param name="companiaNegocioRepositorio">Repositorio de CompaniaNegocio</param>
    /// <param name="idTenant">IdTenant a validar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>IdCompania real si la validación es exitosa</returns>
    /// <exception cref="ArgumentException">Si el IdTenant es inválido</exception>
    /// <exception cref="EntidadNoEncontradaExcepcion">Si no se encuentra el CompaniaNegocio</exception>
    /// <exception cref="ValidacionDominioExcepcion">Si el CompaniaNegocio no está activo</exception>
    public static async Task<Guid> ObtenerIdCompaniaDesdeTenantAsync(
        ICompaniaNegocioRepositorio companiaNegocioRepositorio,
        Guid idTenant,
        CancellationToken cancellationToken = default)
    {
        if (idTenant == Guid.Empty)
        {
            throw new ArgumentException("El IdTenant es requerido", nameof(idTenant));
        }

        var companiaNegocio = await companiaNegocioRepositorio.ObtenerPorIdAsync(idTenant, cancellationToken);
        
        if (companiaNegocio == null)
        {
            throw new EntidadNoEncontradaExcepcion("Relación de Negocio (Tenant)", idTenant);
        }

        if (!companiaNegocio.Activo)
        {
            throw new ValidacionDominioExcepcion("La relación de negocio (tenant) no está activa");
        }

        return companiaNegocio.IdCompania;
    }
}
