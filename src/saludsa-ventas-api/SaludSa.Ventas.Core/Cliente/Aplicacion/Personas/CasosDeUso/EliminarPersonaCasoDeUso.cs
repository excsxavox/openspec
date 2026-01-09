using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Personas.CasosDeUso;

/// <summary>
/// Caso de uso para eliminar (soft delete) una persona
/// </summary>
public class EliminarPersonaCasoDeUso
{
    private readonly IPersonaRepositorio _repositorio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly ILogger<EliminarPersonaCasoDeUso> _logger;

    public EliminarPersonaCasoDeUso(
        IPersonaRepositorio repositorio,
        IClienteRepositorio clienteRepositorio,
        ILogger<EliminarPersonaCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la eliminación (soft delete) de una persona
    /// </summary>
    public async Task<Resultado<EliminarPersonaResponse>> EjecutarAsync(
        EliminarPersonaRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validar existencia primero (sin tracking)
            var personaExistente = await _repositorio.ObtenerPorIdAsync(
                request.IdPersona,
                cancellationToken);

            if (personaExistente == null)
            {
                return Resultado<EliminarPersonaResponse>.Fallo(
                    $"No se encontró la persona con ID {request.IdPersona}");
            }

            if (!personaExistente.Activo)
            {
                return Resultado<EliminarPersonaResponse>.Fallo(
                    "La persona ya está inactiva");
            }

            // Validar que no tenga un cliente activo asociado
            var cliente = await _clienteRepositorio.ObtenerPorIdPersonaAsync(
                request.IdPersona,
                cancellationToken);

            if (cliente != null && cliente.Activo)
            {
                return Resultado<EliminarPersonaResponse>.Fallo(
                    "No se puede eliminar una persona que tiene un cliente activo asociado");
            }

            // Obtener con tracking para actualizar
            var persona = await _repositorio.ObtenerPorIdConTrackingAsync(
                request.IdPersona,
                cancellationToken);

            if (persona == null)
            {
                return Resultado<EliminarPersonaResponse>.Fallo(
                    $"No se encontró la persona con ID {request.IdPersona}");
            }

            // Soft delete usando método de dominio
            persona.Eliminar(usuarioAuditoria);

            // Guardar cambios (usando ActualizarAsync para soft delete)
            await _repositorio.ActualizarAsync(persona, cancellationToken);

            // Mapear a DTO
            var response = new EliminarPersonaResponse(
                IdPersonas: persona.IdPersonas,
                FechaEliminacion: persona.FechaEliminacion!.Value);

            _logger.LogInformation(
                "Persona eliminada exitosamente. IdPersonas: {IdPersonas}",
                persona.IdPersonas);

            return Resultado<EliminarPersonaResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar persona: {Mensaje}", ex.Message);
            return Resultado<EliminarPersonaResponse>.Fallo(
                $"Error al eliminar persona: {ex.Message}");
        }
    }
}
