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
    /// Obtiene las relaciones de negocio activas filtradas por ID de código de rol con paginación
    /// Solo retorna las relaciones de negocio que pertenecen a la jerarquía del usuario autenticado
    /// </summary>
    /// <param name="idTenant">IdTenant del usuario autenticado (obtenido del token JWT)</param>
    /// <param name="solicitud">Solicitud con parámetros de filtro y paginación</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta paginada de relaciones de negocio activas para el rol especificado con información de compañía</returns>
    /// <exception cref="ArgumentException">Si el IdTenant o IdCodigoRol son inválidos</exception>
    /// <exception cref="EntidadNoEncontradaException">Si no se encuentra el CompaniaNegocio o no está activo</exception>
    public async Task<NegociosPorRolPaginadosRespuesta> EjecutarAsync(
        Guid idTenant,
        ListarNegociosPorRolSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        // Validar parámetros de entrada
        if (solicitud.IdCodigoRol == Guid.Empty)
        {
            throw new ArgumentException("El ID de código de rol es requerido", nameof(solicitud));
        }

        // Las validaciones de paginación se realizan automáticamente mediante [ValidarPaginacion]
        // en el controlador antes de que este método se ejecute

        // Validar que el tenant existe y está activo
        await CompaniaNegocioValidador.ObtenerIdTenantValidadoAsync(
            _companiaNegocioRepositorio,
            idTenant,
            cancellationToken);

        // Crear opciones de paginación para el repositorio
        var opciones = new ObtenerNegociosPorRolOpciones(
            IdTenantRaiz: idTenant,
            IdCodigoRol: solicitud.IdCodigoRol,
            NumeroPagina: solicitud.Page,
            TamanoPagina: solicitud.PageSize,
            NombreCompania: solicitud.NombreCompania
        );

        // Obtener datos paginados del repositorio (paginación realizada con LINQ en la base de datos)
        var (negociosDto, total) = await _companiaNegocioRepositorio
            .ObtenerJerarquiaPorRolConPaginacionAsync(opciones, cancellationToken);

        // Convertir DTOs del repositorio a DTOs de respuesta
        var negocios = negociosDto.Select(dto => new CompaniaNegocioConCompaniaDto(
            dto.IdTenant,
            dto.IdCompania,
            dto.IdCompaniaRelacionada,
            dto.IdCodigoRol,
            dto.CodigoRol,
            dto.NombreRol,
            dto.IdAffinity,
            dto.Activo,
            dto.FechaCreacion,
            dto.FechaModificacion,
            dto.CodigoCompania ?? string.Empty,
            dto.RazonSocial,
            dto.TipoCompania))
            .ToList();

        // Calcular total de páginas
        // Si PageSize es 0, significa que no hay paginación, entonces TotalPaginas = 1
        int totalPaginas;
        if (solicitud.PageSize <= 0)
        {
            totalPaginas = 1;
        }
        else if (total > 0)
        {
            totalPaginas = (int)Math.Ceiling(total / (double)solicitud.PageSize);
        }
        else
        {
            totalPaginas = 0;
        }

        return new NegociosPorRolPaginadosRespuesta(
            Negocios: negocios,
            TotalRegistros: total,
            NumeroPagina: solicitud.PageSize <= 0 ? 1 : solicitud.Page,
            TamanoPagina: solicitud.PageSize <= 0 ? total : solicitud.PageSize,
            TotalPaginas: totalPaginas
        );
    }

}
