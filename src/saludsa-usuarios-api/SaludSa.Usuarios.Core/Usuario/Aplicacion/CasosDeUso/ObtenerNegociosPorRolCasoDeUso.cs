using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso.Helpers;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener relaciones de negocio por rol filtradas por la jerarquía del usuario autenticado
/// </summary>
public class ObtenerNegociosPorRolCasoDeUso : IObtenerNegociosPorRolCasoDeUso
{
    private readonly ICompaniaNegocioRepositorio _companiaNegocioRepositorio;

    public ObtenerNegociosPorRolCasoDeUso(
        ICompaniaNegocioRepositorio companiaNegocioRepositorio)
    {
        _companiaNegocioRepositorio = companiaNegocioRepositorio;
    }

    /// <summary>
    /// Obtiene las relaciones de negocio activas filtradas por ID de código de rol
    /// Solo retorna las relaciones de negocio que pertenecen a la jerarquía del usuario autenticado
    /// </summary>
    /// <param name="idTenant">IdTenant del usuario autenticado (obtenido del token JWT)</param>
    /// <param name="idCodigoRol">ID del código de rol para filtrar las relaciones de negocio</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de relaciones de negocio activas para el rol especificado con información de compañía</returns>
    /// <exception cref="ArgumentException">Si el IdTenant o IdCodigoRol son inválidos</exception>
    /// <exception cref="EntidadNoEncontradaExcepcion">Si no se encuentra el CompaniaNegocio o no está activo</exception>
    public async Task<List<CompaniaNegocioConCompaniaDto>> EjecutarAsync(
        Guid idTenant,
        Guid idCodigoRol,
        CancellationToken cancellationToken = default)
    {
        if (idCodigoRol == Guid.Empty)
        {
            throw new ArgumentException("El ID de código de rol es requerido", nameof(idCodigoRol));
        }

        // Validar que el tenant existe y está activo
        await CompaniaNegocioValidador.ObtenerIdTenantValidadoAsync(
            _companiaNegocioRepositorio,
            idTenant,
            cancellationToken);

        // OPTIMIZACIÓN: Usar el método recursivo que filtra por rol ANTES de construir la jerarquía
        // Esto evita cargar todos los negocios y luego filtrarlos
        var jerarquiaConRol = await _companiaNegocioRepositorio.ObtenerJerarquiaCompletaRecursivaAsync(idTenant, idCodigoRol, cancellationToken);

        // Convertir el DTO a CompaniaNegocioConCompaniaDto
        return jerarquiaConRol.Select(dto => new CompaniaNegocioConCompaniaDto(
            dto.IdTenant,
            dto.IdCompania,
            dto.IdCompaniaRelacionada,
            dto.IdCodigoRol,
            dto.CodigoRol,
            dto.NombreRol,
            dto.Activo,
            dto.FechaCreacion,
            dto.FechaModificacion,
            dto.CodigoCompania ?? string.Empty,
            dto.RazonSocial,
            dto.TipoCompania))
            .ToList();
    }

}
