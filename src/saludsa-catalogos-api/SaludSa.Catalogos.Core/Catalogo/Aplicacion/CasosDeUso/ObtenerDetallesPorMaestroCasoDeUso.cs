using AutoMapper;
using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener todos los detalles activos de un catálogo maestro
/// </summary>
public class ObtenerDetallesPorMaestroCasoDeUso : IObtenerDetallesPorMaestroCasoDeUso
{
    private readonly ICatalogoDetalleRepositorio _repositorio;
    private readonly IMapper _mapper;
    private readonly ILogger<ObtenerDetallesPorMaestroCasoDeUso> _logger;

    public ObtenerDetallesPorMaestroCasoDeUso(
        ICatalogoDetalleRepositorio repositorio,
        IMapper mapper,
        ILogger<ObtenerDetallesPorMaestroCasoDeUso> logger)
    {
        _repositorio = repositorio;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<Resultado<List<CatalogoDetalleDto>>> EjecutarAsync(
        Guid idCatalogos,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Obteniendo detalles activos para catálogo: {IdCatalogos}", idCatalogos);

            var detalles = await _repositorio.ObtenerActivosPorCatalogoAsync(idCatalogos, cancellationToken);
            var detallesDto = _mapper.Map<List<CatalogoDetalleDto>>(detalles);

            _logger.LogInformation("Se encontraron {Cantidad} detalles activos", detallesDto.Count);

            return Resultado<List<CatalogoDetalleDto>>.Exito(detallesDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener detalles del catálogo {IdCatalogos}", idCatalogos);
            return Resultado<List<CatalogoDetalleDto>>.Fallo($"Error al obtener los detalles: {ex.Message}");
        }
    }
}

