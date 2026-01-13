using AutoMapper;
using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener detalles raíces (sin padre) o hijos de un detalle padre
/// </summary>
public class ObtenerDetallesPorNivelCasoDeUso : IObtenerDetallesPorNivelCasoDeUso
{
    private readonly ICatalogoDetalleRepositorio _repositorio;
    private readonly IMapper _mapper;
    private readonly ILogger<ObtenerDetallesPorNivelCasoDeUso> _logger;

    public ObtenerDetallesPorNivelCasoDeUso(
        ICatalogoDetalleRepositorio repositorio,
        IMapper mapper,
        ILogger<ObtenerDetallesPorNivelCasoDeUso> logger)
    {
        _repositorio = repositorio;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<Resultado<List<CatalogoDetalleDto>>> EjecutarAsync(
        Guid idCatalogos,
        Guid? idCatalogoDetallePadre,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Obteniendo detalles para catálogo: {IdCatalogos}, padre: {IdPadre}",
                idCatalogos, idCatalogoDetallePadre?.ToString() ?? "raíz");

            var detalles = await _repositorio.ObtenerPorPadreAsync(idCatalogoDetallePadre, cancellationToken);
            
            // Filtrar solo los que pertenecen al catálogo especificado
            detalles = detalles.Where(d => d.IdCatalogos == idCatalogos).ToList();
            
            var detallesDto = _mapper.Map<List<CatalogoDetalleDto>>(detalles);

            _logger.LogInformation(
                "Se encontraron {Cantidad} detalles",
                detallesDto.Count);

            return Resultado<List<CatalogoDetalleDto>>.Exito(detallesDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error al obtener detalles del catálogo {IdCatalogos}, padre: {IdPadre}",
                idCatalogos, idCatalogoDetallePadre?.ToString() ?? "raíz");
            return Resultado<List<CatalogoDetalleDto>>.Fallo($"Error al obtener los detalles: {ex.Message}");
        }
    }
}

