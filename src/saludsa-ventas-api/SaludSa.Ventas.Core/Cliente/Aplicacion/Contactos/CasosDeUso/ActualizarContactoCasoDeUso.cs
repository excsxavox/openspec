using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos.CasosDeUso;

/// <summary>
/// Caso de uso para actualizar un contacto existente
/// </summary>
public class ActualizarContactoCasoDeUso
{
    private readonly IContactoRepositorio _repositorio;
    private readonly ILogger<ActualizarContactoCasoDeUso> _logger;

    public ActualizarContactoCasoDeUso(
        IContactoRepositorio repositorio,
        ILogger<ActualizarContactoCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la actualización de un contacto
    /// </summary>
    public async Task<Resultado<ActualizarContactoResponse>> EjecutarAsync(
        ActualizarContactoRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validaciones
            if (string.IsNullOrWhiteSpace(request.Identificacion))
            {
                return Resultado<ActualizarContactoResponse>.Fallo(
                    "La identificación es requerida");
            }

            if (string.IsNullOrWhiteSpace(request.Nombres))
            {
                return Resultado<ActualizarContactoResponse>.Fallo(
                    "Los nombres son requeridos");
            }

            if (string.IsNullOrWhiteSpace(request.Apellidos))
            {
                return Resultado<ActualizarContactoResponse>.Fallo(
                    "Los apellidos son requeridos");
            }

            if (string.IsNullOrWhiteSpace(request.Correo))
            {
                return Resultado<ActualizarContactoResponse>.Fallo(
                    "El correo es requerido");
            }

            if (string.IsNullOrWhiteSpace(request.Telefonos))
            {
                return Resultado<ActualizarContactoResponse>.Fallo(
                    "El teléfono es requerido");
            }

            if (string.IsNullOrWhiteSpace(request.IdCatTipoContacto))
            {
                return Resultado<ActualizarContactoResponse>.Fallo(
                    "El IdCatTipoContacto es requerido");
            }

            // Validar existencia primero (sin tracking)
            var contactoExistente = await _repositorio.ObtenerPorIdAsync(
                request.IdContactos,
                cancellationToken);

            if (contactoExistente == null)
            {
                return Resultado<ActualizarContactoResponse>.Fallo(
                    $"No se encontró el contacto con ID {request.IdContactos}");
            }

            if (!contactoExistente.Activo)
            {
                return Resultado<ActualizarContactoResponse>.Fallo(
                    "No se puede actualizar un contacto inactivo");
            }

            // Obtener con tracking para actualizar
            var contactoParaActualizar = await _repositorio.ObtenerPorIdConTrackingAsync(
                request.IdContactos,
                cancellationToken);

            if (contactoParaActualizar == null)
            {
                return Resultado<ActualizarContactoResponse>.Fallo(
                    $"No se encontró el contacto con ID {request.IdContactos}");
            }

            // Actualizar propiedades usando método de dominio
            contactoParaActualizar.Actualizar(
                idCatTipoContacto: request.IdCatTipoContacto,
                identificacion: request.Identificacion,
                nombres: request.Nombres,
                apellidos: request.Apellidos,
                correo: request.Correo,
                telefonos: request.Telefonos,
                usuarioAuditoria: usuarioAuditoria);

            // Guardar cambios
            var contactoActualizado = await _repositorio.ActualizarAsync(contactoParaActualizar, cancellationToken);

            // Mapear a DTO
            var response = new ActualizarContactoResponse(
                IdContactos: contactoActualizado.IdContactos,
                FechaModificacion: contactoActualizado.FechaModificacion);

            _logger.LogInformation(
                "Contacto actualizado exitosamente. IdContactos: {IdContactos}",
                contactoActualizado.IdContactos);

            return Resultado<ActualizarContactoResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al actualizar contacto: {Mensaje}", ex.Message);
            return Resultado<ActualizarContactoResponse>.Fallo(
                $"Error al actualizar contacto: {ex.Message}");
        }
    }
}
