using AutoMapper;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener todos los detalles activos de un catálogo maestro
/// </summary>
public class ObtenerDetallesPorMaestroCasoDeUso : IObtenerDetallesPorMaestroCasoDeUso
{
    private readonly ICatalogoDetalleRepositorio _repositorio;
    private readonly IMapper _mapper;
    private readonly ILoggerPort _loggerEventGrid;

    public ObtenerDetallesPorMaestroCasoDeUso(
        ICatalogoDetalleRepositorio repositorio,
        IMapper mapper,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio;
        _mapper = mapper;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<Resultado<List<CatalogoDetalleDto>>> EjecutarAsync(
        Guid idCatalogos,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var detalles = await _repositorio.ObtenerActivosPorCatalogoAsync(idCatalogos, cancellationToken);
            var detallesDto = _mapper.Map<List<CatalogoDetalleDto>>(detalles);

            return Resultado<List<CatalogoDetalleDto>>.Exito(detallesDto);
        }
        catch (Exception ex)
        {
            var idCatalogosStr = idCatalogos.ToString();
            _loggerEventGrid.Error("Error al obtener detalles del catalogo", ex, new Dictionary<string, string>
            {
                { "IdCatalogos", idCatalogosStr }
            });
            return Resultado<List<CatalogoDetalleDto>>.Fallo($"Error al obtener los detalles: {ex.Message}");
        }
    }
}

