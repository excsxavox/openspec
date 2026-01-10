using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Personas.CasosDeUso;

/// <summary>
/// Caso de uso para actualizar una persona existente
/// </summary>
public class ActualizarPersonaCasoDeUso
{
    private readonly IPersonaRepositorio _repositorio;
    private readonly ILogger<ActualizarPersonaCasoDeUso> _logger;

    public ActualizarPersonaCasoDeUso(
        IPersonaRepositorio repositorio,
        ILogger<ActualizarPersonaCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la actualización de una persona
    /// </summary>
    public async Task<Resultado<ActualizarPersonaResponse>> EjecutarAsync(
        ActualizarPersonaRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validaciones
            if (string.IsNullOrWhiteSpace(request.NumeroIdentificacion))
            {
                return Resultado<ActualizarPersonaResponse>.Fallo(
                    "El número de identificación es requerido");
            }

            if (string.IsNullOrWhiteSpace(request.Nombres))
            {
                return Resultado<ActualizarPersonaResponse>.Fallo(
                    "Los nombres son requeridos");
            }

            if (string.IsNullOrWhiteSpace(request.Apellidos))
            {
                return Resultado<ActualizarPersonaResponse>.Fallo(
                    "Los apellidos son requeridos");
            }

            // Validar existencia primero (sin tracking)
            var personaExistente = await _repositorio.ObtenerPorIdAsync(
                request.IdPersonas,
                cancellationToken);

            if (personaExistente == null)
            {
                return Resultado<ActualizarPersonaResponse>.Fallo(
                    $"No se encontró la persona con ID {request.IdPersonas}");
            }

            if (!personaExistente.Activo)
            {
                return Resultado<ActualizarPersonaResponse>.Fallo(
                    "No se puede actualizar una persona inactiva");
            }

            // Validar que no exista otra persona activa con el mismo número de identificación
            if (personaExistente.NumeroIdentificacion != request.NumeroIdentificacion)
            {
                var personaConMismoNumero = await _repositorio.ObtenerPorNumeroIdentificacionAsync(
                    request.NumeroIdentificacion,
                    cancellationToken);

                if (personaConMismoNumero != null &&
                    personaConMismoNumero.IdPersonas != request.IdPersonas &&
                    personaConMismoNumero.Activo)
                {
                    return Resultado<ActualizarPersonaResponse>.Fallo(
                        $"Ya existe otra persona activa con el número de identificación {request.NumeroIdentificacion}");
                }
            }

            // Obtener con tracking para actualizar
            var personaParaActualizar = await _repositorio.ObtenerPorIdConTrackingAsync(
                request.IdPersonas,
                cancellationToken);

            if (personaParaActualizar == null)
            {
                return Resultado<ActualizarPersonaResponse>.Fallo(
                    $"No se encontró la persona con ID {request.IdPersonas}");
            }

            // Actualizar propiedades usando método de dominio
            personaParaActualizar.Actualizar(
                idCompania: idCompania,
                idCatTipoIdentificacion: request.IdCatTipoIdentificacion,
                numeroIdentificacion: request.NumeroIdentificacion,
                nombres: request.Nombres,
                apellidos: request.Apellidos,
                idCatProvincia: request.IdCatProvincia,
                idCatCiudad: request.IdCatCiudad,
                direccion: request.Direccion,
                telefono: request.Telefono,
                celular: request.Celular,
                correoElectronico: request.CorreoElectronico,
                usuarioAuditoria: usuarioAuditoria);

            // Guardar cambios
            var personaActualizada = await _repositorio.ActualizarAsync(personaParaActualizar, cancellationToken);

            // Mapear a DTO
            var response = new ActualizarPersonaResponse(
                IdPersonas: personaActualizada.IdPersonas,
                NumeroIdentificacion: personaActualizada.NumeroIdentificacion,
                Nombres: personaActualizada.Nombres,
                Apellidos: personaActualizada.Apellidos,
                FechaModificacion: personaActualizada.FechaModificacion);

            _logger.LogInformation(
                "Persona actualizada exitosamente. IdPersonas: {IdPersonas}",
                personaActualizada.IdPersonas);

            return Resultado<ActualizarPersonaResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al actualizar persona: {Mensaje}", ex.Message);
            return Resultado<ActualizarPersonaResponse>.Fallo(
                $"Error al actualizar persona: {ex.Message}");
        }
    }
}
