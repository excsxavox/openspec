using AutoMapper;
using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener todos los catálogos activos de una compañía
/// </summary>
public class ObtenerTodosCatalogosCasoDeUso : IObtenerTodosCatalogosCasoDeUso
{
    private readonly ICatalogoRepositorio _repositorio;
    private readonly IMapper _mapper;
    private readonly ILogger<ObtenerTodosCatalogosCasoDeUso> _logger;

    public ObtenerTodosCatalogosCasoDeUso(
        ICatalogoRepositorio repositorio,
        IMapper mapper,
        ILogger<ObtenerTodosCatalogosCasoDeUso> logger)
    {
        _repositorio = repositorio;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<ObtenerTodosCatalogosResultado> EjecutarAsync(Guid? idCompania, CancellationToken cancellationToken = default)
    {
        try
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Obteniendo todos los catálogos activos para compañía: {IdCompania}", idCompania?.ToString() ?? "null");
            }

            var entidades = await _repositorio.ObtenerActivosAsync(idCompania, cancellationToken);

            var catalogosDto = _mapper.Map<List<CatalogoDto>>(entidades);

            _logger.LogInformation("Se obtuvieron {Cantidad} catálogos activos", catalogosDto.Count);

            return new ObtenerTodosCatalogosResultado
            {
                Exitoso = true,
                Catalogos = catalogosDto,
                CodigoHttp = 200
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener catálogos");

            return new ObtenerTodosCatalogosResultado
            {
                Exitoso = false,
                CodigoError = "ERROR_INTERNO",
                MensajeError = "Error al obtener los catálogos",
                CodigoHttp = 500
            };
        }
    }
}