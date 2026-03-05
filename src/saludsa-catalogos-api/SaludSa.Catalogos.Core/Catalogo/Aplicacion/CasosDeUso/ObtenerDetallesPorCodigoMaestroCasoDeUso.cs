using AutoMapper;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener los detalles activos de un catálogo maestro por su código.
/// Soporta catálogos globales (IdCompania null) y por compañía.
/// </summary>
public class ObtenerDetallesPorCodigoMaestroCasoDeUso : IObtenerDetallesPorCodigoMaestroCasoDeUso
{
    private readonly ICatalogoRepositorio _catalogoRepositorio;
    private readonly ICatalogoDetalleRepositorio _detalleRepositorio;
    private readonly IMapper _mapper;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el caso de uso.
    /// </summary>
    public ObtenerDetallesPorCodigoMaestroCasoDeUso(
        ICatalogoRepositorio catalogoRepositorio,
        ICatalogoDetalleRepositorio detalleRepositorio,
        IMapper mapper,
        ILoggerPort loggerEventGrid)
    {
        _catalogoRepositorio = catalogoRepositorio ?? throw new ArgumentNullException(nameof(catalogoRepositorio));
        _detalleRepositorio = detalleRepositorio ?? throw new ArgumentNullException(nameof(detalleRepositorio));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<Resultado<List<CatalogoDetalleDto>>> EjecutarAsync(
        ObtenerDetallesPorCodigoMaestroRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Codigo))
        {
            return Resultado<List<CatalogoDetalleDto>>.Fallo("El código del catálogo es obligatorio.");
        }

        try
        {
            var maestro = await _catalogoRepositorio.ObtenerPorCodigoAsync(
                request.Codigo.Trim(),
                request.IdCompania,
                cancellationToken);

            if (maestro == null)
            {
                return Resultado<List<CatalogoDetalleDto>>.Fallo(
                    $"No se encontró el catálogo maestro con código '{request.Codigo}'.");
            }

            var detalles = await _detalleRepositorio.ObtenerActivosPorCatalogoAsync(
                maestro.IdCatalogos,
                cancellationToken);

            var detallesDto = _mapper.Map<List<CatalogoDetalleDto>>(detalles);
            return Resultado<List<CatalogoDetalleDto>>.Exito(detallesDto);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener detalles del catálogo por código",
                ex,
                new Dictionary<string, string> { { "Codigo", request.Codigo } });
            return Resultado<List<CatalogoDetalleDto>>.Fallo($"Error al obtener los detalles: {ex.Message}");
        }
    }
}
