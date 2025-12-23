using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener todos los catálogos maestros activos de una empresa
/// </summary>
public class ObtenerTodosCatalogosMaestrosCasoDeUso
{
    private readonly ICatalogoMaestroRepositorio _repositorio;
    private readonly ILogger<ObtenerTodosCatalogosMaestrosCasoDeUso> _logger;

    public ObtenerTodosCatalogosMaestrosCasoDeUso(
        ICatalogoMaestroRepositorio repositorio,
        ILogger<ObtenerTodosCatalogosMaestrosCasoDeUso> logger)
    {
        _repositorio = repositorio;
        _logger = logger;
    }

    public async Task<ObtenerTodosCatalogosMaestrosResultado> EjecutarAsync(Guid idEmpresa, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Obteniendo todos los catálogos maestros activos para empresa: {IdEmpresa}", idEmpresa);

            var entidades = await _repositorio.ObtenerActivosAsync(idEmpresa, cancellationToken);

            var catalogosDto = entidades.Select(e => new CatalogoMaestroDto
            {
                IdCatalogoMaestro = e.IdCatalogoMaestro,
                IdEmpresa = e.IdEmpresa,
                Codigo = e.Codigo,
                Valor = e.Valor,
                OrdenNivel = e.OrdenNivel,
                EstaActivo = e.EstaActivo,
                FechaCreacion = e.FechaCreacion,
                FechaActualizacion = e.FechaActualizacion
            }).ToList();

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

