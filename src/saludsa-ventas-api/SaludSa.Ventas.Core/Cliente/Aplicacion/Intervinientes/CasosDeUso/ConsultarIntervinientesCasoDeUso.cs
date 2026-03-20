using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes.CasosDeUso;

/// <summary>
/// Caso de uso para consultar intervinientes con filtros y paginación opcional
/// (Renombrado de Persona para mejor entendimiento de negocio)
/// </summary>
public class ConsultarIntervinientesCasoDeUso
{
    private readonly IIntervinienteRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public ConsultarIntervinientesCasoDeUso(
        IIntervinienteRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta de intervinientes. Determina automáticamente si debe ser paginada o no
    /// basado en los parámetros opcionales de paginación.
    /// </summary>
    public async Task<RespuestaConsultaRepositorio<IntervinienteDto>> EjecutarAsync(
        ConsultarIntervinientesRequest request,
        Guid idCompania,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Convertir request a filtros del repositorio
            var filtros = new ConsultarIntervinientesFiltros(
                IdCompania: idCompania,
                NumeroIdentificacion: request.NumeroIdentificacion,
                Nombres: request.Nombres,
                Apellidos: request.Apellidos,
                IdCatTipoIdentificacion: request.IdCatTipoIdentificacion,
                IdCatProvincia: request.IdCatProvincia,
                IdCatCiudad: request.IdCatCiudad);

            RespuestaConsultaRepositorio<IntervinienteDto> respuestaRepositorio;

            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                // Consulta paginada
                var (intervinientes, totalRegistros) = await _repositorio.ConsultarAsync(
                    filtros,
                    pagina.Value,
                    tamanoPagina.Value,
                    cancellationToken);

                var intervinientesDto = intervinientes.Select(MapearADto).ToList();

                respuestaRepositorio = RespuestaConsultaRepositorio<IntervinienteDto>.ConPaginacion(
                    datos: intervinientesDto,
                    totalRegistros: totalRegistros,
                    pagina: pagina.Value,
                    tamanoPagina: tamanoPagina.Value);
            }
            else
            {
                // Consulta sin paginación (todos los registros)
                var intervinientes = await _repositorio.ConsultarTodosAsync(
                    filtros,
                    cancellationToken);

                var intervinientesDto = intervinientes.Select(MapearADto).ToList();

                respuestaRepositorio = RespuestaConsultaRepositorio<IntervinienteDto>.SinPaginacion(intervinientesDto);
            }

            return respuestaRepositorio;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar intervinientes",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    private static IntervinienteDto MapearADto(Interviniente interviniente)
    {
        return new IntervinienteDto(
            IdIntervinientes: interviniente.IdIntervinientes,
            IdCompania: interviniente.IdCompania,
            IdCatTipoIdentificacion: interviniente.IdCatTipoIdentificacion,
            NumeroIdentificacion: interviniente.NumeroIdentificacion,
            Nombres: interviniente.Nombres,
            Apellidos: interviniente.Apellidos,
            RazonSocial: interviniente.RazonSocial,
            NombreComercial: interviniente.NombreComercial,
            GiroNegocio: interviniente.GiroNegocio,
            IdCatProvincia: interviniente.IdCatProvincia ?? string.Empty,
            IdCatCiudad: interviniente.IdCatCiudad ?? string.Empty,
            Direccion: interviniente.Direccion,
            Telefono: interviniente.Telefono,
            Celular: interviniente.Celular,
            CorreoElectronico: interviniente.CorreoElectronico,
            FechaFallecimiento: interviniente.FechaFallecimiento,
            Activo: interviniente.Activo,
            FechaCreacion: interviniente.FechaCreacion,
            FechaModificacion: interviniente.FechaModificacion,
            UsuarioCreacion: interviniente.UsuarioCreacion,
            UsuarioModificacion: interviniente.UsuarioModificacion);
    }
}
