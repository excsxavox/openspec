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
    /// <exception cref="EntidadNoEncontradaExcepcion">Si no se encuentra el CompaniaNegocio o no está activo</exception>
    public async Task<NegociosPorRolPaginadosRespuesta> EjecutarAsync(
        Guid idTenant,
        ListarNegociosPorRolSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        // Validar parámetros de entrada
        if (solicitud.IdCodigoRol == Guid.Empty)
        {
            throw new ArgumentException("El ID de código de rol es requerido", nameof(solicitud.IdCodigoRol));
        }

        if (solicitud.Page < 1)
        {
            throw new ArgumentException("El número de página debe ser mayor a 0", nameof(solicitud.Page));
        }

        if (solicitud.PageSize < 1 || solicitud.PageSize > 100)
        {
            throw new ArgumentException("El tamaño de página debe estar entre 1 y 100", nameof(solicitud.PageSize));
        }

        // Validar que el tenant existe y está activo
        await CompaniaNegocioValidador.ObtenerIdTenantValidadoAsync(
            _companiaNegocioRepositorio,
            idTenant,
            cancellationToken);

        // OPTIMIZACIÓN: Usar el método recursivo que filtra por rol ANTES de construir la jerarquía
        // Esto evita cargar todos los negocios y luego filtrarlos
        var jerarquiaConRol = await _companiaNegocioRepositorio.ObtenerJerarquiaCompletaRecursivaAsync(
            idTenant, 
            solicitud.IdCodigoRol, 
            cancellationToken);

        // Convertir el DTO a CompaniaNegocioConCompaniaDto
        var todosLosNegocios = jerarquiaConRol.Select(dto => new CompaniaNegocioConCompaniaDto(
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

        // Calcular total de registros
        var totalRegistros = todosLosNegocios.Count;

        // Si no hay registros, retornar respuesta vacía
        if (totalRegistros == 0)
        {
            return new NegociosPorRolPaginadosRespuesta(
                Negocios: new List<CompaniaNegocioConCompaniaDto>(),
                TotalRegistros: 0,
                NumeroPagina: solicitud.Page,
                TamanoPagina: solicitud.PageSize,
                TotalPaginas: 0
            );
        }

        // Aplicar paginación
        var skip = (solicitud.Page - 1) * solicitud.PageSize;
        var negociosPaginados = todosLosNegocios
            .Skip(skip)
            .Take(solicitud.PageSize)
            .ToList();

        // Calcular total de páginas
        var totalPaginas = (int)Math.Ceiling(totalRegistros / (double)solicitud.PageSize);

        return new NegociosPorRolPaginadosRespuesta(
            Negocios: negociosPaginados,
            TotalRegistros: totalRegistros,
            NumeroPagina: solicitud.Page,
            TamanoPagina: solicitud.PageSize,
            TotalPaginas: totalPaginas
        );
    }

}
