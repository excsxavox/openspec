using AutoMapper;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Logging.Abstractions;
using System.Collections.Generic;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener todos los catálogos activos de una compañía
/// </summary>
public class ObtenerTodosCatalogosCasoDeUso : IObtenerTodosCatalogosCasoDeUso
{
    private readonly ICatalogoRepositorio _repositorio;
    private readonly IMapper _mapper;
    private readonly ILoggerPort _loggerEventGrid;

    public ObtenerTodosCatalogosCasoDeUso(
        ICatalogoRepositorio repositorio,
        IMapper mapper,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio;
        _mapper = mapper;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<ObtenerTodosCatalogosResultado> EjecutarAsync(Guid? idCompania, CancellationToken cancellationToken = default)
    {
        try
        {
            var entidades = await _repositorio.ObtenerActivosAsync(idCompania, cancellationToken);

            var catalogosDto = _mapper.Map<List<CatalogoDto>>(entidades);

            return new ObtenerTodosCatalogosResultado
            {
                Exitoso = true,
                Catalogos = catalogosDto,
                CodigoHttp = 200
            };
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener catálogos", ex, new Dictionary<string, string>());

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