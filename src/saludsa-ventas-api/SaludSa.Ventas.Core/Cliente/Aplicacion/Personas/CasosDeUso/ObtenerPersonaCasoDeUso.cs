using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Personas.CasosDeUso;

/// <summary>
/// Caso de uso para obtener una persona por ID
/// </summary>
public class ObtenerPersonaCasoDeUso
{
    private readonly IPersonaRepositorio _repositorio;
    private readonly ILogger<ObtenerPersonaCasoDeUso> _logger;

    public ObtenerPersonaCasoDeUso(
        IPersonaRepositorio repositorio,
        ILogger<ObtenerPersonaCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la obtención de una persona por ID
    /// </summary>
    public async Task<Resultado<ObtenerPersonaResponse>> EjecutarAsync(
        ObtenerPersonaRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var persona = await _repositorio.ObtenerPorIdAsync(
                request.IdPersona,
                cancellationToken);

            if (persona == null)
            {
                return Resultado<ObtenerPersonaResponse>.Fallo(
                    $"No se encontró la persona con ID {request.IdPersona}");
            }

            if (!persona.Activo)
            {
                return Resultado<ObtenerPersonaResponse>.Fallo(
                    "La persona está inactiva");
            }

            var personaDto = new PersonaDto(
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

            var response = new ObtenerPersonaResponse(Persona: personaDto);

            return Resultado<ObtenerPersonaResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener persona: {Mensaje}", ex.Message);
            return Resultado<ObtenerPersonaResponse>.Fallo(
                $"Error al obtener persona: {ex.Message}");
        }
    }
}
