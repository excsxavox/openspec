using AutoMapper;
using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Grpc.Contratos;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener todos los catálogos maestros activos de una empresa
/// </summary>
public class ObtenerTodosCatalogosMaestrosCasoDeUso : IObtenerTodosCatalogosMaestrosCasoDeUso
{
    private readonly ICatalogoMaestroRepositorio _repositorio;
    private readonly IMapper _mapper;
    private readonly ILogger<ObtenerTodosCatalogosMaestrosCasoDeUso> _logger;

    public ObtenerTodosCatalogosMaestrosCasoDeUso(
        ICatalogoMaestroRepositorio repositorio,
        IMapper mapper,
        ILogger<ObtenerTodosCatalogosMaestrosCasoDeUso> logger)
    {
        _repositorio = repositorio;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<ObtenerTodosCatalogosMaestrosResultado> EjecutarAsync(Guid idEmpresa, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Obteniendo todos los catálogos maestros activos para empresa: {IdEmpresa}", idEmpresa);

            var entidades = await _repositorio.ObtenerActivosAsync(idEmpresa, cancellationToken);

            var catalogosDto = _mapper.Map<List<CatalogoMaestroDto>>(entidades);

            _logger.LogInformation("Se obtuvieron {Cantidad} catálogos maestros activos", catalogosDto.Count);

            return new ObtenerTodosCatalogosMaestrosResultado
            {
                Exitoso = true,
                Catalogos = catalogosDto,
                CodigoHttp = 200
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener catálogos maestros");

            return new ObtenerTodosCatalogosMaestrosResultado
            {
                Exitoso = false,
                CodigoError = "ERROR_INTERNO",
                MensajeError = "Error al obtener los catálogos maestros",
                CodigoHttp = 500
            };
        }
    }
}