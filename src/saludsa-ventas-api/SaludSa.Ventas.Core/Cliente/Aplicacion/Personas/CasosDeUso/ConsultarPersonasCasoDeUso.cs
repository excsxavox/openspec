using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Personas.CasosDeUso;

/// <summary>
/// Caso de uso para consultar personas con filtros y paginación opcional
/// </summary>
public class ConsultarPersonasCasoDeUso
{
    private readonly IPersonaRepositorio _repositorio;
    private readonly ILogger<ConsultarPersonasCasoDeUso> _logger;

    public ConsultarPersonasCasoDeUso(
        IPersonaRepositorio repositorio,
        ILogger<ConsultarPersonasCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la consulta de personas. Determina automáticamente si debe ser paginada o no
    /// basado en los parámetros opcionales de paginación.
    /// </summary>
    public async Task<RespuestaConsultaRepositorio<PersonaDto>> EjecutarAsync(
        ConsultarPersonasRequest request,
        Guid idCompania,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Convertir request a filtros del repositorio
            var filtros = new ConsultarPersonasFiltros(
                IdCompania: idCompania,
                NumeroIdentificacion: request.NumeroIdentificacion,
                Nombres: request.Nombres,
                Apellidos: request.Apellidos,
                IdCatTipoIdentificacion: request.IdCatTipoIdentificacion,
                IdCatProvincia: request.IdCatProvincia,
                IdCatCiudad: request.IdCatCiudad);

            RespuestaConsultaRepositorio<PersonaDto> respuestaRepositorio;

            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                // Consulta paginada
                var (personas, totalRegistros) = await _repositorio.ConsultarAsync(
                    filtros,
                    pagina.Value,
                    tamanoPagina.Value,
                    cancellationToken);

                var personasDto = personas.Select(p => MapearADto(p)).ToList();

                respuestaRepositorio = RespuestaConsultaRepositorio<PersonaDto>.ConPaginacion(
                    datos: personasDto,
                    totalRegistros: totalRegistros,
                    pagina: pagina.Value,
                    tamanoPagina: tamanoPagina.Value);
            }
            else
            {
                // Consulta sin paginación (todos los registros)
                var personas = await _repositorio.ConsultarTodosAsync(
                    filtros,
                    cancellationToken);

                var personasDto = personas.Select(p => MapearADto(p)).ToList();

                respuestaRepositorio = RespuestaConsultaRepositorio<PersonaDto>.SinPaginacion(personasDto);
            }

            return respuestaRepositorio;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar personas: {Mensaje}", ex.Message);
            throw;
        }
    }

    private PersonaDto MapearADto(Persona persona)
    {
        return new PersonaDto(
            IdPersonas: persona.IdPersonas,
            IdCompania: persona.IdCompania,
            IdCatTipoIdentificacion: persona.IdCatTipoIdentificacion,
            NumeroIdentificacion: persona.NumeroIdentificacion,
            Nombres: persona.Nombres,
            Apellidos: persona.Apellidos,
            IdCatProvincia: persona.IdCatProvincia,
            IdCatCiudad: persona.IdCatCiudad,
            Direccion: persona.Direccion,
            Telefono: persona.Telefono,
            Celular: persona.Celular,
            CorreoElectronico: persona.CorreoElectronico,
            Activo: persona.Activo,
            FechaCreacion: persona.FechaCreacion,
            FechaModificacion: persona.FechaModificacion,
            UsuarioCreacion: persona.UsuarioCreacion,
            UsuarioModificacion: persona.UsuarioModificacion);
    }
}
